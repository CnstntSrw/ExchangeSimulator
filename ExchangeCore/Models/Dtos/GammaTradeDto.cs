using System.Text.Json.Serialization;

namespace ExchangeCore.Models.Dtos;

/// <summary>
/// Биржа 3: Gamma (Вложенный DTO, timestamp в секундах с плавающей точкой)
/// </summary>
public record GammaTradeDto(
    [property: JsonPropertyName("instrument")] string Instrument,
    [property: JsonPropertyName("data")] GammaTradeDataDto Data
)
{
    [JsonPropertyName("channel")]
    public string Channel => "trades";
}
