namespace MiniCmis.Domain.Models.Dto;

public class CmisFullPropertyDto
{
    public string Id { get; set; } = "";
    public string LocalName { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string QueryName { get; set; } = "";
    public string Type { get; set; } = "";
    public string Cardinality { get; set; } = "single";
    public object? Value { get; set; }
}