using System;
using System.Collections.Generic;
using System.Linq.Expressions;

namespace QueryCraft.MVC
{
    /// <summary>Allow-list of fields that requests may use for one model type.</summary>
    public class FieldRules<T> : IFieldRules
    {
        private readonly HashSet<string> _filterable = new HashSet<string>();
        private readonly HashSet<string> _sortable = new HashSet<string>();

        public FieldRules<T> Allow<TField>(Expression<Func<T, TField>> field, bool filter = true, bool sort = true)
        {
            if (!(field?.Body is MemberExpression member) || member.Expression != field.Parameters[0])
            {
                throw new ArgumentException("Expected a direct property of the model, like p => p.Name.", nameof(field));
            }

            if (filter) _filterable.Add(member.Member.Name);
            if (sort) _sortable.Add(member.Member.Name);
            return this;
        }

        bool IFieldRules.CanFilter(string field) => _filterable.Contains(field);
        bool IFieldRules.CanSort(string field) => _sortable.Contains(field);
    }

    internal interface IFieldRules
    {
        bool CanFilter(string field);
        bool CanSort(string field);
    }
}
