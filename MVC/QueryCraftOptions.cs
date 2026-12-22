using System;
using System.Collections.Generic;
using System.Reflection;

namespace QueryCraft.MVC
{
    public class QueryCraftOptions
    {
        private readonly Dictionary<Type, IFieldRules> _fieldRules = new Dictionary<Type, IFieldRules>();

        public Dictionary<Type, Func<string, object>> ConverterTypes { get; } = new Dictionary<Type, Func<string, object>>();
        public Dictionary<string, Type> ConverterOperators { get; } = new Dictionary<string, Type>();

        /// <summary>
        /// Largest allowed <c>take</c>, also used when a request has none. Null means no limit.
        /// </summary>
        public int? MaxTake { get; set; }

        /// <summary>
        /// When false, types without <see cref="For{T}"/> rules expose no fields. Default is true: they expose all.
        /// </summary>
        public bool AllowUnconfiguredTypes { get; set; } = true;

        /// <summary>
        /// Restricts requests for <typeparamref name="T"/> and types derived from it to the listed fields.
        /// </summary>
        public QueryCraftOptions For<T>(Action<FieldRules<T>> configure)
        {
            if (configure == null)
            {
                throw new ArgumentNullException(nameof(configure));
            }

            if (!_fieldRules.TryGetValue(typeof(T), out var rules))
            {
                _fieldRules[typeof(T)] = rules = new FieldRules<T>();
            }
            configure((FieldRules<T>)rules);
            return this;
        }

        internal PropertyInfo GetFilterProperty(Type type, string field) => GetProperty(type, field, (rules, name) => rules.CanFilter(name));

        internal PropertyInfo GetSortProperty(Type type, string field) => GetProperty(type, field, (rules, name) => rules.CanSort(name));

        // Forbidden and missing fields give the same error, so clients cannot probe for hidden ones.
        private PropertyInfo GetProperty(Type type, string field, Func<IFieldRules, string, bool> isAllowed)
        {
            var rules = FindRules(type);
            var allowed = field != null && (rules == null ? AllowUnconfiguredTypes : isAllowed(rules, field));
            return (allowed ? type.GetProperty(field) : null)
                ?? throw new ArgumentException($"Field with name {field} doesn't exist in specified model.");
        }

        private IFieldRules FindRules(Type type)
        {
            for (var current = type; current != null; current = current.BaseType)
            {
                if (_fieldRules.TryGetValue(current, out var rules))
                {
                    return rules;
                }
            }
            return null;
        }
    }
}
