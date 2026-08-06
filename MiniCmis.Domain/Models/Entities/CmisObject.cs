namespace MiniCmis.Domain.Models.Entities
{
    public class CmisObject
    {
        public required string Id { get; set; }
        public required string TypeId { get; set; }
        public required string Name { get; set; }
        public string? ParentFolderId { get; set; }
        public required string BaseType { get; set; }
        public  string? ContentStreamRef { get; set; }
        public string? MimeType { get; set; }
        public long? Length { get; set; }
        public DateTime CreatedDate { get; set; }
        public DateTime ModifiedDate { get; set; }
       

        public List<ObjectProperty> Properties { get; set; } = new();
        
    }
}
