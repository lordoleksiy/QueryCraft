using System.Linq.Expressions;
using QueryCraft.Filtering;
using QueryCraft.Interfaces;

namespace QueryCraft.Operators.Filter
{
    public class LessThanOrEqualOperator : ComparisonOperator
    {
        public LessThanOrEqualOperator(ParameterExpression type, string fieldName, FilterValue value, ITypeConverter converter)
            : base(type, fieldName, value, converter, ExpressionType.LessThanOrEqual)
        {
        }
    }
}
