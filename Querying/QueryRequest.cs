using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace QueryCraft.Querying
{
    /// <summary>Request body with a filter, sorting and paging. Every part is optional.</summary>
    public class QueryRequest
    {
        private static readonly JsonSerializerOptions Strict = new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
        };

        public Dictionary<string, object> Filter { get; set; }
        public List<SortField> Sort { get; set; }
        public int? Skip { get; set; }
        public int? Take { get; set; }

        /// <summary>
        /// Reads a request strictly, for example from LLM tool arguments: unknown and repeated properties are errors.
        /// Ignoring them would silently return more data than was asked for.
        /// </summary>
        /// <exception cref="QueryCraftException">The JSON is not a valid request.</exception>
        public static QueryRequest FromJson(string json)
        {
            JsonElement root;
            try
            {
                using var document = JsonDocument.Parse(json ?? "");
                root = document.RootElement.Clone();
            }
            catch (JsonException ex)
            {
                throw new QueryCraftException(QueryErrorCode.InvalidFormat, "The request is not valid JSON.", null, ex);
            }

            return FromJson(root);
        }

        /// <inheritdoc cref="FromJson(string)"/>
        public static QueryRequest FromJson(JsonElement json)
        {
            if (json.ValueKind != JsonValueKind.Object)
            {
                throw InvalidFormat(null, null);
            }

            RejectRepeatedProperties(json, "", StringComparer.OrdinalIgnoreCase);
            foreach (var property in json.EnumerateObject())
            {
                if (property.Value.ValueKind == JsonValueKind.Object)
                {
                    RejectRepeatedProperties(property.Value, property.Name + ".", StringComparer.Ordinal);
                }
            }

            try
            {
                return json.Deserialize<QueryRequest>(Strict);
            }
            catch (JsonException ex)
            {
                throw InvalidFormat(ex.Path?.TrimStart('$', '.'), ex);
            }
        }

        // Deserialization would keep only the last one. Deeper in the filter all are kept and joined with AND.
        private static void RejectRepeatedProperties(JsonElement json, string prefix, StringComparer comparer)
        {
            var repeated = json.EnumerateObject().GroupBy(p => p.Name, comparer).FirstOrDefault(g => g.Count() > 1);
            if (repeated != null)
            {
                throw new QueryCraftException(QueryErrorCode.InvalidFormat,
                    "The property is repeated. Put all its conditions into one object.", prefix + repeated.Key);
            }
        }

        private static QueryCraftException InvalidFormat(string path, JsonException ex) => new QueryCraftException(
            QueryErrorCode.InvalidFormat,
            "Expected a request like { \"filter\": { \"Name\": { \"eq\": \"value\" } }, \"sort\": [{ \"field\": \"Name\", \"desc\": true }], \"skip\": 0, \"take\": 10 }.",
            path, ex);
    }

    public class SortField
    {
        public string Field { get; set; }
        public bool Desc { get; set; }
    }
}
