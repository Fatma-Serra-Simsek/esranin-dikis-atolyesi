using System.Net;
using System.Text;
using EsraAtolye.Application.Assistant;
using EsraAtolye.Infrastructure.Assistant;
using EsraAtolye.Infrastructure.Assistant.Seed;
using EsraAtolye.IntegrationTests.Common;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace EsraAtolye.IntegrationTests.Assistant;

/// <summary>
/// g8-04 testleri: gerçek PythonAssistantAdapter, sahte Python servisi (HttpMessageHandler) ya da kapalı bir port.
/// İstemci IP'si X-Test-Client-Ip başlığından okunur (misafirde IP'ye göre hız sınırı).
/// </summary>
internal static class AssistantTestHost
{
    public const string ClientIpHeader = "X-Test-Client-Ip";

    public static WebApplicationFactory<Program> Create(
        WebApplicationFactory<Program> factory,
        FakePythonService? python = null,
        Action<IWebHostBuilder>? configure = null) =>
        ShoppingTestHost.Create(factory).WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Assistant:BaseUrl", "http://assistant.test:8001");
            configure?.Invoke(builder);
            builder.ConfigureTestServices(services =>
            {
                services.AddSingleton<IStartupFilter, TestClientIpStartupFilter>();
                if (python is not null)
                {
                    services.AddHttpClient<IAssistantClient, PythonAssistantAdapter>()
                        .ConfigurePrimaryHttpMessageHandler(() => new FakePythonHandler(python));
                }
            });
        });

    public static async Task PrepareAsync(WebApplicationFactory<Program> app)
    {
        await ShoppingTestHost.EnsureDatabaseReadyAsync(app);
        await AssistantSeeder.SeedAsync(app.Services);
        using var scope = app.Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<IFaqReader>().InvalidateCache();
    }

    public static StringContent ChatBody(string message, string historyJson = "[]") =>
        new($$"""{"message":{{System.Text.Json.JsonSerializer.Serialize(message)}},"history":{{historyJson}}}""",
            Encoding.UTF8, "application/json");

    /// <summary>Yanıt gövdesini (olay, veri) çiftlerine ayırır.</summary>
    public static IReadOnlyList<(string Event, string Data)> ParseSse(string body)
    {
        var events = new List<(string, string)>();
        foreach (var block in body.Replace("\r\n", "\n").Split("\n\n", StringSplitOptions.RemoveEmptyEntries))
        {
            var name = "message";
            var data = new List<string>();
            foreach (var line in block.Split('\n'))
            {
                if (line.StartsWith("event: ", StringComparison.Ordinal))
                {
                    name = line["event: ".Length..];
                }
                else if (line.StartsWith("data:", StringComparison.Ordinal))
                {
                    data.Add(line.Length > 5 && line[5] == ' ' ? line[6..] : line[5..]);
                }
            }

            events.Add((name, string.Join('\n', data)));
        }

        return events;
    }

    private sealed class TestClientIpStartupFilter : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use(async (context, nextMiddleware) =>
            {
                if (context.Request.Headers.TryGetValue(ClientIpHeader, out var ip)
                    && IPAddress.TryParse(ip.ToString(), out var address))
                {
                    context.Connection.RemoteIpAddress = address;
                }

                await nextMiddleware(context);
            });
            next(app);
        };
    }
}

/// <summary>Python servisinin yerine geçen yanıtlayıcı; son isteğin gövdesini kaydeder.</summary>
internal sealed class FakePythonService
{
    public Func<CancellationToken, Task<HttpResponseMessage>> Respond { get; set; } =
        _ => Task.FromResult(Sse("data: Merhaba, \n\ndata: nasıl yardımcı olabilirim?\n\nevent: done\ndata: \n\n"));

    public string? LastRequestBody { get; set; }

    public string? LastRequestPath { get; set; }

    public static HttpResponseMessage Sse(string body) =>
        new(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "text/event-stream") };

    public static HttpResponseMessage SseStream(Stream stream) =>
        new(HttpStatusCode.OK)
        {
            Content = new StreamContent(stream) { Headers = { { "Content-Type", "text/event-stream" } } }
        };
}

internal sealed class FakePythonHandler(FakePythonService service) : HttpMessageHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        service.LastRequestPath = request.RequestUri?.AbsolutePath;
        service.LastRequestBody = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
        return await service.Respond(cancellationToken);
    }
}

/// <summary>Önce verilen metni döner, sonra hiç veri göndermeden bekler (ilk parça gelmiyor ya da akış duruyor).</summary>
internal sealed class StallingStream(string prefix) : Stream
{
    private readonly byte[] _prefix = Encoding.UTF8.GetBytes(prefix);
    private int _position;

    public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
    {
        if (_position < _prefix.Length)
        {
            var count = Math.Min(buffer.Length, _prefix.Length - _position);
            _prefix.AsMemory(_position, count).CopyTo(buffer);
            _position += count;
            return count;
        }

        await Task.Delay(Timeout.Infinite, cancellationToken);
        return 0;
    }

    public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
        ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();

    public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    public override bool CanRead => true;
    public override bool CanSeek => false;
    public override bool CanWrite => false;
    public override long Length => throw new NotSupportedException();
    public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
    public override void Flush() { }
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
    public override void SetLength(long value) => throw new NotSupportedException();
    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
}

/// <summary>Ön yüz bağlantısı kesildiğinde (veya hata) akışı yarıda bırakan akış.</summary>
internal sealed class BreakingStream(string prefix) : Stream
{
    private readonly byte[] _prefix = Encoding.UTF8.GetBytes(prefix);
    private int _position;

    public override int Read(byte[] buffer, int offset, int count)
    {
        if (_position >= _prefix.Length)
        {
            throw new IOException("Bağlantı koptu.");
        }

        var n = Math.Min(count, _prefix.Length - _position);
        Array.Copy(_prefix, _position, buffer, offset, n);
        _position += n;
        return n;
    }

    public override bool CanRead => true;
    public override bool CanSeek => false;
    public override bool CanWrite => false;
    public override long Length => throw new NotSupportedException();
    public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
    public override void Flush() { }
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
    public override void SetLength(long value) => throw new NotSupportedException();
    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
}
