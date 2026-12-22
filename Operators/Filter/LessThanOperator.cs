using System;
using System.Linq.Expressions;
using QueryCraft.Filtering;
using QueryCraft.Interfaces;

namespace QueryCraft.Operators.Filter
{
    public class LessThanOperator : FilterOperator
    {
        public LessThanOperator(ParameterExpression type, string fieldName, FilterValue value, ITypeConverter converter) : base(type, fieldName, value, converter)
        {
        }

        public override Expression<Func<T, bool>> GetPredicate<T>()
        {
            Expression body = Compare(ExpressionType.LessThan, Property, Value);
            return Expression.Lambda<Func<T, bool>>(body, TypeExpression);
        }
    }
}
