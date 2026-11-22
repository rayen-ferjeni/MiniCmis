using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniCmis.Api.Data;
using MiniCmis.Api.Services;
using MiniCmis.Domain.Models.Dto;
using MiniCmis.Domain.Models.Entities;
using System.Globalization;
using System.Text.RegularExpressions;

namespace MiniCmis.Api.Controllers;

[ApiController]
[Route("repo")]
public class QueryController : ControllerBase
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    private readonly MiniCmisDbContext _db;

    public QueryController(MiniCmisDbContext db)
    {
        _db = db;
    }

    
    [HttpPost]
    public IActionResult Query(
        [FromForm] string statement,
        [FromForm] string? cmisaction,
        [FromForm] int? maxItems,
        [FromForm] int? skipCount)
    {
        if (!string.IsNullOrEmpty(cmisaction) && !cmisaction.Equals("query", StringComparison.OrdinalIgnoreCase))
            return BadRequest(new CmisErrorDto { Exception = "invalidArgument", Message = $"cmisaction '{cmisaction}' inconnu" });

        if (!CmisQueryParser.TryParse(statement, out var parsedQuery, out var parseError))
            return BadRequest(new CmisErrorDto { Exception = "invalidArgument", Message = parseError });

        var typeId = ResolveTypeId(parsedQuery.TypeId);
        if (typeId == null)
            return BadRequest(new CmisErrorDto { Exception = "invalidArgument", Message = $"Type '{parsedQuery.TypeId}' inconnu" });

        var mapper = new CmisPropertyMapper(_db);
        var definitions = mapper.GetEffectiveDefinitions(typeId);
        var knownNames = CmisPropertyMapper.GetKnownPropertyNames(definitions);

        foreach (var name in parsedQuery.Conditions.Select(c => c.PropertyName)
                     .Concat(parsedQuery.SelectedColumns)
                     .Concat(parsedQuery.OrderByProperty == null ? Array.Empty<string>() : new[] { parsedQuery.OrderByProperty }))
        {
            if (!knownNames.Contains(name))
                return BadRequest(new CmisErrorDto { Exception = "invalidArgument", Message = $"Propriété '{name}' inconnue pour '{typeId}'" });
        }

    
        var queriedTypeIds = mapper.GetTypeAndDescendants(typeId);

        var candidates = _db.CmisObjects.AsNoTracking()
            .Where(o => queriedTypeIds.Contains(o.TypeId))
            .ToList();

        var candidateIds = candidates.Select(o => o.Id).ToList();
        var storedValues = _db.ObjectProperties.AsNoTracking()
            .Where(p => candidateIds.Contains(p.ObjectId))
            .ToList()
            .GroupBy(p => p.ObjectId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<ObjectProperty>)g.ToList());

        var matches = new List<Dictionary<string, CmisFullPropertyDto>>();
        foreach (var obj in candidates)
        {
            var properties = mapper.BuildProperties(
                obj,
                definitions,
                storedValues.TryGetValue(obj.Id, out var values) ? values : Array.Empty<ObjectProperty>());

            if (parsedQuery.Conditions.All(condition => Matches(properties, condition)))
                matches.Add(properties);
        }

        if (parsedQuery.OrderByProperty != null)
        {
            var comparer = new PropertyValueComparer();
            var orderBy = parsedQuery.OrderByProperty;

            matches = (parsedQuery.OrderDescending
                    ? matches.OrderByDescending(p => CmisPropertyMapper.Resolve(p, orderBy)?.Value, comparer)
                    : matches.OrderBy(p => CmisPropertyMapper.Resolve(p, orderBy)?.Value, comparer))
                .ToList();
        }

        var skip = Math.Max(0, skipCount ?? 0);
        var take = maxItems.HasValue && maxItems.Value >= 0 ? maxItems.Value : matches.Count;
        var page = matches.Skip(skip).Take(take).ToList();

        var result = new QueryResult
        {
            NumItems = matches.Count,
            HasMoreItems = skip + page.Count < matches.Count,
            Results = page
                .Select(properties => new CmisQueryRow { Properties = Project(properties, parsedQuery.SelectedColumns) })
                .ToList()
        };

        return Ok(result);
    }

   
    private string? ResolveTypeId(string requestedTypeId)
    {
        var lowered = requestedTypeId.ToLowerInvariant();

        var registered = _db.ObjectTypes.AsNoTracking()
            .Where(t => t.Id.ToLower() == lowered)
            .Select(t => t.Id)
            .FirstOrDefault();

        if (registered != null) return registered;

       
        return _db.CmisObjects.AsNoTracking()
            .Where(o => o.TypeId.ToLower() == lowered)
            .Select(o => o.TypeId)
            .FirstOrDefault();
    }

    
    private static Dictionary<string, CmisFullPropertyDto> Project(
        Dictionary<string, CmisFullPropertyDto> properties,
        IReadOnlyList<string> selectedColumns)
    {
        if (selectedColumns.Count == 0) return properties;

        var projected = new Dictionary<string, CmisFullPropertyDto>();
        foreach (var column in selectedColumns)
        {
            var property = CmisPropertyMapper.Resolve(properties, column);
            if (property != null)
                projected[property.Id] = property;
        }

        return projected;
    }

    private static bool Matches(Dictionary<string, CmisFullPropertyDto> properties, QueryCondition condition)
    {
        var property = CmisPropertyMapper.Resolve(properties, condition.PropertyName);
        if (property == null) return false;

        var actual = property.Value;

        if (condition.Operator == QueryOperator.IsNull) return actual == null;
        if (condition.Operator == QueryOperator.IsNotNull) return actual != null;
        if (actual == null) return false;

       
        if (actual is System.Collections.IEnumerable collection && actual is not string)
        {
            var items = collection.Cast<object?>().ToList();

            if (condition.Operator is QueryOperator.NotEqual or QueryOperator.NotLike)
                return items.All(item => MatchesScalar(item, property.Type, condition));

            return items.Any(item => MatchesScalar(item, property.Type, condition));
        }

        return MatchesScalar(actual, property.Type, condition);
    }

    private static bool MatchesScalar(object? actual, string propertyType, QueryCondition condition)
    {
        if (actual == null) return false;

        var expected = condition.Value ?? "";

        if (condition.Operator is QueryOperator.Like or QueryOperator.NotLike)
        {
            var isMatch = Regex.IsMatch(Convert.ToString(actual, Inv) ?? "", LikeToRegex(expected));
            return condition.Operator == QueryOperator.Like ? isMatch : !isMatch;
        }

        int comparison;

        if (actual is bool actualBool)
        {
            if (!TryParseBoolean(expected, out var expectedBool)) return false;
            comparison = actualBool.CompareTo(expectedBool);
        }
        else if (IsNumeric(actual))
        {
            if (!TryParseNumeric(expected, propertyType, out var expectedNumber)) return false;
            comparison = Convert.ToDecimal(actual, Inv).CompareTo(expectedNumber);
        }
        else
        {
            comparison = string.CompareOrdinal(Convert.ToString(actual, Inv), expected);
        }

        return condition.Operator switch
        {
            QueryOperator.Equal => comparison == 0,
            QueryOperator.NotEqual => comparison != 0,
            QueryOperator.GreaterThan => comparison > 0,
            QueryOperator.GreaterOrEqual => comparison >= 0,
            QueryOperator.LessThan => comparison < 0,
            QueryOperator.LessOrEqual => comparison <= 0,
            _ => false
        };
    }

    
    private static string LikeToRegex(string pattern)
    {
        var regex = new System.Text.StringBuilder("^");

        foreach (var c in pattern)
        {
            regex.Append(c switch
            {
                '%' => ".*",
                '_' => ".",
                _ => Regex.Escape(c.ToString())
            });
        }

        return regex.Append('$').ToString();
    }

    private static bool IsNumeric(object value) =>
        value is long or int or short or decimal or double or float;

    private static bool TryParseBoolean(string raw, out bool value)
    {
        if (bool.TryParse(raw, out value)) return true;

        if (raw == "1") { value = true; return true; }
        if (raw == "0") { value = false; return true; }

        value = false;
        return false;
    }

    private static bool TryParseNumeric(string raw, string propertyType, out decimal value)
    {
        if (decimal.TryParse(raw, NumberStyles.Float, Inv, out value)) return true;

      
        if (propertyType == "datetime")
        {
            var epoch = CmisPropertyMapper.ToEpochMillisOrNull(raw);
            if (epoch.HasValue)
            {
                value = epoch.Value;
                return true;
            }
        }

        value = 0;
        return false;
    }

   
    private sealed class PropertyValueComparer : IComparer<object?>
    {
        public int Compare(object? x, object? y)
        {
            if (x == null && y == null) return 0;
            if (x == null) return -1;
            if (y == null) return 1;

            if (x is bool boolX && y is bool boolY) return boolX.CompareTo(boolY);

            if (IsNumeric(x) && IsNumeric(y))
                return Convert.ToDecimal(x, Inv).CompareTo(Convert.ToDecimal(y, Inv));

            return string.CompareOrdinal(Convert.ToString(x, Inv), Convert.ToString(y, Inv));
        }
    }
}
