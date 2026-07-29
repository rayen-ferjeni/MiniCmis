namespace MiniCmis.Api.Models.Dto;

public class CmisPropertyDto
{
    public string Id { get; set; } = "";
    public string PropertyType { get; set; } = "";
    public string Cardinality { get; set; } = "";
    public bool Required { get; set; }
    public bool Queryable { get; set; }
}