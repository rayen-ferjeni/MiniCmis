using MiniCmis.Domain.Models.Entities;

namespace MiniCmis.Api.Controllers
{
    internal class BuildProperty
    {
        private CmisObject obj;

        public BuildProperty(CmisObject obj)
        {
            this.obj = obj;
        }
    }
}