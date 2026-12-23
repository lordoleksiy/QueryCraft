using System;
using System.Text.Json;

namespace QueryCraft.Interfaces
{
    public interface IQuerySchemaProvider
    {
        /// <summary>
        /// JSON Schema of a <see cref="Querying.QueryRequest"/> for the model: its allowed fields, their operators and
        /// value types. Use it as the parameters of an LLM tool or in API documentation.
        /// </summary>
        JsonElement GetSchema(Type type);

        /// <inheritdoc cref="GetSchema(Type)"/>
        JsonElement GetSchema<T>();
    }
}
