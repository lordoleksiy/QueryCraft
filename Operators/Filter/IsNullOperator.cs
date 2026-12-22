using System;
using System.Linq.Expressions;
using QueryCraft.Filtering;
using QueryCraft.Interfaces;

namespace QueryCraft.Operators.Filter
{
    public class IsNullOperator : FilterOperator
    {
        private readonly bool _isNull;

        public IsNullOperator(ParameterExpression type, string fieldName, FilterValue isNull, ITypeConverter converter) : base(type, fieldName)
        {
            if (!bool.TryParse(isNull.Text, out _isNull))
            {
                throw new ArgumentException($"'is null' expects true or false (field '{fieldName}').");
            }
        }

        public override Expression<Func<T, bool>> GetPredicate<T>()
        {
            Expression body;
            if (Property.Type.IsValueType && Nullable.GetUnderlyingType(Property.Type) == null)
            {
                body = Expression.Constant(!_isNull); // the field can never be null
            }
            else
            {
                var nullValue = Expression.Constant(null, Property.Type);
                body = _isNull ? Expression.Equal(Property, nullValue) : Expression.NotEqual(Property, nullValue);
            }

            return Expression.Lambda<Func<T, bool>>(body, TypeExpression);
        }
    }
}
