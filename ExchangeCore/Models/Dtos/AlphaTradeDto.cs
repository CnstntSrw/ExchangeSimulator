using System.Text.Json.Serialization;

namespace ExchangeCore.Models.Dtos;

/// <summary>
/// Биржа 1: Alpha (REST-style, float, millis timestamp)
/// </summary>
public record AlphaTradeDto(
    [property: JsonPropertyName("symbol")] string Symbol,
    [property: JsonPropertyName("trade_price")] decimal TradePrice,
    [property: JsonPropertyName("trade_amount")] decimal TradeAmount,
    [property: JsonPropertyName("timestamp_ms")] long TimestampMs,
    [property: JsonPropertyName("buyer_is_maker")] bool BuyerIsMaker,
    [property: JsonPropertyName("trade_id")] string TradeId
)
{
    [JsonPropertyName("event_type")]
    public string EventType => "trade_update";
}
