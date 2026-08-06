namespace MiniCmis.Domain.Models.Dto;

public class TypeChildDto
{
    public string Id { get; set; } = "";
    public string LocalName { get; set; } = "";
    public string LocalNamespace { get; set; } = "http://apache.org";
    public string DisplayName { get; set; } = "";
    public string QueryName { get; set; } = "";
    public string Description { get; set; } = "";
    public string BaseId { get; set; } = "";
    public bool Creatable { get; set; } = true;
    public bool Fileable { get; set; } = true;
    public bool Queryable { get; set; } = true;
    public bool FulltextIndexed { get; set; } = false;
    public bool IncludedInSupertypeQuery { get; set; } = true;
    public bool ControllablePolicy { get; set; } = true;
    public bool ControllableACL { get; set; } = true;
    public bool Versionable { get; set; } = false;
    public string ContentStreamAllowed { get; set; } = "allowed";
}