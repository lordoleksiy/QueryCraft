using System;
using System.Linq.Expressions;
using QueryCraft.Filtering;

namespace QueryCraft.Interfaces
{
    public interface ITypeConverter
    {
        object GetTypedValue(FilterValue value, Type type);
        Expression GetTypedValueExpression(FilterValue value, Type type);

        /// <summary>Converts a list; a single value becomes a one-element array.</summary>
        Array GetTypedArray(FilterValue value, Type elementType);
    }
}
