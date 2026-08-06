namespace MiniCmis.Domain.Models.Entities
{
    public class PropertyDefinition
    {
        public required string Id { get; set; }
        public required string TypeId { get; set; }
        public required string LocalName { get; set; }
        public required string DataType { get; set; }
        public required string Cardinality { get; set; }
        public required string Updatability { get; set; }
        public required bool Required { get; set; }
        public required bool Queryable { get; set; }
        public ObjectType? Type { get; set; }
    }
}
