using System.Text.Json.Serialization;

namespace ExchangeCore.Models.Dtos;

/// <summary>
/// Вложенный DTO для Gamma биржи
/// </summary>
public record GammaTradeDataDto(
    [property: JsonPropertyName("price")] decimal Price,
    [property: JsonPropertyName("size")] decimal Size,
    [property: JsonPropertyName("created_at")] double CreatedAt,
    [property: JsonPropertyName("side")] int Side
);
