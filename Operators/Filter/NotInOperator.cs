using System;
using System.Linq.Expressions;
using QueryCraft.Filtering;
using QueryCraft.Interfaces;

namespace QueryCraft.Operators.Filter
{
    public class NotInOperator : InOperator
    {
        public NotInOperator(ParameterExpression type, string fieldName, FilterValue values, ITypeConverter converter) : base(type, fieldName, values, converter)
        {
        }

        public override Expression<Func<T, bool>> GetPredicate<T>()
        {
            return Expression.Lambda<Func<T, bool>>(Expression.Not(base.GetPredicate<T>().Body), TypeExpression);
        }
    }
}
