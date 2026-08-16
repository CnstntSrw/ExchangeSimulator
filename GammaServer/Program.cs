using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();
app.Urls.Add("http://localhost:5003");
app.UseWebSockets();

var generator = new GammaGenerator();
var sockets = new List<WebSocket>();

app.MapGet("/ws", async (HttpContext ctx) =>
{
    if (!ctx.WebSockets.IsWebSocketRequest) { ctx.Response.StatusCode = 400; return; }
    var ws = await ctx.WebSockets.AcceptWebSocketAsync();
    lock (sockets) { sockets.Add(ws); }
    await generator.RunForSocketAsync(ws, () => Remove(ws), ctx.RequestAborted);
});

app.MapPost("/control/disconnect", () =>
{
    lock (sockets)
    {
        foreach (var s in sockets.ToArray())
        {
            try { s.CloseAsync(WebSocketCloseStatus.NormalClosure, "forced", CancellationToken.None).Wait(); } catch { }
        }
        sockets.Clear();
    }
    return Results.Ok();
});

app.MapPost("/control/duplicate", (bool enable) =>
{
    generator.DuplicateEnabled = enable;
    return Results.Ok(new { duplicate = enable });
});

app.MapPost("/control/rate", (int rate) =>
{
    generator.MessagesPerSecond = rate;
    return Results.Ok(new { rate });
});

app.Run();

void Remove(WebSocket s) { lock (sockets) { sockets.Remove(s); } }

// Gamma Generator: nested payload, price as number but timestamp as floating unix seconds, qty as string
class GammaGenerator
{
    public volatile bool DuplicateEnabled = false;
    public volatile int MessagesPerSecond = 20;

    private decimal _price = 65000m;
    private readonly Random _rnd = new();
    private byte[]? _last;

    public async Task RunForSocketAsync(WebSocket socket, Action onClosed, CancellationToken ct)
    {
        try
        {
            var delay = ComputeDelay();
            while (socket.State == WebSocketState.Open && !ct.IsCancellationRequested)
            {
                var msg = Generate();
                _last = msg;
                await socket.SendAsync(msg, WebSocketMessageType.Text, true, ct);

                if (DuplicateEnabled && _rnd.NextDouble() < 0.12)
                {
                    await Task.Delay(40, ct);
                    if (socket.State == WebSocketState.Open)
                        await socket.SendAsync(msg, WebSocketMessageType.Text, true, ct);
                }

                await Task.Delay(delay, ct);
                delay = ComputeDelay();
            }
        }
        catch { }
        finally
        {
            onClosed();
            try { await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "bye", CancellationToken.None); } catch { }
        }
    }

    private int ComputeDelay() => Math.Max(1, 1000 / Math.Max(1, MessagesPerSecond));

    private byte[] Generate()
    {
        var delta = (decimal)(_rnd.NextDouble() * 2 - 1);
        _price = Math.Round(_price + delta, 2);
        var qty = (Math.Round((decimal)_rnd.NextDouble() * 10m + 0.0001m, 6)).ToString("F6");

        var payload = new
        {
            symbol = "BTC/USDT",
            data = new
            {
                last = _price,
                qty = qty,
                time = DateTimeOffset.UtcNow.ToUnixTimeSeconds() + (DateTimeOffset.UtcNow.Millisecond / 1000.0)
            }
        };

        return JsonSerializer.SerializeToUtf8Bytes(payload);
    }
}
