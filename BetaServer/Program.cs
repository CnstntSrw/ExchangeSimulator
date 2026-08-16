using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();
app.Urls.Add("http://localhost:5002");
app.UseWebSockets();

var generator = new BetaGenerator();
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
            try { s.CloseAsync(WebSocketCloseStatus.NormalClosure, "bye", CancellationToken.None).Wait(); } catch { }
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

// Beta generator: compact field names, price as string, ISO timestamp, maker flag as int
class BetaGenerator
{
    public volatile bool DuplicateEnabled = false;
    public volatile int MessagesPerSecond = 50;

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

                if (DuplicateEnabled && _rnd.NextDouble() < 0.15)
                {
                    await Task.Delay(30, ct);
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
        var vol = Math.Round((decimal)_rnd.NextDouble() * 5m + 0.0001m, 6);

        var payload = new Dictionary<string, object>
        {
            ["s"] = "BTCUSDT",
            ["p"] = _price.ToString("F2"),   // price as string
            ["q"] = vol.ToString("F6"),
            ["t"] = DateTime.UtcNow.ToString("o"),
            ["m"] = _rnd.Next(2),
            ["i"] = Guid.NewGuid().ToString("N")[..10]
        };

        return JsonSerializer.SerializeToUtf8Bytes(payload);
    }
}
