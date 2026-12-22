using System;
using System.Collections.Generic;

namespace QueryCraft.Filtering
{
    /// <summary>
    /// An operand before conversion to the property type: null, a scalar as culture-invariant text, or a list.
    /// </summary>
    public sealed class FilterValue
    {
        public static readonly FilterValue Null = new FilterValue(null, null);

        private FilterValue(string text, IReadOnlyList<FilterValue> items)
        {
            Text = text;
            Items = items;
        }

        /// <summary>Scalar text; null for <see cref="Null"/> and for lists.</summary>
        public string Text { get; }

        /// <summary>List items; null unless <see cref="IsList"/>.</summary>
        public IReadOnlyList<FilterValue> Items { get; }

        public bool IsList => Items != null;
        public bool IsNull => Text == null && Items == null;

        public static FilterValue Scalar(string text) =>
            new FilterValue(text ?? throw new ArgumentNullException(nameof(text)), null);

        public static FilterValue List(IReadOnlyList<FilterValue> items) =>
            new FilterValue(null, items ?? throw new ArgumentNullException(nameof(items)));

        public override string ToString() =>
            IsList ? "[" + string.Join(",", Items) + "]" : Text ?? "null";
    }
}
