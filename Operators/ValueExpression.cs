using System;
using System.Linq.Expressions;

namespace QueryCraft.Operators
{
    /// <summary>
    /// Wraps a value the way the C# compiler wraps a captured variable, so EF Core sends it as an SQL parameter
    /// and reuses the query plan. A plain Expression.Constant would be inlined into the SQL text.
    /// </summary>
    public static class ValueExpression
    {
        public static Expression Create(object value, Type type)
        {
            var holderType = typeof(Holder<>).MakeGenericType(type);
            var holder = Activator.CreateInstance(holderType);
            var field = holderType.GetField(nameof(Holder<object>.Value));
            field.SetValue(holder, value);
            return Expression.Field(Expression.Constant(holder), field);
        }

        private sealed class Holder<T>
        {
            public T Value = default;
        }
    }
}
