using QueryCraft.Filtering;
using QueryCraft.Interfaces;
using QueryCraft.Operators;
using System;
using System.Linq.Expressions;

namespace QueryCraft.Operators.Filter
{
    public class BetweenOperator : FilterOperator
    {
        private readonly object from;
        private readonly object to;
        public BetweenOperator(ParameterExpression type, string fieldName, FilterValue value, ITypeConverter converter) : base(type, fieldName)
        {
            var array = converter.GetTypedArray(value, Property.Type);
            if (array.Length != 2)
            {
                throw new ArgumentException("'between' expects an array with exactly two elements.", nameof(value));
            }

            from = array.GetValue(0);
            to = array.GetValue(1);
        }

        public override Expression<Func<TEntity, bool>> GetPredicate<TEntity>()
        {
            Expression body = Expression.AndAlso(
                Compare(ExpressionType.GreaterThanOrEqual, Property, ValueExpression.Create(from, Property.Type)),
                Compare(ExpressionType.LessThanOrEqual, Property, ValueExpression.Create(to, Property.Type))
            );

            return Expression.Lambda<Func<TEntity, bool>>(body, TypeExpression);
        }
    }
}
