namespace MiniCmis.Domain.Models.Dto;

public class CmisObjectDto
{
    public string ObjectId { get; set; } = "";
    public string Name { get; set; } = "";
    public string? Path { get; set; }
    public string ObjectTypeId { get; set; } = "";
    public string Value { get; set; } = "";
    public string BaseType { get; set; }= "";
}