using Microsoft.AspNetCore.Mvc;
using MiniCmis.Api.Data;
using Microsoft.EntityFrameworkCore;
using MiniCmis.Api.Models.Dto;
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
        var type = _db.ObjectTypes
            .Include(t => t.PropertyDefinitions)
            .FirstOrDefault(t => t.Id == typeId);

        if (type == null)
            return NotFound(new CmisErrorDto { Exception = "objectNotFound", Message = $"Type '{typeId}' introuvable" });

        var props = type.PropertyDefinitions.ToDictionary(
            p => p.LocalName,
            p => new CmisPropertyDto
            {
                Id = p.Id,
                PropertyType = p.DataType,
                Cardinality = p.Cardinality,
                Required = p.Required,
                Queryable = p.Queryable
            });

        var dto = new TypeDefinitionDto
        {
            Id = type.Id,
            PropertyDefinitions = props
        };
        return Ok(dto);
    }
}