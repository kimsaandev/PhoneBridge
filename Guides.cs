namespace PhoneBridge;

static class Guides
{
    public static string Get(int tab, bool ko, string baseUrl)
    {
        var guide = (tab, ko) switch
        {
            (0, false) => $"""
                1. In Shortcuts, create “Open on PC”. In Details, turn on Show in Share Sheet.
                   Set the input types to URLs and Safari Web Pages.
                2. Add Get URLs from Input and choose Shortcut Input.
                3. Add Get Item from List and select First Item.
                4. Add URL and enter {baseUrl}/api/send
                5. Add Get Contents of URL. Set Method to POST and Request Body to JSON.
                   In Headers, add X-Bridge-Key and enter the pairing key shown above.
                   Add two Text fields. Type open for action. Select the step 3 variable for text.
                6. Use Get Dictionary Value to read message, then Show Notification with that value.
                In Safari, tap Share → Open on PC to open the link in your PC’s default browser.
                """,
            (0, true) => $"""
                1. 단축어 앱에서 ‘PC에서 열기’를 만들고 세부사항에서 ‘공유 시트에서 보기’를 켜세요.
                   입력 유형으로 URL과 Safari 웹 페이지를 선택하세요.
                2. ‘입력에서 URL 가져오기’를 추가하고 ‘단축어 입력’을 선택하세요.
                3. ‘목록에서 항목 가져오기’를 추가하고 ‘첫 번째 항목’을 선택하세요.
                4. ‘URL’을 추가하고 다음 주소를 입력하세요. {baseUrl}/api/send
                5. ‘URL 콘텐츠 가져오기’에서 방법은 POST, 요청 본문은 JSON으로 설정하세요.
                   헤더에 X-Bridge-Key를 추가하고 값으로 위 인증 키를 입력하세요.
                   텍스트 필드 두 개를 추가하세요. action은 open, text는 3번의 결과 변수입니다.
                6. ‘사전 값 가져오기’에서 키로 message를 입력하고 ‘알림 보기’로 결과를 표시하세요.
                Safari에서 공유 → PC에서 열기를 누르면 PC 기본 브라우저에 링크가 열립니다.
                """,
            (1, false) => $"""
                1. In Shortcuts, create “Copy to PC”.
                2. Add Get Clipboard, then Get Text from Input. Use Clipboard as the input.
                3. Add URL and enter {baseUrl}/api/send
                4. Add Get Contents of URL. Set Method to POST and Request Body to JSON.
                   In Headers, add X-Bridge-Key and enter the pairing key shown above.
                   Add two Text fields. Type copy for action. Select the step 2 Text variable for text.
                5. Use Get Dictionary Value to read message, then Show Notification with that value.

                Copy text on your iPhone, run Copy to PC, then press Ctrl+V on your PC.
                For quicker access, add the shortcut to your Home Screen.
                """,
            (1, true) => $"""
                1. 단축어 앱에서 ‘PC로 복사’를 만드세요.
                2. ‘클립보드 가져오기’와 ‘입력에서 텍스트 가져오기’를 차례로 추가하세요.
                   ‘입력에서 텍스트 가져오기’의 입력으로 클립보드를 선택하세요.
                3. ‘URL’을 추가하고 다음 주소를 입력하세요. {baseUrl}/api/send
                4. ‘URL 콘텐츠 가져오기’에서 방법은 POST, 요청 본문은 JSON으로 설정하세요.
                   헤더에 X-Bridge-Key를 추가하고 값으로 위 인증 키를 입력하세요.
                   텍스트 필드 두 개를 추가하세요. action은 copy, text는 2번의 텍스트 변수입니다.
                5. ‘사전 값 가져오기’에서 키로 message를 입력하고 ‘알림 보기’로 결과를 표시하세요.

                아이폰에서 텍스트를 복사하고 ‘PC로 복사’를 실행한 뒤 PC에서 Ctrl+V를 누르세요.
                """,
            (2, false) => $"""
                1. Connect both devices to the same trusted router. The PC can use Ethernet.
                   Keep the PC awake. Phone Bridge stays in the tray when you close its window.
                2. Select the PC’s Wi-Fi or Ethernet address above. Open this URL in iPhone Safari.
                   {baseUrl}/health
                   Look for "ok":true. If it fails, check guest Wi-Fi isolation, VPN and Windows Firewall.
                   See the README for the private network firewall rule on TCP port 7684.
                3. Allow local network and clipboard access on your iPhone when prompted.
                   If the PC address changes, refresh it here and update both shortcuts’ URLs.

                HTTP sends the key and content unencrypted. Avoid public Wi-Fi and port forwarding.
                """,
            (2, true) => $"""
                1. 두 기기를 집이나 사무실의 같은 공유기에 연결하세요. PC는 유선 연결도 가능합니다.
                   PC가 깨어 있어야 합니다. Phone Bridge는 창을 닫아도 트레이에서 실행됩니다.
                2. 위에서 PC의 Wi-Fi 또는 이더넷 주소를 선택하고 아이폰 Safari에서 아래 주소를 여세요.
                   {baseUrl}/health
                   "ok":true가 보이면 연결된 상태입니다. 안 되면 게스트 Wi-Fi의 기기 격리와 VPN을 확인하세요.
                   Windows 방화벽에서 차단한 경우 README의 개인 네트워크용 TCP 7684 설정을 확인하세요.
                3. 아이폰에서 요청할 때 로컬 네트워크와 클립보드 접근을 허용하세요.
                   PC 주소가 바뀌면 여기서 주소를 새로 고치고 두 단축어의 URL을 수정하세요.

                HTTP로 인증 키와 내용이 암호화 없이 전송됩니다. 공용 Wi-Fi와 포트 포워딩은 피하세요.
                """,
            _ => throw new ArgumentOutOfRangeException(nameof(tab))
        };
        return guide.ReplaceLineEndings("\r\n");
    }
}
