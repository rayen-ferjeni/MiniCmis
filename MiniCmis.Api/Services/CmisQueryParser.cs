using System.Text.RegularExpressions;

namespace MiniCmis.Api.Services;

/// <summary>Opérateur d'une condition du WHERE.</summary>
public enum QueryOperator
{
    Equal,
    NotEqual,
    GreaterThan,
    GreaterOrEqual,
    LessThan,
    LessOrEqual,
    Like,
    NotLike,
    IsNull,
    IsNotNull
}

/// <summary>Une condition « propriété opérateur valeur » du WHERE.</summary>
public class QueryCondition
{
    public string PropertyName { get; set; } = "";
    public QueryOperator Operator { get; set; }

    /// <summary>Valeur littérale déjà déquotée. Null pour IS [NOT] NULL.</summary>
    public string? Value { get; set; }
}

/// <summary>Requête CQL analysée.</summary>
public class ParsedQuery
{
    public string TypeId { get; set; } = "";

    /// <summary>Colonnes du SELECT, vide si « SELECT * ».</summary>
    public List<string> SelectedColumns { get; set; } = new();

    public List<QueryCondition> Conditions { get; set; } = new();
    public string? OrderByProperty { get; set; }
    public bool OrderDescending { get; set; }
}

/// <summary>
/// Analyseur (volontairement minimaliste) du sous-ensemble de CMIS QL supporté :
/// SELECT (* | colonnes) FROM type [AS alias] [WHERE conditions liées par AND] [ORDER BY prop [ASC|DESC]].
/// </summary>
public static class CmisQueryParser
{
    private const string PropertyNamePattern = @"[A-Za-z_][\w:.\-]*";

    private static readonly Regex StatementRegex = new(
        @"^\s*SELECT\s+(?<select>.+?)\s+FROM\s+[""'\[]?(?<type>[\w:.\-]+)[""'\]]?" +
        @"(?:\s+(?:AS\s+)?(?<alias>(?!WHERE\b|ORDER\b)\w+))?" +
        @"(?:\s+WHERE\s+(?<where>.+?))?" +
        @"(?:\s+ORDER\s+BY\s+(?<order>.+?))?\s*$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex NullConditionRegex = new(
        $@"^(?<prop>{PropertyNamePattern})\s+IS\s+(?<not>NOT\s+)?NULL$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex LikeConditionRegex = new(
        $@"^(?<prop>{PropertyNamePattern})\s+(?<not>NOT\s+)?LIKE\s+(?<value>'(?:[^']|'')*')$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex ComparisonRegex = new(
        $@"^(?<prop>{PropertyNamePattern})\s*(?<op><=|>=|<>|!=|=|<|>)\s*(?<value>'(?:[^']|'')*'|\S+)$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex OrderByRegex = new(
        $@"^(?<prop>{PropertyNamePattern})(?:\s+(?<dir>ASC|DESC))?$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex AndSplitRegex = new(@"\s+AND\s+", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    /// <summary>Analyse la requête. Retourne false et renseigne <paramref name="error"/> si elle n'est pas supportée.</summary>
    public static bool TryParse(string statement, out ParsedQuery query, out string error)
    {
        query = new ParsedQuery();
        error = "";

        if (string.IsNullOrWhiteSpace(statement))
        {
            error = "La requête est vide";
            return false;
        }

        // Normalise les espaces/retours à la ligne et retire le point-virgule final.
        var normalized = Regex.Replace(statement, @"\s+", " ").Trim().TrimEnd(';').Trim();

        var match = StatementRegex.Match(normalized);
        if (!match.Success)
        {
            error = "Requête non supportée. Forme attendue : SELECT * FROM <type> [WHERE <conditions>]";
            return false;
        }

        query.TypeId = match.Groups["type"].Value;

        var select = match.Groups["select"].Value.Trim();
        if (select != "*")
        {
            foreach (var column in select.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                // Retire un éventuel alias de table (d.cmis:name) et un alias de colonne (... AS x).
                var name = Regex.Replace(column, @"\s+AS\s+\w+$", "", RegexOptions.IgnoreCase).Trim();
                name = StripTableAlias(name);

                if (name == "*")
                {
                    query.SelectedColumns.Clear();
                    break;
                }

                if (!Regex.IsMatch(name, $"^{PropertyNamePattern}$"))
                {
                    error = $"Colonne '{column}' non supportée dans le SELECT";
                    return false;
                }

                query.SelectedColumns.Add(name);
            }
        }

        if (match.Groups["where"].Success)
        {
            var whereClause = match.Groups["where"].Value.Trim();

            if (whereClause.Contains('(') || Regex.IsMatch(whereClause, @"\bOR\b", RegexOptions.IgnoreCase))
            {
                error = "Seules les conditions liées par AND sont supportées (ni OR ni parenthèses)";
                return false;
            }

            foreach (var raw in AndSplitRegex.Split(whereClause))
            {
                var condition = raw.Trim();
                if (condition.Length == 0) continue;

                if (!TryParseCondition(condition, out var parsed, out error))
                    return false;

                query.Conditions.Add(parsed);
            }

            if (query.Conditions.Count == 0)
            {
                error = "Clause WHERE vide";
                return false;
            }
        }

        if (match.Groups["order"].Success)
        {
            var orderMatch = OrderByRegex.Match(match.Groups["order"].Value.Trim());
            if (!orderMatch.Success)
            {
                error = "Clause ORDER BY non supportée (une seule propriété, optionnellement ASC ou DESC)";
                return false;
            }

            query.OrderByProperty = StripTableAlias(orderMatch.Groups["prop"].Value);
            query.OrderDescending = orderMatch.Groups["dir"].Value.Equals("DESC", StringComparison.OrdinalIgnoreCase);
        }

        return true;
    }

    private static bool TryParseCondition(string condition, out QueryCondition parsed, out string error)
    {
        parsed = new QueryCondition();
        error = "";

        var nullMatch = NullConditionRegex.Match(condition);
        if (nullMatch.Success)
        {
            parsed.PropertyName = StripTableAlias(nullMatch.Groups["prop"].Value);
            parsed.Operator = nullMatch.Groups["not"].Success ? QueryOperator.IsNotNull : QueryOperator.IsNull;
            return true;
        }

        var likeMatch = LikeConditionRegex.Match(condition);
        if (likeMatch.Success)
        {
            parsed.PropertyName = StripTableAlias(likeMatch.Groups["prop"].Value);
            parsed.Operator = likeMatch.Groups["not"].Success ? QueryOperator.NotLike : QueryOperator.Like;
            parsed.Value = Unquote(likeMatch.Groups["value"].Value);
            return true;
        }

        var comparisonMatch = ComparisonRegex.Match(condition);
        if (comparisonMatch.Success)
        {
            parsed.PropertyName = StripTableAlias(comparisonMatch.Groups["prop"].Value);
            parsed.Operator = comparisonMatch.Groups["op"].Value switch
            {
                "=" => QueryOperator.Equal,
                "<>" or "!=" => QueryOperator.NotEqual,
                ">" => QueryOperator.GreaterThan,
                ">=" => QueryOperator.GreaterOrEqual,
                "<" => QueryOperator.LessThan,
                _ => QueryOperator.LessOrEqual
            };
            parsed.Value = Unquote(comparisonMatch.Groups["value"].Value);
            return true;
        }

        error = $"Condition '{condition}' non supportée";
        return false;
    }

    /// <summary>Retire le préfixe d'alias de table : « d.cmis:name » devient « cmis:name ».</summary>
    private static string StripTableAlias(string name)
    {
        var dot = name.IndexOf('.');
        if (dot <= 0) return name;

        // Un point situé après le « : » fait partie du nom de la propriété (spf:a.b).
        var colon = name.IndexOf(':');
        if (colon >= 0 && colon < dot) return name;

        return name[(dot + 1)..];
    }

    /// <summary>Retire les quotes CMIS et déséchappe les '' internes. Gère aussi TIMESTAMP '...'.</summary>
    private static string Unquote(string value)
    {
        var trimmed = Regex.Replace(value.Trim(), @"^(?:TIMESTAMP|DATE)\s+", "", RegexOptions.IgnoreCase).Trim();

        if (trimmed.Length >= 2 && trimmed[0] == '\'' && trimmed[^1] == '\'')
            return trimmed[1..^1].Replace("''", "'");

        return trimmed;
    }
}
