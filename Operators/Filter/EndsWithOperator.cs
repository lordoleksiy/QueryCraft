using System.Linq.Expressions;
using QueryCraft.Filtering;
using QueryCraft.Interfaces;

namespace QueryCraft.Operators.Filter
{
    public class EndsWithOperator : StringFilterOperator
    {
        public EndsWithOperator(ParameterExpression type, string fieldName, FilterValue value, ITypeConverter converter)
            : base(type, fieldName, value, converter, nameof(string.EndsWith))
        {
        }
    }
}
