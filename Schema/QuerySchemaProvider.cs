using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Text.Json;
using System.Text.Json.Nodes;
using QueryCraft.Extensions;
using QueryCraft.Interfaces;
using QueryCraft.MVC;

namespace QueryCraft.Schema
{
    public class QuerySchemaProvider : IQuerySchemaProvider
    {
        private const string FilterDefinition = "filter";
        private readonly QueryCraftOptions _options;

        public QuerySchemaProvider(QueryCraftOptions options)
        {
            _options = options ?? throw new ArgumentNullException(nameof(options));
        }

        public JsonElement GetSchema<T>() => GetSchema(typeof(T));

        public JsonElement GetSchema(Type type)
        {
            var fields = _options.GetFields(type).Where(f => GetValueSchema(f.Type) != null).ToList();
            var filterable = fields.Where(f => f.CanFilter).ToList();
            var sortable = fields.Where(f => f.CanSort && TypeExtensions.IsComparable(f.Type)).ToList();

            var definitions = new JsonObject();
            var properties = new JsonObject();

            if (filterable.Count > 0)
            {
                definitions[FilterDefinition] = CreateFilter(filterable, definitions);
                properties["filter"] = Reference(FilterDefinition);
            }

            if (sortable.Count > 0)
            {
                properties["sort"] = CreateSort(sortable);
            }

            properties["skip"] = new JsonObject { ["type"] = "integer", ["minimum"] = 0 };
            properties["take"] = new JsonObject { ["type"] = "integer", ["minimum"] = 0, ["description"] = "Maximum number of results." };
            if (_options.MaxTake != null)
            {
                properties["take"]["maximum"] = _options.MaxTake;
                properties["take"]["description"] = $"Maximum number of results. Default: {_options.MaxTake}.";
            }

            var schema = Object(properties);
            if (definitions.Count > 0)
            {
                schema["$defs"] = definitions;
            }
            return JsonSerializer.SerializeToElement(schema);
        }

        private static JsonObject CreateSort(List<FieldRule> fields)
        {
            var item = Object(new JsonObject
            {
                ["field"] = new JsonObject { ["type"] = "string", ["enum"] = ToArray(fields.Select(f => f.Name)) },
                ["desc"] = new JsonObject { ["type"] = "boolean", ["description"] = "true for descending order" }
            });
            item["required"] = ToArray(new[] { "field" });

            return new JsonObject
            {
                ["type"] = "array",
                ["items"] = item,
                ["description"] = "The first item is the most significant."
            };
        }

        private JsonObject CreateFilter(List<FieldRule> fields, JsonObject definitions)
        {
            // Fields with the same operators share one definition: the schema is part of every LLM prompt.
            var names = new Dictionary<string, string>();
            var properties = new JsonObject();
            foreach (var field in fields)
            {
                var conditions = CreateConditions(field);
                var key = conditions.ToJsonString();
                if (!names.TryGetValue(key, out var name))
                {
                    names[key] = name = "conditions" + (names.Count + 1);
                    definitions[name] = conditions;
                }

                var property = Reference(name);
                if (!string.IsNullOrEmpty(field.Description))
                {
                    property["description"] = field.Description;
                }
                properties[field.Name] = property;
            }

            properties["and"] = CreateGroup("All of the filters match.");
            properties["or"] = CreateGroup("At least one of the filters matches.");
            properties["not"] = Reference(FilterDefinition);

            var filter = Object(properties);
            filter["description"] = "Conditions on several fields, and several conditions on one field, are joined with AND.";
            return filter;
        }

        private static JsonObject CreateGroup(string description) => new JsonObject
        {
            ["type"] = "array",
            ["items"] = Reference(FilterDefinition),
            ["minItems"] = 1,
            ["description"] = description
        };

        private JsonObject CreateConditions(FieldRule field)
        {
            var properties = new JsonObject();
            foreach (var name in field.Operators ?? GetDefaultOperators(field.Type))
            {
                properties[name] = GetOperandSchema(name, field.Type);
            }
            return Object(properties);
        }

        private static IReadOnlyList<string> GetDefaultOperators(Type type)
        {
            var operators = new List<string>();
            if (Supports(ExpressionType.Equal, type)) operators.AddRange(new[] { "eq", "ne" });
            operators.AddRange(new[] { "in", "nin" });

            // Newer runtimes define an order for Guid, but it has no meaning to a client.
            if ((Nullable.GetUnderlyingType(type) ?? type) != typeof(Guid) && Supports(ExpressionType.GreaterThan, type))
            {
                operators.AddRange(new[] { "gt", "gte", "lt", "lte", "between" });
            }

            if (type == typeof(string)) operators.AddRange(new[] { "contains", "startswith", "endswith" });
            if (IsNullable(type)) operators.Add("isnull");
            return operators;
        }

        private static bool Supports(ExpressionType comparison, Type type)
        {
            try
            {
                Expression.MakeBinary(comparison, Expression.Default(type), Expression.Default(type));
                return true;
            }
            catch (InvalidOperationException)
            {
                return false;
            }
        }

        private JsonObject GetOperandSchema(string name, Type type)
        {
            switch (name)
            {
                case "eq":
                case "ne":
                    return GetNullableValueSchema(type);
                case "gt":
                case "gte":
                case "lt":
                case "lte":
                case "contains":
                case "startswith":
                case "endswith":
                    return GetValueSchema(type);
                case "in":
                    return new JsonObject { ["type"] = "array", ["items"] = GetNullableValueSchema(type) };
                case "nin":
                    return new JsonObject { ["type"] = "array", ["items"] = GetNullableValueSchema(type), ["description"] = "not in" };
                case "between":
                    return new JsonObject
                    {
                        ["type"] = "array",
                        ["items"] = GetValueSchema(type),
                        ["minItems"] = 2,
                        ["maxItems"] = 2,
                        ["description"] = "[from, to], both inclusive"
                    };
                case "isnull":
                    return new JsonObject { ["type"] = "boolean" };
                default:
                    return new JsonObject(); // custom operator: any value
            }
        }

        private JsonObject GetNullableValueSchema(Type type)
        {
            var schema = GetValueSchema(type);
            if (IsNullable(type))
            {
                schema["type"] = ToArray(new[] { schema["type"].GetValue<string>(), "null" });
                (schema["enum"] as JsonArray)?.Add(null);
            }
            return schema;
        }

        /// <summary>Null if the type cannot be used in requests, for example a related object.</summary>
        private JsonObject GetValueSchema(Type type)
        {
            var valueType = Nullable.GetUnderlyingType(type) ?? type;
            if (valueType.IsEnum)
            {
                return new JsonObject { ["type"] = "string", ["enum"] = ToArray(Enum.GetNames(valueType)) };
            }

            switch (Type.GetTypeCode(valueType))
            {
                case TypeCode.Boolean:
                    return Value("boolean");
                case TypeCode.SByte:
                case TypeCode.Byte:
                case TypeCode.Int16:
                case TypeCode.UInt16:
                case TypeCode.Int32:
                case TypeCode.UInt32:
                case TypeCode.Int64:
                case TypeCode.UInt64:
                    return Value("integer");
                case TypeCode.Single:
                case TypeCode.Double:
                case TypeCode.Decimal:
                    return Value("number");
                case TypeCode.Char:
                case TypeCode.String:
                    return Value("string");
                case TypeCode.DateTime:
                    return Value("string", "date-time");
            }

            switch (valueType.FullName) // netstandard2.1 has no DateOnly and TimeOnly
            {
                case "System.DateTimeOffset":
                    return Value("string", "date-time");
                case "System.DateOnly":
                    return Value("string", "date");
                case "System.TimeOnly":
                    return new JsonObject { ["type"] = "string", ["description"] = "hh:mm:ss" };
                case "System.TimeSpan":
                    return new JsonObject { ["type"] = "string", ["description"] = "[days.]hh:mm:ss" };
                case "System.Guid":
                    return Value("string", "uuid");
                default:
                    return _options.ConverterTypes.ContainsKey(type) || _options.ConverterTypes.ContainsKey(valueType)
                        ? Value("string")
                        : null;
            }
        }

        private static bool IsNullable(Type type) => !type.IsValueType || Nullable.GetUnderlyingType(type) != null;

        private static JsonObject Value(string type, string format = null)
        {
            var schema = new JsonObject { ["type"] = type };
            if (format != null)
            {
                schema["format"] = format;
            }
            return schema;
        }

        private static JsonObject Object(JsonObject properties) =>
            new JsonObject { ["type"] = "object", ["properties"] = properties, ["additionalProperties"] = false };

        private static JsonObject Reference(string definition) => new JsonObject { ["$ref"] = "#/$defs/" + definition };

        private static JsonArray ToArray(IEnumerable<string> values) =>
            new JsonArray(values.Select(v => (JsonNode)JsonValue.Create(v)).ToArray());
    }
}
