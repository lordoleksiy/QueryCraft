using System.Linq.Expressions;
using QueryCraft.Filtering;
using QueryCraft.Interfaces;

namespace QueryCraft.Operators.Filter
{
    public class EqualOperator : ComparisonOperator
    {
        public EqualOperator(ParameterExpression type, string fieldName, FilterValue value, ITypeConverter converter)
            : base(type, fieldName, value, converter, ExpressionType.Equal)
        {
        }
    }
}
