using System.Text.Json.Serialization;

public sealed record ConvertAPIResponseDto(
    [property: JsonPropertyName("date")] DateOnly Date,
    [property: JsonPropertyName("base")] string BaseCurrency,
    [property: JsonPropertyName("quote")] string QuoteCurrency,
    [property: JsonPropertyName("rate")] decimal Rate);