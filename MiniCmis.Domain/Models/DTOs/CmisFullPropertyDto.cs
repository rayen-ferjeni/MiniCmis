using System.Text.Json.Serialization;

namespace MiniCmis.Domain.Models.Dto;

public class CmisFullPropertyDto
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("localName")]
    public string LocalName { get; set; } = "";

    [JsonPropertyName("displayName")]
    public string DisplayName { get; set; } = "";

    [JsonPropertyName("queryName")]
    public string QueryName { get; set; } = "";

    /// <summary>Type CMIS : string, boolean, integer, decimal, datetime, id, html, uri.</summary>
    [JsonPropertyName("type")]
    public string Type { get; set; } = "";

    /// <summary>single ou multi.</summary>
    [JsonPropertyName("cardinality")]
    public string Cardinality { get; set; } = "single";

    /// <summary>Valeur typée (les dates sont exprimées en millisecondes depuis l'epoch).</summary>
    [JsonPropertyName("value")]
    public object? Value { get; set; }
}
