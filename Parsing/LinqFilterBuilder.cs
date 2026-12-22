using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using QueryCraft.Filtering;
using QueryCraft.Interfaces;
using QueryCraft.MVC;
using QueryCraft.Operators;
using QueryCraft.Operators.Logical;

namespace QueryCraft.Parsing
{
    /// <summary>LINQ backend: turns a <see cref="FilterNode"/> tree into operators that build expressions.</summary>
    public class LinqFilterBuilder
    {
        private readonly IOperatorConverter _operatorConverter;
        private readonly QueryCraftOptions _options;

        public LinqFilterBuilder(IOperatorConverter operatorConverter, QueryCraftOptions options = null)
        {
            _operatorConverter = operatorConverter ?? throw new ArgumentNullException(nameof(operatorConverter));
            _options = options ?? new QueryCraftOptions();
        }

        public IOperator Build(FilterNode filter, Type type) =>
            Build(filter, Expression.Parameter(type, type.Name));

        private IOperator Build(FilterNode node, ParameterExpression parameter)
        {
            switch (node)
            {
                case AndNode empty when empty.Children.Count == 0:
                    return new TrueOperator(parameter);
                case AndNode andNode:
                    return new AndOperator(BuildAll(andNode.Children, parameter), parameter);
                case OrNode orNode:
                    return new OrOperator(BuildAll(orNode.Children, parameter), parameter);
                case NotNode notNode:
                    return new NotOperator(Build(notNode.Operand, parameter), parameter);
                case ConditionNode condition:
                    _options.GetFilterProperty(parameter.Type, condition.Field); // throws if missing or not allowed
                    return _operatorConverter.ConvertToFilterOperator(parameter, condition.Operator, condition.Field, condition.Value);
                default:
                    throw new ArgumentException($"Unsupported filter node: {node?.GetType().Name ?? "null"}", nameof(node));
            }
        }

        private List<IOperator> BuildAll(IReadOnlyList<FilterNode> nodes, ParameterExpression parameter) =>
            nodes.Select(node => Build(node, parameter)).ToList();
    }
}
