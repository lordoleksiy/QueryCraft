using System;
using System.Linq.Expressions;
using QueryCraft.Filtering;
using QueryCraft.Interfaces;

namespace QueryCraft.Operators
{
    /// <summary>Base for operators that call a string method taking one string argument.</summary>
    public abstract class StringFilterOperator : FilterOperator
    {
        private readonly string _methodName;

        protected StringFilterOperator(ParameterExpression type, string fieldName, FilterValue value, ITypeConverter converter, string methodName)
            : base(type, fieldName, value, converter)
        {
            if (Property.Type != typeof(string))
            {
                throw new ArgumentException($"Text operators can only be used on string fields; '{fieldName}' is {Property.Type.Name}.");
            }

            if (value.IsNull)
            {
                throw new ArgumentException($"Text operators require a value (field '{fieldName}').");
            }

            _methodName = methodName;
        }

        public override Expression<Func<T, bool>> GetPredicate<T>()
        {
            Expression body = Expression.Call(Property, typeof(string).GetMethod(_methodName, new[] { typeof(string) }), Value);
            return Expression.Lambda<Func<T, bool>>(body, TypeExpression);
        }
    }
}
