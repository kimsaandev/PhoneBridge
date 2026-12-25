using System.Security.Cryptography;

namespace PhoneBridge;

static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        if (args.Contains("--self-test"))
        {
            try
            {
                SelfTest.Run().GetAwaiter().GetResult();
            }
            catch (Exception ex)
            {
                File.WriteAllText("test-result.txt", ex.ToString());
                Environment.ExitCode = 1;
            }
            return;
        }

        var data = new Settings(Path.Combine(AppContext.BaseDirectory, "data"));
        using var mutex = new Mutex(true, "Local\\PhoneBridge-7684", out bool first);
        if (!first)
        {
            MessageBox.Show(data.Korean
                ? "Phone Bridge가 이미 실행 중입니다. 트레이 아이콘을 더블클릭하세요."
                : "Phone Bridge is running. Double-click its icon in the system tray.", "Phone Bridge");
            return;
        }

        string key;
        try { key = data.LoadKey(); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            var message = ex is InvalidDataException
                ? (data.Korean ? "data/pairing-key.txt 파일이 손상되었습니다. 파일을 다른 곳으로 옮기고 앱을 다시 연 다음 단축어의 키를 바꾸세요."
                               : "Invalid data/pairing-key.txt. Move it aside, restart the app and update both shortcuts with the new key.")
                : (data.Korean ? "data 폴더를 열 수 없습니다. 쓰기 권한이 있는 폴더에 앱을 풀고 다시 실행하세요."
                               : "Cannot access the data folder. Extract the app into a writable folder and try again.");
            MessageBox.Show(message, "Phone Bridge", MessageBoxButtons.OK, MessageBoxIcon.Error);
            Environment.ExitCode = 1;
            return;
        }
        using var window = new BridgeForm(data, key, BridgeForm.LocalAddresses());
        window.Shown += async (_, _) => await window.StartBridge();
        Application.Run(window);
    }
}

sealed class Settings(string directory)
{
    volatile bool korean = ReadLanguage(directory);

    public bool Korean => korean;

    static bool ReadLanguage(string directory)
    {
        try { return File.ReadAllText(Path.Combine(directory, "language.txt")).Trim() == "ko"; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return false; }
    }

    public bool SelectLanguage(bool ko)
    {
        korean = ko;
        try
        {
            File.WriteAllText(Path.Combine(directory, "language.txt"), ko ? "ko" : "en");
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return false; }
    }

    public string LoadKey()
    {
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, "pairing-key.txt");
        if (!File.Exists(path))
            File.WriteAllText(path, Convert.ToHexString(RandomNumberGenerator.GetBytes(32)));
        var key = File.ReadAllText(path).Trim();
        if (key.Length != 64 || !key.All(Uri.IsHexDigit)) throw new InvalidDataException();
        return key;
    }
}
