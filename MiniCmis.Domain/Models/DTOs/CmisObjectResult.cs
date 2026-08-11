namespace MiniCmis.Domain.Models.Dto
{
    public class CmisObjectResult
    {
        public CmisObjectProperties Properties { get; set; } = new();
    }

    public class CmisObjectProperties
    {
        public string ObjectId { get; set; } = "";
        public string Name { get; set; } = "";
        public string Path { get; set; } = "";
        public string ObjectTypeId { get; set; } = "";
    }

    public class CmisChildrenResult
    {
        public List<CmisObjectResult> Objects { get; set; } = new();
    }

    public class CmisParentsResult
    {
        public List<CmisObjectResult> Parents { get; set; } = new();
    }
}