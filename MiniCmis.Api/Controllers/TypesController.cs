using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniCmis.Api.Data;
using MiniCmis.Domain.Models.Dto;
namespace MiniCmis.Api.Controllers;

[ApiController]
[Route("repo")]
public class TypesController : ControllerBase
{
    private readonly MiniCmisDbContext _db;

    public TypesController(MiniCmisDbContext db)//constructeur
    {
        _db = db;
    }

    [HttpGet]
    public IActionResult Get(string cmisselector, string? typeId)
    {
        return cmisselector switch
        {
            "typeChildren" => GetTypeChildren(typeId),
            "typeDefinition" => GetTypeDefinition(typeId),

            _ => BadRequest(new CmisErrorDto { Exception = "invalidArgument", Message = $"cmisselector '{cmisselector}' inconnu" })
        };
    }

    private IActionResult GetTypeChildren(string? typeId)
    {
        var children = _db.ObjectTypes
            .Where(t => t.ParentTypeId == typeId)
            .Select(t => new TypeChildDto { Id = t.Id, QueryName = t.Id })
            .ToList();

        return Ok(new { types = children });
    }

    private IActionResult GetTypeDefinition(string? typeId)
    {
        var type = _db.ObjectTypes.Include(t => t.PropertyDefinitions).FirstOrDefault(t => t.Id == typeId);
        if (type == null)
            return NotFound(new CmisErrorDto { Exception = "objectNotFound", Message = $"Type '{typeId}' introuvable" });

        var allProps = new Dictionary<string, CmisPropertyDto>();
        var current = type;
        while (current != null)
        {
            var withProps = _db.ObjectTypes.Include(t => t.PropertyDefinitions).First(t => t.Id == current.Id);
            foreach (var p in withProps.PropertyDefinitions)
            {
                if (!allProps.ContainsKey(p.LocalName))
                    allProps[p.LocalName] = new CmisPropertyDto
                    {
                        Id = p.Id,
                        PropertyType = p.DataType,
                        Cardinality = p.Cardinality,
                        Required = p.Required,
                        Queryable = p.Queryable
                    };
            }
            current = current.ParentTypeId == null ? null : _db.ObjectTypes.FirstOrDefault(t => t.Id == current.ParentTypeId);
        }

        var result = new TypeDefinitionDto
        {
            Id = type.Id,
            BaseId = type.BaseType,
            ParentId = type.ParentTypeId,
            LocalName = type.Id,
            DisplayName = type.DisplayName,
            QueryName = type.Id,
            PropertyDefinitions = allProps
        };

        return Ok(result);
    }
}