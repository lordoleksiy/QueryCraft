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

            return Combine(filterBody.Select(entry => ParseEntry(entry.Key, ToJsonElement(entry.Value))).ToList());
        }

        private static FilterNode ParseEntry(string name, JsonElement body)
        {
            switch (name)
            {
                case "and":
                    return new AndNode(ParseGroup(name, body));
                case "or":
                    return new OrNode(ParseGroup(name, body));
                case "not":
                    return new NotNode(ParseObject(name, body));
                default:
                    return ParseField(name, body);
            }
        }

        // [{...}, {...}] - one child per element; {...} - one child per property.
        private static List<FilterNode> ParseGroup(string name, JsonElement body)
        {
            var children = body.ValueKind switch
            {
                JsonValueKind.Array => body.EnumerateArray().Select(item => ParseObject(name, item)).ToList(),
                JsonValueKind.Object => body.EnumerateObject().Select(p => ParseEntry(p.Name, p.Value)).ToList(),
                _ => new List<FilterNode>()
            };

            return children.Count > 0 ? children : throw InvalidOperand(name);
        }

        // Several conditions in one object are always joined with AND.
        private static FilterNode ParseObject(string name, JsonElement body)
        {
            if (body.ValueKind != JsonValueKind.Object)
            {
                throw InvalidOperand(name);
            }

            var children = body.EnumerateObject().Select(p => ParseEntry(p.Name, p.Value)).ToList();
            return children.Count > 0 ? Combine(children) : throw InvalidOperand(name);
        }

        private static FilterNode ParseField(string field, JsonElement body)
        {
            var conditions = body.ValueKind == JsonValueKind.Object
                ? body.EnumerateObject()
                    .Select(p => (FilterNode)new ConditionNode(field, p.Name, ToFilterValue(field, p.Value)))
                    .ToList()
                : new List<FilterNode>();

            return conditions.Count > 0
                ? Combine(conditions)
                : throw new ArgumentException($"Condition for field '{field}' must be an object like {{ \"eq\": value }}.");
        }

        private static FilterValue ToFilterValue(string field, JsonElement value)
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
                    return FilterValue.List(value.EnumerateArray().Select(item => ToFilterValue(field, item)).ToList());
                default:
                    throw new ArgumentException($"Unsupported value for field '{field}': {value.ValueKind}.");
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

        private static ArgumentException InvalidOperand(string name) =>
            new ArgumentException($"Invalid value for operator '{name}'");
    }
}
