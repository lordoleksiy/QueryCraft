using System;
using System.Linq.Expressions;
using QueryCraft.Filtering;
using QueryCraft.Interfaces;

namespace QueryCraft.Operators
{
    /// <summary>Base for operators that compare the field with one value.</summary>
    public abstract class ComparisonOperator : FilterOperator
    {
        private readonly ExpressionType _comparison;

        protected ComparisonOperator(ParameterExpression type, string fieldName, FilterValue value, ITypeConverter converter, ExpressionType comparison)
            : base(type, fieldName, value, converter)
        {
            _comparison = comparison;
            Compare(comparison, Property, Value); // reports unsupported types while the filter is being parsed
        }

        public override Expression<Func<T, bool>> GetPredicate<T>() =>
            Expression.Lambda<Func<T, bool>>(Compare(_comparison, Property, Value), TypeExpression);
    }
}
