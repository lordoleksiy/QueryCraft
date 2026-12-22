using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using QueryCraft.Filtering;

namespace QueryCraft.Parsing
{
    /// <summary>Turns a JSON filter body into a <see cref="FilterNode"/> tree.</summary>
    public class JsonFilterParser
    {
        public FilterNode Parse(IReadOnlyDictionary<string, object> filterBody)
        {
            if (filterBody == null || filterBody.Count == 0)
            {
                return new AndNode(Array.Empty<FilterNode>());
            }

            return Combine(filterBody.Select(entry => ParseEntry(entry.Key, ToJsonElement(entry.Value), "")).ToList());
        }

        // parentPath and path locate the node in the JSON body, for error messages.
        private static FilterNode ParseEntry(string name, JsonElement body, string parentPath)
        {
            var path = parentPath.Length == 0 ? name : $"{parentPath}.{name}";
            switch (name)
            {
                case "and":
                    return new AndNode(ParseGroup(name, body, path));
                case "or":
                    return new OrNode(ParseGroup(name, body, path));
                case "not":
                    return new NotNode(ParseObject(name, body, path));
                default:
                    return ParseField(name, body, path);
            }
        }

        // [{...}, {...}] - one child per element; {...} - one child per property.
        private static List<FilterNode> ParseGroup(string name, JsonElement body, string path)
        {
            var children = body.ValueKind switch
            {
                JsonValueKind.Array => body.EnumerateArray().Select((item, i) => ParseObject(name, item, $"{path}[{i}]")).ToList(),
                JsonValueKind.Object => body.EnumerateObject().Select(p => ParseEntry(p.Name, p.Value, path)).ToList(),
                _ => new List<FilterNode>()
            };

            return children.Count > 0
                ? children
                : throw InvalidFormat($"'{name}' expects a non-empty array of conditions.", path);
        }

        // Several conditions in one object are always joined with AND.
        private static FilterNode ParseObject(string name, JsonElement body, string path)
        {
            var children = body.ValueKind == JsonValueKind.Object
                ? body.EnumerateObject().Select(p => ParseEntry(p.Name, p.Value, path)).ToList()
                : new List<FilterNode>();

            return children.Count > 0
                ? Combine(children)
                : throw InvalidFormat($"A condition inside '{name}' must be an object like {{ \"field\": {{ \"eq\": value }} }}.", path);
        }

        private static FilterNode ParseField(string field, JsonElement body, string path)
        {
            var conditions = body.ValueKind == JsonValueKind.Object
                ? body.EnumerateObject().Select(p => ParseCondition(field, p, $"{path}.{p.Name}")).ToList()
                : new List<FilterNode>();

            return conditions.Count > 0
                ? Combine(conditions)
                : throw InvalidFormat("A field condition must be an object like { \"eq\": value }.", path);
        }

        private static FilterNode ParseCondition(string field, JsonProperty condition, string path) =>
            new ConditionNode(field, condition.Name, ToFilterValue(condition.Value, path), path);

        private static FilterValue ToFilterValue(JsonElement value, string path)
        {
            switch (value.ValueKind)
            {
                case JsonValueKind.Null:
                    return FilterValue.Null;
                case JsonValueKind.String:
                    return FilterValue.Scalar(value.GetString());
                case JsonValueKind.Number:
                case JsonValueKind.True:
                case JsonValueKind.False:
                    return FilterValue.Scalar(value.GetRawText());
                case JsonValueKind.Array:
                    return FilterValue.List(value.EnumerateArray().Select(item => ToFilterValue(item, path)).ToList());
                default:
                    throw InvalidFormat("Unsupported value. Expected a string, number, boolean, null or array.", path);
            }
        }

        private static FilterNode Combine(List<FilterNode> nodes) => nodes.Count == 1 ? nodes[0] : new AndNode(nodes);

        private static JsonElement ToJsonElement(object value)
        {
            if (value is JsonElement element)
            {
                return element;
            }

            // Apps using AddNewtonsoftJson() bind nested values to JObject/JArray, whose ToString() is JSON.
            if (value?.GetType().Namespace == "Newtonsoft.Json.Linq")
            {
                return JsonSerializer.Deserialize<JsonElement>(value.ToString());
            }

            return JsonSerializer.SerializeToElement(value);
        }

        private static QueryCraftException InvalidFormat(string reason, string path) =>
            new QueryCraftException(QueryErrorCode.InvalidFormat, reason, path);
    }
}
