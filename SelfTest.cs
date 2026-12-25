using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.DependencyInjection;

namespace PhoneBridge;

static class SelfTest
{
    static HttpClient Connect(WebApplication server)
    {
        var address = server.Services.GetRequiredService<IServer>()
            .Features.Get<IServerAddressesFeature>()!.Addresses.Single();
        return new HttpClient(new HttpClientHandler { UseProxy = false }) { BaseAddress = new Uri(address) };
    }

    public static async Task Run()
    {
        int count = 0;
        void Check(bool ok, string name)
        {
            if (!ok) throw new Exception(name);
            count++;
        }

        async Task Expect(HttpResponseMessage response, HttpStatusCode status, string name, string? message = null)
        {
            using (response)
            {
                var json = await response.Content.ReadFromJsonAsync<JsonElement>();
                var actual = json.GetProperty("message").GetString();
                Check(response.StatusCode == status && json.GetProperty("ok").GetBoolean() == (status == HttpStatusCode.OK)
                    && !string.IsNullOrWhiteSpace(actual) && (message is null || actual == message), name);
            }
        }

        var calls = new List<(string action, string text)>();
        Task Dispatch(string action, string text)
        {
            calls.Add((action, text));
            return Task.CompletedTask;
        }

        var key = new string('A', 64);
        const string endpoint = "/api/send";
        await using (var defaults = Server.Create(key, Dispatch, port: 0, loopback: true))
        {
            await defaults.StartAsync();
            using var anonymous = Connect(defaults);
            await Expect(await anonymous.PostAsJsonAsync(endpoint, new { action = "copy", text = "blocked" }),
                HttpStatusCode.Unauthorized, "Missing key, English by default", "Check your pairing key.");
            Check(calls.Count == 0, "Missing key has no effect");
            await defaults.StopAsync();
        }

        bool korean = false;
        await using var server = Server.Create(key, Dispatch, port: 0, loopback: true,
            isKorean: () => Volatile.Read(ref korean));
        await server.StartAsync();
        using var client = Connect(server);
        var health = await client.GetFromJsonAsync<JsonElement>("/health");
        Check(health.GetProperty("ok").GetBoolean() && health.GetProperty("app").GetString() == "Phone Bridge", "Health");

        async Task Send(string action, string text, HttpStatusCode status, string name, string? message = null) =>
            await Expect(await client.PostAsJsonAsync(endpoint, new { action, text }), status, name, message);

        client.DefaultRequestHeaders.Add("X-Bridge-Key", key);
        const string text = "한글 테스트\n따옴표 \" & emoji 😀";
        const string link = "https://example.com/?a=1&b=2";
        await Send("copy", text, HttpStatusCode.OK, "English copy", "Copied to the Windows clipboard.");
        Check(calls.Single() == ("copy", text), "Unicode exact text");

        // Keep the same server, HTTP client and key throughout both language changes.
        Volatile.Write(ref korean, true);
        await Send("open", link, HttpStatusCode.OK, "Korean open", "PC에서 링크를 열었습니다.");
        Check(calls.Last() == ("open", link), "URL dispatch");
        await Send("copy", text, HttpStatusCode.OK, "Korean copy", "PC 클립보드에 복사했습니다.");
        await Send("copy", "", HttpStatusCode.BadRequest, "Korean error", "텍스트는 1~60,000자여야 합니다.");
        Volatile.Write(ref korean, false);
        await Send("open", link, HttpStatusCode.OK, "Back to English", "Opened the link on your PC.");
        Check(calls.Count == 4, "Exactly one dispatch per successful transfer");

        foreach (var url in new[]
        {
            "file:///C:/Windows/notepad.exe", "javascript:alert(1)", "ms-settings:privacy",
            "https://user:pass@example.com", "https://example.com\nhttps://example.org"
        })
            await Send("open", url, HttpStatusCode.BadRequest, "Unsafe URL " + url);

        await Send("copy", "", HttpStatusCode.BadRequest, "Empty text", "Send between 1 and 60,000 characters.");
        await Send("copy", new string('x', 60001), HttpStatusCode.BadRequest, "Oversized text");
        await Send("execute", "bad", HttpStatusCode.BadRequest, "Unknown action");
        using var malformed = new StringContent("{bad", Encoding.UTF8, "application/json");
        await Expect(await client.PostAsync(endpoint, malformed), HttpStatusCode.BadRequest, "Malformed JSON");
        using var plain = new StringContent("plain text");
        await Expect(await client.PostAsync(endpoint, plain), HttpStatusCode.UnsupportedMediaType, "Wrong content type");
        client.DefaultRequestHeaders.Add("Origin", "https://example.org");
        await Send("copy", "bad", HttpStatusCode.Forbidden, "Browser origin rejected");
        Check(calls.Count == 4, "Rejected requests have no effect");
        Check(!Server.IsLocal(IPAddress.Parse("8.8.8.8")) && Server.IsLocal(IPAddress.Parse("192.168.1.5")),
            "LAN address filter");
        await server.StopAsync();
        File.WriteAllText("test-result.txt",
            $"PASS: {count} checks. Loopback HTTP, authentication, validation, Unicode, dispatch and live EN/KO changes verified. " +
            "The test uses a simulated sender and does not open a browser or change the clipboard.");
    }
}
