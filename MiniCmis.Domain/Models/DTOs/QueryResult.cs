using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace MiniCmis.Domain.Models.Dto
{
    /// <summary>
    /// Réponse d'une requête CMIS (browser binding) : { results, hasMoreItems, numItems }.
    /// </summary>
    public class QueryResult
    {
        [JsonPropertyName("results")]
        public List<CmisQueryRow> Results { get; set; } = new List<CmisQueryRow>();

        [JsonPropertyName("hasMoreItems")]
        public bool HasMoreItems { get; set; }

        [JsonPropertyName("numItems")]
        public int NumItems { get; set; }
    }

    /// <summary>
    /// Une ligne de résultat : le dictionnaire des propriétés indexé par identifiant de propriété.
    /// </summary>
    public class CmisQueryRow
    {
        [JsonPropertyName("properties")]
        public Dictionary<string, CmisFullPropertyDto> Properties { get; set; } = new Dictionary<string, CmisFullPropertyDto>();

        [JsonPropertyName("exactACL")]
        public bool ExactACL { get; set; } = true;
    }
}
