using System.Linq.Expressions;
using QueryCraft.Filtering;
using QueryCraft.Interfaces;

namespace QueryCraft.Operators.Filter
{
    public class StartsWithOperator : StringFilterOperator
    {
        public StartsWithOperator(ParameterExpression type, string fieldName, FilterValue value, ITypeConverter converter)
            : base(type, fieldName, value, converter, nameof(string.StartsWith))
        {
        }
    }
}
