using Microsoft.AspNetCore.Mvc;
using MiniCmis.Api.Data;
using MiniCmis.Domain.Models.Dto;
using MiniCmis.Domain.Models.Entities;


namespace MiniCmis.Api.Controllers;

[ApiController]
[Route("root")]
public class ObjectsController : ControllerBase
{
    private readonly MiniCmisDbContext _db;

    public ObjectsController(MiniCmisDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public IActionResult Get(string? objectId, string? cmisselector)
    {
        var id = objectId ?? "folder-root";

        return cmisselector switch
        {
            "object" or null => GetObject(id),
            "children" => GetChildren(id),
            "parents" => GetParents(id),
            "content" => GetContent(id),
            _ => BadRequest(new CmisErrorDto { Exception = "invalidArgument", Message = $"cmisselector '{cmisselector}' inconnu" })
        };
    }

    [HttpPost]
    public IActionResult Post(string? objectId, [FromForm] string cmisaction, [FromForm] string[] propertyId, [FromForm] string[] propertyValue, [FromForm] string? targetFolderId, [FromForm] IFormFile? file)
    {
        return cmisaction switch
        {
            "createFolder" => CreateFolder(objectId, propertyId, propertyValue),
            "createDocument" => CreateDocument(objectId, propertyId, propertyValue, file),
            "update" => Update(objectId, propertyId, propertyValue),
            "delete" => Delete(objectId),
            "deleteTree" => DeleteTree(objectId),
            "move" => Move(objectId, targetFolderId),
            _ => BadRequest(new CmisErrorDto { Exception = "invalidArgument", Message = $"cmisaction '{cmisaction}' inconnu" })
        };
    }

    private IActionResult GetObject(string id)
    {
        var obj = _db.CmisObjects.FirstOrDefault(o => o.Id == id);
        if (obj == null)
            return NotFound(new CmisErrorDto { Exception = "objectNotFound", Message = $"Objet '{id}' introuvable" });

        return Ok(new { properties = ToDto(obj) });
    }

    private IActionResult GetChildren(string folderId)
    {
        var children = _db.CmisObjects
            .Where(o => o.ParentFolderId == folderId)
            .Select(o => new { properties = ToDto(o) })
            .ToList();

        return Ok(new { objects = children });
    }

    private IActionResult GetParents(string objectId)
    {
        var obj = _db.CmisObjects.FirstOrDefault(o => o.Id == objectId);
        if (obj?.ParentFolderId == null)
            return Ok(new { parents = new object[] { } });

        var parent = _db.CmisObjects.FirstOrDefault(o => o.Id == obj.ParentFolderId);
        return Ok(new { parents = new[] { new { properties = ToDto(parent!) } } });
    }

    private IActionResult GetContent(string id)
    {
        var obj = _db.CmisObjects.FirstOrDefault(o => o.Id == id);
        if (obj == null || obj.ContentStreamRef == null)
            return NotFound(new CmisErrorDto { Exception = "objectNotFound", Message = $"Contenu introuvable pour '{id}'" });

        var bytes = System.IO.File.ReadAllBytes(obj.ContentStreamRef);
        var mimeType = string.IsNullOrWhiteSpace(obj.MimeType) ? "application/octet-stream" : obj.MimeType;
        return File(bytes, mimeType, obj.Name);
    }
    private IActionResult CreateFolder(string? parentFolderId, string[] propertyId, string[] propertyValue)
    {
        var props = ToDict(propertyId, propertyValue);
        if (!props.TryGetValue("cmis:name", out var name))
            return BadRequest(new CmisErrorDto { Exception = "invalidArgument", Message = "cmis:name est obligatoire" });

        var newFolder = new CmisObject
        {
            Id = Guid.NewGuid().ToString(),
            TypeId = "cmis:folder",
            Name = name,
            ParentFolderId = parentFolderId,
            BaseType = "folder",
            CreatedDate = DateTime.UtcNow,
            ModifiedDate = DateTime.UtcNow
        };

        _db.CmisObjects.Add(newFolder);
        _db.SaveChanges();

        return Ok(new { properties = ToDto(newFolder) });
    }

    private IActionResult CreateDocument(string? parentFolderId, string[] propertyId, string[] propertyValue, IFormFile? file)
    {
        if (file == null)
            return BadRequest(new CmisErrorDto { Exception = "invalidArgument", Message = "Aucun fichier fourni" });

        var props = ToDict(propertyId, propertyValue);
        if (!props.TryGetValue("cmis:name", out var name))
            return BadRequest(new CmisErrorDto { Exception = "invalidArgument", Message = "cmis:name est obligatoire" });

        var uploadsDir = Path.Combine(Directory.GetCurrentDirectory(), "uploads");
        Directory.CreateDirectory(uploadsDir);

        var newId = Guid.NewGuid().ToString();
        var filePath = Path.Combine(uploadsDir, newId + "_" + file.FileName);

        using (var stream = new FileStream(filePath, FileMode.Create))
        {
            file.CopyTo(stream);
        }

        var newDoc = new CmisObject
        {
            Id = newId,
            TypeId = props.GetValueOrDefault("cmis:objectTypeId", "cmis:document"),
            Name = name,
            ParentFolderId = parentFolderId,
            BaseType = "document",
            ContentStreamRef = filePath,
            MimeType = file.ContentType,
            Length = file.Length,
            CreatedDate = DateTime.UtcNow,
            ModifiedDate = DateTime.UtcNow
        };

        _db.CmisObjects.Add(newDoc);
        _db.SaveChanges();

        foreach(var kvp in props)
{
            if (kvp.Key.StartsWith("cmis:")) continue; // on ignore les propriétés système (déjà gérées)

            var propDef = _db.PropertyDefinitions.FirstOrDefault(p => p.TypeId == newDoc.TypeId && p.LocalName == kvp.Key);
            if (propDef != null)
            {
                _db.ObjectProperties.Add(new ObjectProperty
                {
                    ObjectId = newDoc.Id,
                    PropertyDefId = propDef.Id,
                    Value = kvp.Value
                });
            }
        }
        _db.SaveChanges();

        return Ok(new { properties = ToDto(newDoc) });
    }

    private IActionResult Update(string? objectId, string[] propertyId, string[] propertyValue)
    {
        var obj = _db.CmisObjects.FirstOrDefault(o => o.Id == objectId);
        if (obj == null)
            return NotFound(new CmisErrorDto { Exception = "objectNotFound", Message = $"Objet '{objectId}' introuvable" });

        var props = ToDict(propertyId, propertyValue);
        if (props.TryGetValue("cmis:name", out var newName))
            obj.Name = newName;

        obj.ModifiedDate = DateTime.UtcNow;
        _db.SaveChanges();

        return Ok(new { properties = ToDto(obj) });
    }

    private IActionResult Move(string? objectId, string? targetFolderId)
    {
        var obj = _db.CmisObjects.FirstOrDefault(o => o.Id == objectId);
        if (obj == null)
            return NotFound(new CmisErrorDto { Exception = "objectNotFound", Message = $"Objet '{objectId}' introuvable" });

        var target = _db.CmisObjects.FirstOrDefault(o => o.Id == targetFolderId);
        if (target == null)
            return NotFound(new CmisErrorDto { Exception = "objectNotFound", Message = $"Dossier cible '{targetFolderId}' introuvable" });

        obj.ParentFolderId = targetFolderId;
        obj.ModifiedDate = DateTime.UtcNow;
        _db.SaveChanges();

        return Ok(new { properties = ToDto(obj) });
    }

    private IActionResult Delete(string? objectId)
    {
        var obj = _db.CmisObjects.FirstOrDefault(o => o.Id == objectId);
        if (obj == null)
            return NotFound(new CmisErrorDto { Exception = "objectNotFound", Message = $"Objet '{objectId}' introuvable" });

        bool hasChildren = _db.CmisObjects.Any(o => o.ParentFolderId == objectId);
        if (hasChildren)
            return Conflict(new CmisErrorDto { Exception = "constraint", Message = "Le dossier n'est pas vide, utilisez deleteTree" });

        _db.CmisObjects.Remove(obj);
        _db.SaveChanges();

        return Ok();
    }

    private IActionResult DeleteTree(string? objectId)
    {
        var obj = _db.CmisObjects.FirstOrDefault(o => o.Id == objectId);
        if (obj == null)
            return NotFound(new CmisErrorDto { Exception = "objectNotFound", Message = $"Objet '{objectId}' introuvable" });

        var toDelete = new List<CmisObject> { obj };
        CollectChildren(objectId!, toDelete);

        _db.CmisObjects.RemoveRange(toDelete);
        _db.SaveChanges();

        return Ok();
    }

    private void CollectChildren(string parentId, List<CmisObject> collected)
    {
        var children = _db.CmisObjects.Where(o => o.ParentFolderId == parentId).ToList();
        foreach (var child in children)
        {
            collected.Add(child);
            CollectChildren(child.Id, collected);
        }
    }

    private static CmisObjectDto ToDto(CmisObject obj)
    {
        return new()
        {
            ObjectId = obj.Id,
            Name = obj.Name,
            Path = obj.Name == "root" ? "/" : $"/{obj.Name}",
            ObjectTypeId = obj.TypeId      
        };
    }

    private static Dictionary<string, string> ToDict(string[] propertyId, string[] propertyValue)
    {
        var props = new Dictionary<string, string>();
        for (int i = 0; i < propertyId.Length; i++)
            props[propertyId[i]] = propertyValue[i];
        return props;
    }
}