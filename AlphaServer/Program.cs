using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();
app.Urls.Add("http://localhost:5001");
app.UseWebSockets();

var generator = new AlphaGenerator();
var connections = new List<WebSocket>();

// WebSocket endpoint
app.MapGet("/ws", async (HttpContext context) =>
{
    if (!context.WebSockets.IsWebSocketRequest)
    {
        context.Response.StatusCode = 400;
        return;
    }

    var ws = await context.WebSockets.AcceptWebSocketAsync();
    lock (connections) { connections.Add(ws); }

    await generator.RunForSocketAsync(ws, () => RemoveSocket(ws), context.RequestAborted);
});

// Control endpoints
app.MapPost("/control/disconnect", () =>
{
    lock (connections)
    {
        foreach (var s in connections.ToArray())
        {
            try { s.CloseAsync(WebSocketCloseStatus.NormalClosure, "server disconnect", CancellationToken.None).Wait(); } catch { }
        }
        connections.Clear();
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

void RemoveSocket(WebSocket s)
{
    lock (connections) { connections.Remove(s); }
}

// --- Alpha generator: numeric price, standard field names, timestamp milliseconds ---
class AlphaGenerator
{
    public volatile bool DuplicateEnabled = false;
    public volatile int MessagesPerSecond = 10;

    private decimal _price = 65000m;
    private readonly Random _rnd = new();
    private byte[]? _lastMessage;

    public async Task RunForSocketAsync(WebSocket socket, Action onClosed, CancellationToken ct)
    {
        try
        {
            var delay = ComputeDelay();
            while (socket.State == WebSocketState.Open && !ct.IsCancellationRequested)
            {
                var msg = GenerateMessage();
                _lastMessage = msg;
                await socket.SendAsync(msg, WebSocketMessageType.Text, true, ct);

                if (DuplicateEnabled && _rnd.NextDouble() < 0.1)
                {
                    // occasionally resend duplicate
                    await Task.Delay(50, ct);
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

    private int ComputeDelay()
    {
        var rate = Math.Max(1, MessagesPerSecond);
        return Math.Max(1, 1000 / rate);
    }

    private byte[] GenerateMessage()
    {
        var delta = (decimal)(_rnd.NextDouble() * 2 - 1);
        _price = Math.Round(_price + delta, 2);
        var volume = Math.Round((decimal)_rnd.NextDouble() * 2m + 0.001m, 6);

        var payload = new
        {
            ticker = "BTC-USDT",
            price = _price,                // numeric price
            volume = volume,
            timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            id = Guid.NewGuid().ToString("N")[..12]
        };

        return JsonSerializer.SerializeToUtf8Bytes(payload);
    }
}
