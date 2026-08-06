namespace MiniCmis.Domain.Models.Entities
{
    public class ObjectType
    {
        public required string Id { get; set; }
        public required string BaseType { get; set; }
        public string ?ParentTypeId { get; set; }
        public ObjectType? ParentType { get; set;}
        public required string DisplayName { get; set; }
        public List<PropertyDefinition> PropertyDefinitions { get; set; } = new();
    }


    }
