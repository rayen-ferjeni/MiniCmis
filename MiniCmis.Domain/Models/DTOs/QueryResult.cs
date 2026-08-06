
using MiniCmis.Domain.Models.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace MiniCmis.Domain.Models.Dto
{
    public class QueryResult
    {
        public List <CmisProperties> Results { get; set; } = new List<CmisProperties>();
    }
    public class CmisProperties
    {
        public List <Dictionary<string, CmisFullPropertyDto>> Properties { get; set; } = new List<Dictionary<string, CmisFullPropertyDto>>();
    }
}
