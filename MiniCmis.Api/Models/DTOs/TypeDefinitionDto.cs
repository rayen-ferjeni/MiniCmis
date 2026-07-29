namespace MiniCmis.Api.Models.Dto;

public class TypeDefinitionDto
{
    public string Id { get; set; } = "";
    public Dictionary<string, CmisPropertyDto> PropertyDefinitions { get; set; } = new();
}