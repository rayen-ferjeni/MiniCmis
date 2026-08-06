namespace MiniCmis.Domain.Models.Dto;

public class TypeDefinitionDto
{
    public string Id { get; set; } = "";
    public string BaseId { get; set; } = "";
    public string? ParentId { get; set; }
    public string LocalName { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string QueryName { get; set; } = "";
    public bool Creatable { get; set; } = true;
    public bool Fileable { get; set; } = true;
    public bool Queryable { get; set; } = true;
    public bool ControllablePolicy { get; set; } = false;
    public bool ControllableAcl { get; set; } = false;
    public bool IncludedInSupertypeQuery { get; set; } = true;
    public bool FullTextIndexed { get; set; } = false;
    public Dictionary<string, CmisPropertyDto> PropertyDefinitions { get; set; } = new();
}