using System;
using System.Collections.Generic;

namespace QueryCraft.Filtering
{
    /// <summary>
    /// A filter independent of both the input format (JSON, ...) and the execution backend (LINQ, ...).
    /// </summary>
    public abstract class FilterNode
    {
        private protected FilterNode() { }
    }

    /// <summary>All children must match. With no children it matches everything.</summary>
    public sealed class AndNode : FilterNode
    {
        public AndNode(IReadOnlyList<FilterNode> children)
        {
            Children = children ?? throw new ArgumentNullException(nameof(children));
        }

        public IReadOnlyList<FilterNode> Children { get; }
    }

    /// <summary>At least one child must match.</summary>
    public sealed class OrNode : FilterNode
    {
        public OrNode(IReadOnlyList<FilterNode> children)
        {
            Children = children ?? throw new ArgumentNullException(nameof(children));
            if (children.Count == 0)
            {
                throw new ArgumentException("'or' requires at least one condition.", nameof(children));
            }
        }

        public IReadOnlyList<FilterNode> Children { get; }
    }

    public sealed class NotNode : FilterNode
    {
        public NotNode(FilterNode operand)
        {
            Operand = operand ?? throw new ArgumentNullException(nameof(operand));
        }

        public FilterNode Operand { get; }
    }

    /// <summary>A single comparison: field, operator name, value.</summary>
    public sealed class ConditionNode : FilterNode
    {
        public ConditionNode(string field, string @operator, FilterValue value, string path = null)
        {
            Field = field ?? throw new ArgumentNullException(nameof(field));
            Operator = @operator ?? throw new ArgumentNullException(nameof(@operator));
            Value = value ?? throw new ArgumentNullException(nameof(value));
            Path = path;
        }

        public string Field { get; }
        public string Operator { get; }
        public FilterValue Value { get; }

        /// <summary>Position in the source, for error messages. Optional.</summary>
        public string Path { get; }
    }
}
