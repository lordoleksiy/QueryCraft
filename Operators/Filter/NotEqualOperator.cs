using System;
using System.Linq.Expressions;
using QueryCraft.Filtering;
using QueryCraft.Interfaces;
using QueryCraft.Operators;

namespace QueryCraft.Operators.Filter
{
    public class NotEqualOperator : FilterOperator
    {
        public NotEqualOperator(ParameterExpression type, string fieldName, FilterValue value, ITypeConverter converter) : base(type, fieldName, value, converter)
        {
        }

        public override Expression<Func<T, bool>> GetPredicate<T>()
        {
            Expression body = Compare(ExpressionType.NotEqual, Property, Value);
            return Expression.Lambda<Func<T, bool>>(body, TypeExpression);
        }
    }
}
