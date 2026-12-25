using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Hosting;

namespace PhoneBridge;

sealed partial class BridgeForm : Form
{
    readonly Settings settings;
    readonly string key;
    readonly NotifyIcon tray = new();
    readonly ContextMenuStrip trayMenu = new();
    readonly ToolStripMenuItem showSettings = new();
    readonly ToolStripMenuItem quit = new();
    WebApplication? server;
    bool quitting, revealed;
    int tab;
    string state = "starting";
    DateTime receivedAt;

    string T(string english, string korean) => settings.Korean ? korean : english;

    internal BridgeForm(Settings settings, string key, string[] addresses)
    {
        this.settings = settings;
        this.key = key;
        InitializeView();
        tray.Icon = Icon;
        tray.Text = "Phone Bridge";
        trayMenu.Items.AddRange(new ToolStripItem[] { showSettings, quit });
        tray.ContextMenuStrip = trayMenu;
        showSettings.Click += (_, _) => ShowSettings();
        quit.Click += (_, _) => { quitting = true; Close(); };
        tray.DoubleClick += (_, _) => ShowSettings();
        FormClosing += (_, e) =>
        {
            if (quitting || e.CloseReason != CloseReason.UserClosing) return;
            e.Cancel = true;
            revealed = false;
            UpdateKey();
            Hide();
        };
        languageEn.Click += (_, _) => ChangeLanguage(false);
        languageKo.Click += (_, _) => ChangeLanguage(true);
        refresh.Click += (_, _) => SetAddresses(LocalAddresses());
        address.SelectedIndexChanged += (_, _) => UpdateGuide();
        show.Click += (_, _) => { revealed = !revealed; UpdateKey(); };
        copy.Click += (_, _) => CopyKey();
        for (int i = 0; i < tabs.Length; i++)
        {
            int choice = i;
            tabs[i].Click += (_, _) => { tab = choice; UpdateGuide(); };
        }
        SetAddresses(addresses);
        ApplyLanguage();
    }

    internal async Task StartBridge()
    {
        tray.Visible = true;
        try
        {
            server = Server.Create(key, Dispatch, isKorean: () => settings.Korean);
            await server.StartAsync();
            if (!IsDisposed) SetStatus("ready");
        }
        catch (Exception) when (!IsDisposed)
        {
            SetStatus("failed");
            MessageBox.Show(this, T("Could not start the receiver. Check whether TCP port 7684 is in use.",
                "서버를 시작할 수 없습니다. TCP 포트 7684가 사용 중인지 확인하세요."), "Phone Bridge");
        }
    }

    internal static string[] LocalAddresses() => NetworkInterface.GetAllNetworkInterfaces()
        .Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback)
        .OrderBy(n => n.NetworkInterfaceType switch
        {
            NetworkInterfaceType.Wireless80211 => 0,
            NetworkInterfaceType.Ethernet => 1,
            _ => 2
        })
        .SelectMany(n => n.GetIPProperties().UnicastAddresses.Select(a => a.Address))
        .Where(a => a.AddressFamily == AddressFamily.InterNetwork && Server.IsLocal(a))
        .Select(a => $"http://{a}:7684").Distinct().ToArray();

    void SetAddresses(string[] addresses)
    {
        var old = address.SelectedItem as string;
        address.Items.Clear();
        address.Items.AddRange(addresses);
        if (addresses.Length > 0)
            address.SelectedIndex = old != null && addresses.Contains(old) ? Array.IndexOf(addresses, old) : 0;
        address.Visible = addresses.Length > 0;
        offline.Visible = addresses.Length == 0;
        UpdateGuide();
        DisplayStatus();
    }

    void ChangeLanguage(bool ko)
    {
        if (ko == settings.Korean) return;
        bool saved = settings.SelectLanguage(ko);
        ApplyLanguage();
        if (!saved)
            MessageBox.Show(this, T("Language changed for this session. Check write access to the data folder.",
                "이번 실행에만 언어가 변경됩니다. data 폴더의 쓰기 권한을 확인하세요."), "Phone Bridge");
    }

    void ApplyLanguage()
    {
        Text = T("Phone Bridge · iPhone to Windows", "Phone Bridge · 아이폰에서 Windows로");
        showSettings.Text = T("Settings and shortcuts", "설정 및 단축어 안내");
        quit.Text = T("Quit", "종료");
        languageEn.Selected = !settings.Korean;
        languageKo.Selected = settings.Korean;
        addressLabel.Text = address.AccessibleName = T("PC address", "PC 주소");
        offline.Text = T("No local address found. Check your network.", "로컬 주소가 없습니다. 네트워크를 확인하세요.");
        refresh.Text = T("Refresh", "새로고침");
        keyLabel.Text = keyBox.AccessibleName = T("Pairing key", "인증 키");
        copy.Text = T("Copy key", "키 복사");
        guideTitle.Text = T("iPhone Shortcuts", "아이폰 단축어");
        tabs[0].Text = T("Open on PC", "PC에서 열기");
        tabs[1].Text = T("Copy to PC", "PC로 복사");
        tabs[2].Text = T("Connection help", "연결 도움말");
        safety.Text = T("Trusted networks only. HTTP sends your key and content without encryption.",
            "신뢰하는 네트워크에서만 사용하세요. HTTP로 보내는 인증 키와 내용은 암호화되지 않습니다.");
        UpdateKey();
        UpdateGuide();
        DisplayStatus();
        Invalidate(true);
    }

    void UpdateKey()
    {
        show.Text = revealed ? T("Hide", "숨기기") : T("Show", "보기");
        keyBox.Text = revealed ? key : "••••••••••••••••••••••••";
        keyBox.Select(0, 0);
        LayoutView();
    }

    void CopyKey()
    {
        try
        {
            Clipboard.SetText(key);
            copy.Text = T("Copied", "복사됨");
            resetCopy.Start();
        }
        catch (System.Runtime.InteropServices.ExternalException)
        {
            MessageBox.Show(this, T("The clipboard is busy. Try again.", "클립보드가 사용 중입니다. 다시 시도하세요."), "Phone Bridge");
        }
    }

    void UpdateGuide()
    {
        for (int i = 0; i < tabs.Length; i++) tabs[i].Selected = i == tab;
        string baseUrl = address.SelectedItem as string ?? "http://<PC-IP>:7684";
        guide.Text = Guides.Get(tab, settings.Korean, baseUrl);
        guide.AccessibleName = tabs[tab].Text;
        guide.Select(0, 0);
    }

    internal void SetStatus(string next, DateTime? when = null)
    {
        state = next;
        receivedAt = when ?? DateTime.Now;
        DisplayStatus();
    }

    void DisplayStatus()
    {
        status.Text = state switch
        {
            "failed" => T("Receiver unavailable", "수신 서버 시작 실패"),
            "starting" => T("Starting receiver…", "수신 서버 시작 중…"),
            "open" => T("Link opened on PC", "PC에서 링크를 열었습니다"),
            "copy" => T("Text copied to clipboard", "클립보드에 복사했습니다"),
            _ when address.Items.Count == 0 => T("Waiting for a network", "네트워크 연결 대기 중"),
            _ => T("Ready to receive", "수신 대기 중")
        };
        detail.Text = state is "copy" or "open"
            ? T($"Last transfer at {receivedAt:HH:mm:ss}", $"최근 전송 {receivedAt:HH:mm:ss}")
            : T("iPhone  →  Windows", "아이폰  →  Windows");
        port.Text = T("Port 7684", "포트 7684");
        Invalidate();
    }

    void ShowSettings()
    {
        SetAddresses(LocalAddresses());
        Show();
        WindowState = FormWindowState.Normal;
        Activate();
    }

    Task Dispatch(string action, string text) => InvokeAsync(() =>
    {
        if (action == "copy") Clipboard.SetDataObject(text, true, 5, 100);
        else Process.Start(new ProcessStartInfo(text) { UseShellExecute = true });
        SetStatus(action);
        tray.ShowBalloonTip(2000, "Phone Bridge", Server.SuccessMessage(action, settings.Korean), ToolTipIcon.Info);
    });

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            resetCopy.Dispose();
            tray.Dispose();
            trayMenu.Dispose();
            if (server is not null)
            {
                server.StopAsync(TimeSpan.FromSeconds(2)).GetAwaiter().GetResult();
                server.DisposeAsync().AsTask().GetAwaiter().GetResult();
                server = null;
            }
        }
        base.Dispose(disposing);
    }
}
