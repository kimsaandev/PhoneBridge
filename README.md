# Phone Bridge

English · [한국어](README.ko.md)　|　[Download for Windows x64](https://github.com/kimsaandev/PhoneBridge/releases/latest/download/PhoneBridge-win-x64.zip) · [Releases](https://github.com/kimsaandev/PhoneBridge/releases)

**Open an iPhone link on Windows or paste a line of text from your phone.** Phone Bridge lives in the Windows system tray. Two Apple Shortcuts send a link or plain text directly to your PC over your local network.

![An iPhone shares a link with the Windows browser, then sends text for pasting with Ctrl+V.](docs/phone-bridge-demo.gif)

*The Windows panel shows the app during a local test. The phone, browser and paste actions are illustrated. The address is an example.*

| On your iPhone | On your PC |
| --- | --- |
| In Safari, tap **Share → Open on PC**. | The first link opens in your default browser. |
| Copy text and run **Copy to PC**. | Press **Ctrl+V** where you want the text. |

> **Use a trusted private network.** The pairing key and content travel over unencrypted HTTP. Avoid public Wi-Fi and never forward port 7684 to the internet. Anyone with the key and access to the receiver can open web links and replace your clipboard.

## Get connected

1. [Download the Windows x64 ZIP](https://github.com/kimsaandev/PhoneBridge/releases/latest/download/PhoneBridge-win-x64.zip). Extract the whole folder to a writable location and run **PhoneBridge.exe**. The ZIP includes the .NET runtime. The executable is unsigned.
2. Connect both devices to the same router. Ethernet works on the PC. Select your Wi-Fi or Ethernet address in **PC address**.
3. On the iPhone, open the selected address followed by `/health` in Safari. Look for `"ok":true`. If it fails, see [Connection help](#connection-help).
4. Create the two shortcuts below in Apple's **Shortcuts** app. This is a one-time manual setup. The Windows app shows the steps with your own address filled in.

**English / 한국어** switches the interface, tray menu and response messages immediately. English is the default. The app remembers your selection. You can give your shortcuts any name.

Closing the window leaves the receiver running. Double-click the tray icon to reopen settings. Right-click it and choose **Quit** to stop receiving.

## Set up your iPhone

Each shortcut starts with different input, then uses the same request. Keep the PC awake and Phone Bridge running. Allow local network and clipboard access when prompted.

### 1. Open on PC

- Create **Open on PC**. In Details, enable **Show in Share Sheet** and accept URLs and Safari Web Pages.
- Add **Get URLs from Input** with **Shortcut Input**.
- Add **Get Item from List** and select **First Item**. Use this result as the `text` variable in the request below.

### 2. Copy to PC

- Create **Copy to PC** and add **Get Clipboard**.
- Add **Get Text from Input** with the clipboard as input. Use its output as the `text` variable.
- For quick access, add the finished shortcut to your Home Screen.

### Finish both shortcuts

1. Add **URL**. Enter the address in the Windows guide ending in `/api/send`.
2. Add **Get Contents of URL**, select **POST** and set **Request Body** to **JSON**.
3. Under **Headers**, add `X-Bridge-Key`. Click **Show** on your PC and enter the full 64-character key on your iPhone. Keep it private.
4. Add two **Text** fields. Type the action literally and select the earlier output from the variable picker for `text`.

| JSON field | Open on PC | Copy to PC |
| --- | --- | --- |
| `action` | `open` | `copy` |
| `text` | First item from the URL list | Text from the clipboard |

5. Add **Get Dictionary Value** for `message` in the response, then **Show Notification** with that value. This displays the receiver's reply in the selected language.

## Connection help

- **Several addresses** — Use the adapter connected to the iPhone's network. If it changes, click **Refresh** and update the URL in both shortcuts.
- **Safari cannot reach the PC** — Check sleep mode, VPN routing, guest Wi-Fi isolation and the Windows network profile.
- **Firewall** — Only on a trusted **Private** network, open an administrator PowerShell in the extracted folder. Run `.\Enable-Firewall.ps1` if required. It creates or replaces the `PhoneBridge-Local` inbound rule for that executable, TCP port 7684 and the local subnet on Private networks. Remove it with `Remove-NetFirewallRule -Name PhoneBridge-Local`.
- **Key rejected** — Check the header and key. To rotate the key, quit Phone Bridge, move `data/pairing-key.txt` out of the app folder, restart and update both shortcuts. For upgrades, keep your existing private `data` folder next to the new executable to preserve pairing.

## Scope and privacy

- Transfers go from iPhone to PC. The receiver accepts plain text and HTTP or HTTPS links. It has no endpoint to read your PC clipboard and does not transfer photos or files.
- `GET /health` reports availability. `POST /api/send` checks the key, rejects requests with an `Origin` header and accepts local IPv4 connections. Requests are limited to 128 KiB, text to 60,000 UTF-16 code units and URLs to 8,192.
- The app generates a random 256-bit key on first launch. It stores the key and language choice in `data/` beside the executable. Keep this folder out of shared archives. Phone Bridge does not log transferred content. Windows clipboard history and browser history follow your system settings.

## Build and test

On Windows with the .NET 10 SDK, run these commands from the source folder.

```powershell
dotnet build PhoneBridge.csproj -c Release
dotnet .\bin\Release\net10.0-windows\PhoneBridge.dll --self-test
Get-Content .\test-result.txt
```

The self-test uses real loopback HTTP requests with a simulated sender and destination. It checks authentication, input validation, Unicode, link dispatch and live language changes without opening a browser or changing the clipboard.

Run `dotnet run --project PhoneBridge.csproj` to start the receiver. Run `.\Package.ps1` to create the self-contained Windows x64 ZIP under `dist/`. Packaging uses a fresh directory and includes .NET runtime notices in `licenses/`.

## License

Phone Bridge is licensed under the [MIT License](LICENSE). Third-party components retain their own licenses. The Windows ZIP includes .NET notices in `licenses/`.
