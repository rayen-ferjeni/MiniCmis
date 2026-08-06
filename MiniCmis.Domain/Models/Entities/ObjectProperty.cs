namespace MiniCmis.Domain.Models.Entities
{
    public class ObjectProperty
    {
        public int Id { get; set; }
        public required string ObjectId { get; set; }
        public required string PropertyDefId { get; set; }
        public required string Value { get; set; }
    }
}
