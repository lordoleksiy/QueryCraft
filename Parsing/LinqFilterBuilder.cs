using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using QueryCraft.Convertors;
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

        public LinqFilterBuilder(IOperatorConverter operatorConverter, QueryCraftOptions options)
        {
            _operatorConverter = operatorConverter ?? throw new ArgumentNullException(nameof(operatorConverter));
            _options = options ?? throw new ArgumentNullException(nameof(options));
        }

        public IOperator Build(FilterNode filter, Type type)
        {
            if (CountConditions(filter) > _options.MaxConditions)
            {
                throw new QueryCraftException(QueryErrorCode.LimitExceeded, $"The filter cannot have more than {_options.MaxConditions} conditions.");
            }

            return Build(filter, Expression.Parameter(type, type.Name));
        }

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
                    return BuildCondition(condition, parameter);
                default:
                    throw new ArgumentException($"Unsupported filter node: {node?.GetType().Name ?? "null"}", nameof(node));
            }
        }

        private IOperator BuildCondition(ConditionNode condition, ParameterExpression parameter)
        {
            var path = condition.Path ?? $"{condition.Field}.{condition.Operator}";
            try
            {
                var field = _options.GetFilterField(parameter.Type, condition.Field); // throws if missing or not allowed
                if (field.Operators != null && !field.Operators.Contains(OperatorConverter.NormalizeName(condition.Operator)))
                {
                    throw new QueryCraftException(QueryErrorCode.UnknownOperator,
                        $"Operator '{condition.Operator}' is not allowed for this field. Available: {string.Join(", ", field.Operators)}.");
                }

                if (condition.Value.IsList && condition.Value.Items.Count > _options.MaxListItems)
                {
                    throw new QueryCraftException(QueryErrorCode.LimitExceeded, $"A list cannot have more than {_options.MaxListItems} items.");
                }

                return _operatorConverter.ConvertToFilterOperator(parameter, condition.Operator, field.Path, condition.Value);
            }
            catch (QueryCraftException ex)
            {
                throw ex.At(path);
            }
            catch (ArgumentException ex)
            {
                throw new QueryCraftException(QueryErrorCode.InvalidValue, ex.Message, path, ex);
            }
        }

        private List<IOperator> BuildAll(IReadOnlyList<FilterNode> nodes, ParameterExpression parameter) =>
            nodes.Select(node => Build(node, parameter)).ToList();

        private static int CountConditions(FilterNode node) => node switch
        {
            AndNode andNode => andNode.Children.Sum(CountConditions),
            OrNode orNode => orNode.Children.Sum(CountConditions),
            NotNode notNode => CountConditions(notNode.Operand),
            _ => 1
        };
    }
}
