using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace PhoneBridge;

record Transfer(string? Action, string? Text);

static class Server
{
    public static string SuccessMessage(string action, bool korean) =>
        action == "open"
            ? (korean ? "PC에서 링크를 열었습니다." : "Opened the link on your PC.")
            : (korean ? "PC 클립보드에 복사했습니다." : "Copied to the Windows clipboard.");

    public static WebApplication Create(string key, Func<string, string, Task> dispatch,
        int port = 7684, bool loopback = false, Func<bool>? isKorean = null)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders(); // Never log received content or credentials.
        builder.WebHost.ConfigureKestrel(k =>
        {
            k.Listen(loopback ? IPAddress.Loopback : IPAddress.Any, port);
            k.Limits.MaxRequestBodySize = 128 * 1024;
            k.Limits.RequestHeadersTimeout = TimeSpan.FromSeconds(10);
        });
        var app = builder.Build();
        var gate = new SemaphoreSlim(1, 1);
        var expectedKey = Encoding.UTF8.GetBytes(key);

        // Shortcuts displays the response's message. Keep JSON field names stable in both languages.
        IResult Error(int status, string english, string korean) =>
            Results.Json(new { ok = false, message = isKorean?.Invoke() == true ? korean : english },
                statusCode: status);

        app.Use(async (ctx, next) =>
        {
            ctx.Response.Headers.CacheControl = "no-store";
            var ip = ctx.Connection.RemoteIpAddress;
            if (ip is null || !IsLocal(ip))
            {
                await Error(403, "Use a local network.", "로컬 네트워크에서만 사용할 수 있습니다.").ExecuteAsync(ctx);
                return;
            }
            await next(ctx);
        });

        app.MapGet("/health", () => Results.Json(new { ok = true, app = "Phone Bridge" }));
        app.MapPost("/api/send", async (HttpContext ctx) =>
        {
            if (ctx.Request.Headers.ContainsKey("Origin"))
                return Error(403, "Browser requests are not allowed.", "브라우저 요청은 허용되지 않습니다.");
            var supplied = ctx.Request.Headers["X-Bridge-Key"].ToString();
            if (!CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(supplied), expectedKey))
                return Error(401, "Check your pairing key.", "인증 키를 확인하세요.");
            if (!ctx.Request.HasJsonContentType())
                return Error(415, "Set the request body to JSON.", "요청 본문을 JSON으로 설정하세요.");

            Transfer? input;
            try
            {
                input = await ctx.Request.ReadFromJsonAsync<Transfer>();
            }
            catch (Exception ex) when (ex is JsonException or BadHttpRequestException or InvalidOperationException)
            {
                return Error(400, "Check the JSON format and request size.", "JSON 형식 또는 크기를 확인하세요.");
            }
            if (input?.Text is null || input.Text.Length == 0 || input.Text.Length > 60000)
                return Error(400, "Send between 1 and 60,000 characters.", "텍스트는 1~60,000자여야 합니다.");
            if (input.Action is not ("open" or "copy"))
                return Error(400, "Set action to open or copy.", "action은 open 또는 copy여야 합니다.");

            var value = input.Text;
            if (input.Action == "open")
            {
                value = value.Trim();
                if (value.Length > 8192 || value.Any(char.IsControl)
                    || !Uri.TryCreate(value, UriKind.Absolute, out var uri)
                    || uri.Scheme is not ("http" or "https") || string.IsNullOrEmpty(uri.Host) || uri.UserInfo.Length > 0)
                    return Error(400, "Send a single HTTP or HTTPS link.", "HTTP 또는 HTTPS 링크 한 개만 보낼 수 있습니다.");
                value = uri.AbsoluteUri;
            }
            if (!await gate.WaitAsync(0))
                return Error(429, "Your PC is busy. Try again in a moment.", "처리 중입니다. 잠시 후 다시 보내세요.");
            try
            {
                await dispatch(input.Action, value);
                return Results.Ok(new { ok = true, message = SuccessMessage(input.Action, isKorean?.Invoke() == true) });
            }
            catch
            {
                return Error(503, "Transfer failed. Check that your PC is unlocked and the clipboard is available.",
                    "PC 처리에 실패했습니다. 잠금 상태와 클립보드를 확인하세요.");
            }
            finally
            {
                gate.Release();
            }
        });
        return app;
    }

    public static bool IsLocal(IPAddress ip)
    {
        if (ip.IsIPv4MappedToIPv6) ip = ip.MapToIPv4();
        if (IPAddress.IsLoopback(ip)) return true;
        var b = ip.GetAddressBytes();
        return b.Length == 4 && (b[0] == 10
            || b[0] == 192 && b[1] == 168
            || b[0] == 172 && b[1] >= 16 && b[1] <= 31
            || b[0] == 169 && b[1] == 254);
    }
}
