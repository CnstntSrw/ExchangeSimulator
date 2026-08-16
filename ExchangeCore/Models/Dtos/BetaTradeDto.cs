using System.Text.Json.Serialization;

namespace ExchangeCore.Models.Dtos;

/// <summary>
/// Биржа 2: Beta (Компактный DTO, строки для точности, ISO-8601)
/// </summary>
public record BetaTradeDto(
    [property: JsonPropertyName("s")] string Symbol,
    [property: JsonPropertyName("p")] string Price,
    [property: JsonPropertyName("v")] string Volume,
    [property: JsonPropertyName("t")] string Time,
    [property: JsonPropertyName("m")] int Maker,
    [property: JsonPropertyName("id")] string Id
)
{
    [JsonPropertyName("e")]
    public string Event => "t";
}
