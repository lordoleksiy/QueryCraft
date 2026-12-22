using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace QueryCraft.MVC
{
    public class QueryCraftOptions
    {
        private readonly Dictionary<Type, IFieldRules> _fieldRules = new Dictionary<Type, IFieldRules>();
        private readonly ConcurrentDictionary<Type, IReadOnlyList<FieldRule>> _unconfiguredFields = new ConcurrentDictionary<Type, IReadOnlyList<FieldRule>>();

        public Dictionary<Type, Func<string, object>> ConverterTypes { get; } = new Dictionary<Type, Func<string, object>>();
        public Dictionary<string, Type> ConverterOperators { get; } = new Dictionary<string, Type>();

        /// <summary>
        /// Largest allowed <c>take</c>, also used when a request has none. Null means no limit.
        /// </summary>
        public int? MaxTake { get; set; }

        /// <summary>Largest number of conditions in one filter. Null means no limit.</summary>
        public int? MaxConditions { get; set; } = 100;

        /// <summary>Largest number of items in a list value, such as for <c>in</c>. Null means no limit.</summary>
        public int? MaxListItems { get; set; } = 1000;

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

        internal FieldRule GetFilterField(Type type, string name) => GetField(GetFields(type).Where(f => f.CanFilter), name);

        internal FieldRule GetSortField(Type type, string name) => GetField(GetFields(type).Where(f => f.CanSort), name);

        /// <summary>Without rules: every top-level property, or none if <see cref="AllowUnconfiguredTypes"/> is off.</summary>
        internal IReadOnlyList<FieldRule> GetFields(Type type)
        {
            var rules = FindRules(type);
            if (rules != null)
            {
                return rules.Fields;
            }

            return AllowUnconfiguredTypes
                ? _unconfiguredFields.GetOrAdd(type, GetAllProperties)
                : Array.Empty<FieldRule>();
        }

        private static IReadOnlyList<FieldRule> GetAllProperties(Type type) =>
            type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.CanRead && p.GetIndexParameters().Length == 0)
                .GroupBy(p => p.Name).Select(g => g.First()) // hidden by "new"; the derived one comes first
                .Select(p => new FieldRule(p.Name, p.Name, p, true, true))
                .ToList();

        // Forbidden and missing fields give the same error, so clients cannot probe for hidden ones.
        private static FieldRule GetField(IEnumerable<FieldRule> allowed, string name)
        {
            var fields = allowed.ToList();
            var available = fields.Count > 0 ? string.Join(", ", fields.Select(f => f.Name)) : "none";
            return fields.Find(f => f.Name == name)
                ?? fields.Find(f => string.Equals(f.Name, name, StringComparison.OrdinalIgnoreCase))
                ?? throw new QueryCraftException(QueryErrorCode.UnknownField,
                    $"Field '{name}' doesn't exist. Available: {available}.");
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
