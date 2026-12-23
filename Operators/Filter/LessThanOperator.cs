using System.Linq.Expressions;
using QueryCraft.Filtering;
using QueryCraft.Interfaces;

namespace QueryCraft.Operators.Filter
{
    public class LessThanOperator : ComparisonOperator
    {
        public LessThanOperator(ParameterExpression type, string fieldName, FilterValue value, ITypeConverter converter)
            : base(type, fieldName, value, converter, ExpressionType.LessThan)
        {
        }
    }
}
