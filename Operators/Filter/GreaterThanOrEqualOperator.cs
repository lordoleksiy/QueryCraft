using System.Linq.Expressions;
using QueryCraft.Filtering;
using QueryCraft.Interfaces;

namespace QueryCraft.Operators.Filter
{
    public class GreaterThanOrEqualOperator : ComparisonOperator
    {
        public GreaterThanOrEqualOperator(ParameterExpression type, string fieldName, FilterValue value, ITypeConverter converter)
            : base(type, fieldName, value, converter, ExpressionType.GreaterThanOrEqual)
        {
        }
    }
}
