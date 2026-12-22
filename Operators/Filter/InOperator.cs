using System;
using System.Linq;
using System.Linq.Expressions;
using QueryCraft.Filtering;
using QueryCraft.Interfaces;

namespace QueryCraft.Operators.Filter
{
    public class InOperator : FilterOperator
    {
        public InOperator(ParameterExpression type, string fieldName, FilterValue values, ITypeConverter converter) : base(type, fieldName)
        {
            Value = ValueExpression.Create(converter.GetTypedArray(values, Property.Type), Property.Type.MakeArrayType());
        }

        public override Expression<Func<T, bool>> GetPredicate<T>()
        {
            Expression body = Expression.Call(typeof(Enumerable), nameof(Enumerable.Contains), new[] { Property.Type }, Value, Property);
            return Expression.Lambda<Func<T, bool>>(body, TypeExpression);
        }
    }
}
