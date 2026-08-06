using Microsoft.AspNetCore.Mvc;
using MiniCmis.Api.Data;
using MiniCmis.Domain.Models.Dto;
using MiniCmis.Domain.Models.Entities;
using System.Text.RegularExpressions;

namespace MiniCmis.Api.Controllers;

[ApiController]
[Route("repo")]
public class QueryController : ControllerBase
{
    private readonly MiniCmisDbContext _db;

    public QueryController(MiniCmisDbContext db)
    {
        _db = db;
    }

    [HttpPost]
    public IActionResult Query([FromForm] string statement, BuildProperty cmisProperties1)
    {
        var withWhereMatch = Regex.Match(statement, @"SELECT \* FROM (\w+) WHERE (.+)", RegexOptions.IgnoreCase);
        var withoutWhereMatch = Regex.Match(statement, @"SELECT \* FROM (\w+)\s*$", RegexOptions.IgnoreCase);

        string typeId;
        List<string> propNames = new List<string>();
        List<string> ops = new List<string>();
        List<string> values = new List<string>();

        if (withWhereMatch.Success)
        {
            typeId = withWhereMatch.Groups[1].Value;
            string whereClause = withWhereMatch.Groups[2].Value;

            MatchCollection conditionMatches = Regex.Matches(whereClause, @"(\w+)\s*([<>=])\s*'?([^'\s]+)'?");
            foreach (Match m in conditionMatches)
            {
                propNames.Add(m.Groups[1].Value);
                ops.Add(m.Groups[2].Value);
                values.Add(m.Groups[3].Value);
            }
        }
        else if (withoutWhereMatch.Success)
        {
            typeId = withoutWhereMatch.Groups[1].Value;
        }
        else
        {
            return BadRequest(new CmisErrorDto { Exception = "invalidArgument", Message = "Requête non supportée" });
        }

        for (int i = 0; i < propNames.Count; i++)
        {
            bool exists = _db.PropertyDefinitions.Any(p => p.TypeId == typeId && p.LocalName == propNames[i]);
            if (!exists)
                return BadRequest(new CmisErrorDto { Exception = "invalidArgument", Message = $"Propriété '{propNames[i]}' inconnue pour '{typeId}'" });
        }

        List<CmisObject> candidates = _db.CmisObjects.Where(o => o.TypeId == typeId).ToList();
        List<CmisObject> results = new List<CmisObject>();


        var QResult = new QueryResult();

        foreach (var obj in candidates)
        {
            bool matchesAll = true;
            for (int i = 0; i < propNames.Count; i++)
            {
                if (!MatchesCondition(obj, propNames[i], ops[i], values[i]))
                {
                    matchesAll = false;
                    break;
                }
            }
            if (matchesAll)
            {
                var cmisProperties = BuildFullProperties(obj);
                var dict = new Dictionary<string, object>();
               foreach(var cmisProperty in cmisProperties)
                {

                }


            }
               
        }

        var objects = results.Select(o => new { properties = BuildFullProperties(o) }).ToList();

        return Ok(new { objects });
    }

    private bool MatchesCondition(CmisObject obj, string propName, string op, string rawValue)
    {
        var propDef = _db.PropertyDefinitions.FirstOrDefault(p => p.TypeId == obj.TypeId && p.LocalName == propName);
        if (propDef == null) return false;

        var prop = _db.ObjectProperties.FirstOrDefault(p => p.ObjectId == obj.Id && p.PropertyDefId == propDef.Id);
        if (prop == null) return false;

        if (propDef.DataType == "decimal")
        {
            double.TryParse(prop.Value, out double actual);
            double.TryParse(rawValue, out double target);

            if (op == ">") return actual > target;
            if (op == "<") return actual < target;
            if (op == "=") return actual == target;
            return false;
        }

        return op == "=" && prop.Value == rawValue;
    }

    private Dictionary<string, object> BuildFullProperties(CmisObject obj)
    {
        var result = new Dictionary<string, object>
        {
            ["cmis:objectId"] = obj.Id,
            ["cmis:name"] = obj.Name,
            ["cmis:objectTypeId"] = obj.TypeId
        };

        var allProps = _db.ObjectProperties.Where(p => p.ObjectId == obj.Id).ToList();

        foreach (var p in allProps)
        {
            var def = _db.PropertyDefinitions.FirstOrDefault(d => d.Id == p.PropertyDefId);
            if (def != null)
                result[def.LocalName] = p.Value;
        }

        return result;
    }
}