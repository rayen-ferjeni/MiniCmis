using Microsoft.AspNetCore.Mvc;
using MiniCmis.Api.Data;
using MiniCmis.Api.Models.Dto;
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
    public IActionResult Query([FromForm] string statement)
    {
        var match = Regex.Match(statement, @"SELECT \* FROM (\w+) WHERE (\w+) ([<>=]) (\S+)", RegexOptions.IgnoreCase);
        if (!match.Success)
            return BadRequest(new CmisErrorDto { Exception = "invalidArgument", Message = "Requête non supportée" });

        var typeId = match.Groups[1].Value;
        var propName = match.Groups[2].Value;
        var op = match.Groups[3].Value;
        var rawValue = match.Groups[4].Value;

        var propDef = _db.PropertyDefinitions.FirstOrDefault(p => p.TypeId == typeId && (p.LocalName == propName || p.Id == propName));
        if (propDef == null)
            return BadRequest(new CmisErrorDto { Exception = "invalidArgument", Message = $"Propriété '{propName}' inconnue pour '{typeId}'" });

        var candidates = _db.CmisObjects.Where(o => o.TypeId == typeId).ToList();

        var results = candidates.Where(obj =>
        {
            var prop = _db.ObjectProperties.FirstOrDefault(p => p.ObjectId == obj.Id && p.PropertyDefId == propDef.Id);
            if (prop == null) return false;

            if (propDef.DataType == "decimal")
            {
                double.TryParse(prop.Value, out var actual);
                double.TryParse(rawValue, out var target);
                return op switch { ">" => actual > target, "<" => actual < target, "=" => actual == target, _ => false };
            }

            return op == "=" && prop.Value == rawValue;
        }).ToList();

        var objects = results.Select(o => new { properties = new CmisObjectDto { ObjectId = o.Id, Name = o.Name, ObjectTypeId = o.TypeId } });

        return Ok(new { objects });
    }
}