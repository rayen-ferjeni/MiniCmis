using Microsoft.EntityFrameworkCore;
using MiniCmis.Api.Data;
using MiniCmis.Domain.Models.Dto;
using MiniCmis.Domain.Models.Entities;
using System.Globalization;
using System.Text.Json;

namespace MiniCmis.Api.Services;

/// <summary>
/// Construit le dictionnaire complet des propriétés CMIS d'un objet :
/// les propriétés système (cmis:*) du type de base, plus les propriétés déclarées
/// par le type de l'objet et par ses types parents.
/// </summary>
public class CmisPropertyMapper
{
    private const string DefaultUser = "admin";
    private static readonly DateTime UnixEpoch = new(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    /// <summary>Descripteur d'une propriété système CMIS.</summary>
    private sealed record SystemProperty(string Id, string DisplayName, string Type, string Cardinality = "single");

    private static readonly SystemProperty[] CommonSystemProperties =
    {
        new("cmis:objectId", "Object Id", "id"),
        new("cmis:baseTypeId", "Base Type Id", "id"),
        new("cmis:objectTypeId", "Object Type Id", "id"),
        new("cmis:secondaryObjectTypeIds", "Secondary Type Ids", "id", "multi"),
        new("cmis:name", "Name", "string"),
        new("cmis:description", "Description", "string"),
        new("cmis:createdBy", "Created By", "string"),
        new("cmis:creationDate", "Creation Date", "datetime"),
        new("cmis:lastModifiedBy", "Last Modified By", "string"),
        new("cmis:lastModificationDate", "Last Modification Date", "datetime"),
        new("cmis:changeToken", "Change Token", "string")
    };

    private static readonly SystemProperty[] DocumentSystemProperties =
    {
        new("cmis:isImmutable", "Is Immutable", "boolean"),
        new("cmis:isLatestVersion", "Is Latest Version", "boolean"),
        new("cmis:isMajorVersion", "Is Major Version", "boolean"),
        new("cmis:isLatestMajorVersion", "Is Latest Major Version", "boolean"),
        new("cmis:isPrivateWorkingCopy", "Is Private Working Copy", "boolean"),
        new("cmis:versionLabel", "Version Label", "string"),
        new("cmis:versionSeriesId", "Version Series Id", "id"),
        new("cmis:isVersionSeriesCheckedOut", "Is Verison Series Checked Out", "boolean"),
        new("cmis:versionSeriesCheckedOutBy", "Version Series Checked Out By", "string"),
        new("cmis:versionSeriesCheckedOutId", "Version Series Checked Out Id", "id"),
        new("cmis:checkinComment", "Checkin Comment", "string"),
        new("cmis:contentStreamLength", "Content Stream Length", "integer"),
        new("cmis:contentStreamMimeType", "MIME Type", "string"),
        new("cmis:contentStreamFileName", "Filename", "string"),
        new("cmis:contentStreamId", "Content Stream Id", "id")
    };

    private static readonly SystemProperty[] FolderSystemProperties =
    {
        new("cmis:parentId", "Parent Id", "id"),
        new("cmis:path", "Path", "string"),
        new("cmis:allowedChildObjectTypeIds", "Allowed Child Object Type Ids", "id", "multi")
    };

    private readonly MiniCmisDbContext _db;
    private readonly Dictionary<string, List<PropertyDefinition>> _definitionsByType = new();
    private readonly Dictionary<string, CmisObject?> _objectCache = new();

    public CmisPropertyMapper(MiniCmisDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// Retourne les définitions de propriétés déclarées par le type et par toute sa chaîne de types parents.
    /// </summary>
    public List<PropertyDefinition> GetEffectiveDefinitions(string typeId)
    {
        if (_definitionsByType.TryGetValue(typeId, out var cached))
            return cached;

        var definitions = new List<PropertyDefinition>();
        var seenIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var visitedTypes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        var currentTypeId = typeId;
        while (currentTypeId != null && visitedTypes.Add(currentTypeId))
        {
            var currentId = currentTypeId;
            foreach (var definition in _db.PropertyDefinitions.Where(p => p.TypeId == currentId).ToList())
            {
                if (seenIds.Add(definition.Id))
                    definitions.Add(definition);
            }

            currentTypeId = _db.ObjectTypes
                .Where(t => t.Id == currentId)
                .Select(t => t.ParentTypeId)
                .FirstOrDefault();
        }

        _definitionsByType[typeId] = definitions;
        return definitions;
    }

    /// <summary>
    /// Tous les noms utilisables dans un WHERE, un SELECT ou un ORDER BY pour ce jeu de définitions :
    /// identifiants des propriétés système et, pour les propriétés du type, id / queryName / localName.
    /// </summary>
    public static HashSet<string> GetKnownPropertyNames(IReadOnlyList<PropertyDefinition> definitions)
    {
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var system in CommonSystemProperties.Concat(DocumentSystemProperties).Concat(FolderSystemProperties))
            names.Add(system.Id);

        foreach (var definition in definitions)
        {
            names.Add(definition.Id);
            names.Add(definition.LocalName);
        }

        return names;
    }

    /// <summary>Retrouve une propriété par son id, son queryName ou son localName.</summary>
    public static CmisFullPropertyDto? Resolve(Dictionary<string, CmisFullPropertyDto> properties, string name)
    {
        if (properties.TryGetValue(name, out var direct)) return direct;

        return properties.Values.FirstOrDefault(p =>
            string.Equals(p.Id, name, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(p.QueryName, name, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(p.LocalName, name, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>Retourne le type et tous ses sous-types (une requête sur un type inclut ses descendants).</summary>
    public List<string> GetTypeAndDescendants(string typeId)
    {
        var allTypes = _db.ObjectTypes.AsNoTracking().Select(t => new { t.Id, t.ParentTypeId }).ToList();

        var result = new List<string> { typeId };
        var pending = new Queue<string>();
        pending.Enqueue(typeId);

        while (pending.Count > 0)
        {
            var parent = pending.Dequeue();
            foreach (var child in allTypes.Where(t => t.ParentTypeId == parent))
            {
                if (result.Contains(child.Id, StringComparer.OrdinalIgnoreCase)) continue;
                result.Add(child.Id);
                pending.Enqueue(child.Id);
            }
        }

        return result;
    }

    /// <summary>
    /// Construit le dictionnaire de propriétés d'un objet, indexé par identifiant de propriété.
    /// </summary>
    public Dictionary<string, CmisFullPropertyDto> BuildProperties(
        CmisObject obj,
        IReadOnlyList<PropertyDefinition> definitions,
        IReadOnlyList<ObjectProperty> storedValues)
    {
        var properties = new Dictionary<string, CmisFullPropertyDto>();

        foreach (var system in CommonSystemProperties)
            properties[system.Id] = BuildSystemProperty(system, obj);

        var systemForBaseType = IsFolder(obj) ? FolderSystemProperties : DocumentSystemProperties;
        foreach (var system in systemForBaseType)
            properties[system.Id] = BuildSystemProperty(system, obj);

        var valuesByDefinition = storedValues
            .GroupBy(v => v.PropertyDefId)
            .ToDictionary(g => g.Key, g => g.First().Value, StringComparer.OrdinalIgnoreCase);

        foreach (var definition in definitions)
        {
            // Une définition ne peut pas masquer une propriété système.
            if (properties.ContainsKey(definition.Id)) continue;

            var type = NormalizeType(definition.DataType);
            var cardinality = string.Equals(definition.Cardinality, "multi", StringComparison.OrdinalIgnoreCase) ? "multi" : "single";
            valuesByDefinition.TryGetValue(definition.Id, out var raw);

            properties[definition.Id] = new CmisFullPropertyDto
            {
                Id = definition.Id,
                LocalName = definition.LocalName,
                DisplayName = definition.LocalName,
                QueryName = definition.Id.Contains(':') ? definition.Id : definition.LocalName,
                Type = type,
                Cardinality = cardinality,
                Value = ConvertValue(raw, type, cardinality)
            };
        }

        return properties;
    }

    private CmisFullPropertyDto BuildSystemProperty(SystemProperty system, CmisObject obj)
    {
        return new CmisFullPropertyDto
        {
            Id = system.Id,
            // Alfresco renvoie l'identifiant complet comme localName pour les propriétés système.
            LocalName = system.Id,
            DisplayName = system.DisplayName,
            QueryName = system.Id,
            Type = system.Type,
            Cardinality = system.Cardinality,
            Value = GetSystemValue(system.Id, obj)
        };
    }

    private object? GetSystemValue(string propertyId, CmisObject obj)
    {
        var hasContent = obj.ContentStreamRef != null;

        return propertyId switch
        {
            "cmis:objectId" => obj.Id,
            "cmis:baseTypeId" => BaseTypeId(obj),
            "cmis:objectTypeId" => obj.TypeId,
            "cmis:secondaryObjectTypeIds" => null,
            "cmis:name" => obj.Name,
            "cmis:description" => null,
            "cmis:createdBy" => DefaultUser,
            "cmis:creationDate" => ToEpochMillis(obj.CreatedDate),
            "cmis:lastModifiedBy" => DefaultUser,
            "cmis:lastModificationDate" => ToEpochMillis(obj.ModifiedDate),
            "cmis:changeToken" => ToEpochMillis(obj.ModifiedDate).ToString(CultureInfo.InvariantCulture),

            // Documents : pas de versioning dans MiniCmis, chaque document est sa propre version courante.
            "cmis:isImmutable" => false,
            "cmis:isLatestVersion" => true,
            "cmis:isMajorVersion" => true,
            "cmis:isLatestMajorVersion" => true,
            "cmis:isPrivateWorkingCopy" => false,
            "cmis:versionLabel" => null,
            "cmis:versionSeriesId" => obj.Id,
            "cmis:isVersionSeriesCheckedOut" => false,
            "cmis:versionSeriesCheckedOutBy" => null,
            "cmis:versionSeriesCheckedOutId" => null,
            "cmis:checkinComment" => null,
            "cmis:contentStreamLength" => hasContent ? obj.Length ?? 0L : null,
            "cmis:contentStreamMimeType" => hasContent ? obj.MimeType : null,
            "cmis:contentStreamFileName" => hasContent ? obj.Name : null,
            "cmis:contentStreamId" => null,

            // Dossiers.
            "cmis:parentId" => obj.ParentFolderId,
            "cmis:path" => BuildPath(obj),
            "cmis:allowedChildObjectTypeIds" => null,

            _ => null
        };
    }

    private string BuildPath(CmisObject obj)
    {
        var segments = new List<string>();
        var current = obj;
        var guard = 0;

        while (current != null && guard++ < 100)
        {
            if (current.ParentFolderId == null) break;   // la racine n'apparaît pas dans le chemin
            segments.Insert(0, current.Name);
            current = LoadObject(current.ParentFolderId);
        }

        return "/" + string.Join("/", segments);
    }

    private CmisObject? LoadObject(string id)
    {
        if (_objectCache.TryGetValue(id, out var cached)) return cached;

        var loaded = _db.CmisObjects.AsNoTracking().FirstOrDefault(o => o.Id == id);
        _objectCache[id] = loaded;
        return loaded;
    }

    private static bool IsFolder(CmisObject obj) =>
        (obj.BaseType ?? "").Contains("folder", StringComparison.OrdinalIgnoreCase);

    private static string BaseTypeId(CmisObject obj) => IsFolder(obj) ? "cmis:folder" : "cmis:document";

    public static long ToEpochMillis(DateTime value)
    {
        var utc = value.Kind == DateTimeKind.Unspecified
            ? DateTime.SpecifyKind(value, DateTimeKind.Utc)
            : value.ToUniversalTime();

        return (long)(utc - UnixEpoch).TotalMilliseconds;
    }

    /// <summary>Ramène le type stocké en base sur un type CMIS.</summary>
    public static string NormalizeType(string? dataType) => (dataType ?? "").Trim().ToLowerInvariant() switch
    {
        "bool" or "boolean" => "boolean",
        "int" or "int32" or "int64" or "long" or "integer" => "integer",
        "decimal" or "double" or "float" or "number" => "decimal",
        "date" or "datetime" or "timestamp" => "datetime",
        "id" => "id",
        "html" => "html",
        "uri" => "uri",
        _ => "string"
    };

    /// <summary>Convertit la valeur stockée (toujours une chaîne) vers le type CMIS déclaré.</summary>
    public static object? ConvertValue(string? raw, string type, string cardinality)
    {
        if (raw == null || raw.Length == 0) return null;

        if (cardinality == "multi")
        {
            var items = SplitMultiValue(raw).Select(v => ConvertScalar(v, type)).Where(v => v != null).ToList();
            return items.Count == 0 ? null : items;
        }

        return ConvertScalar(raw, type);
    }

    private static object? ConvertScalar(string raw, string type)
    {
        var value = raw.Trim();
        if (value.Length == 0) return null;

        switch (type)
        {
            case "boolean":
                if (bool.TryParse(value, out var boolean)) return boolean;
                if (value == "1") return true;
                if (value == "0") return false;
                return null;

            case "integer":
                return long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var integer)
                    ? integer
                    : null;

            case "decimal":
                return decimal.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var number)
                    ? number
                    : null;

            case "datetime":
                return ToEpochMillisOrNull(value);

            default:
                return value;
        }
    }

    /// <summary>Accepte un timestamp epoch en millisecondes ou une date ISO 8601.</summary>
    public static long? ToEpochMillisOrNull(string value)
    {
        if (long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var epoch))
            return epoch;

        if (DateTime.TryParse(value, CultureInfo.InvariantCulture,
                DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var parsed))
            return ToEpochMillis(parsed);

        return null;
    }

    private static IEnumerable<string> SplitMultiValue(string raw)
    {
        var value = raw.Trim();

        if (value.StartsWith('['))
        {
            List<string>? items = null;
            try
            {
                items = JsonSerializer.Deserialize<List<string>>(value);
            }
            catch (JsonException)
            {
                // Ce n'est pas un tableau JSON : on retombe sur la découpe par séparateur.
            }

            if (items != null) return items;
        }

        return value.Split(new[] { '|', ',' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }
}
