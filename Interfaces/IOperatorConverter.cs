using QueryCraft.Operators;
using System.Linq.Expressions;
using QueryCraft.Filtering;

namespace QueryCraft.Interfaces
{
    public interface IOperatorConverter
    {
        FilterOperator ConvertToFilterOperator(ParameterExpression type, string operat, string fieldName, FilterValue value);
    }
}
