using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using QueryCraft.Convertors;

namespace QueryCraft.MVC
{
    /// <summary>Allow-list of fields that requests may use for one model type.</summary>
    public class FieldRules<T> : IFieldRules
    {
        private static readonly string[] ReservedNames = { "and", "or", "not" };
        private readonly List<FieldRule> _fields = new List<FieldRule>();

        IReadOnlyList<FieldRule> IFieldRules.Fields => _fields;

        /// <summary>Allows a field. Allowing the same field and name again replaces the previous rule.</summary>
        /// <param name="field">A property, possibly of a related object: <c>p => p.Category.Name</c>.</param>
        /// <param name="filter">Whether requests may filter by it.</param>
        /// <param name="sort">Whether requests may sort by it.</param>
        /// <param name="name">Name used in requests. Default is the property path, such as "Category.Name".</param>
        /// <param name="description">Text for the JSON Schema. Default comes from <see cref="DescriptionAttribute"/>.</param>
        /// <param name="operators">Allowed operators. Default is all of them.</param>
        public FieldRules<T> Allow<TField>(Expression<Func<T, TField>> field, bool filter = true, bool sort = true,
            string name = null, string description = null, IEnumerable<string> operators = null)
        {
            var properties = GetProperties(field);
            var path = string.Join(".", properties.Select(p => p.Name));
            name ??= path;

            if (name.Length == 0 || ReservedNames.Contains(name))
            {
                throw new ArgumentException($"'{name}' cannot be used as a field name.", nameof(name));
            }

            var existing = _fields.FindIndex(f => f.Name == name);
            if (existing >= 0 && _fields[existing].Path != path)
            {
                throw new ArgumentException($"Name '{name}' is already used for {_fields[existing].Path}.", nameof(name));
            }

            var rule = new FieldRule(name, path, properties.Last(), filter, sort, description,
                operators?.Select(OperatorConverter.NormalizeName).Distinct().ToList());
            if (existing >= 0) _fields[existing] = rule;
            else _fields.Add(rule);
            return this;
        }

        /// <summary>
        /// Allows every public top-level property that has no rule yet, including ones added to the model later.
        /// Meant for types made for the client, such as a projection. Do not use it on entities with private data.
        /// </summary>
        public FieldRules<T> AllowAll()
        {
            _fields.AddRange(FieldRule.CreateAll(typeof(T))
                .Where(rule => !ReservedNames.Contains(rule.Name) && !_fields.Any(f => f.Path == rule.Path || f.Name == rule.Name))
                .ToList());
            return this;
        }

        private static List<PropertyInfo> GetProperties(LambdaExpression field)
        {
            var properties = new List<PropertyInfo>();
            var current = field?.Body;
            while (current is MemberExpression member && member.Member is PropertyInfo property)
            {
                properties.Insert(0, property);
                current = member.Expression;
            }

            return properties.Count > 0 && current == field.Parameters[0]
                ? properties
                : throw new ArgumentException("Expected a property of the model, like p => p.Name or p => p.Category.Name.", nameof(field));
        }
    }

    internal interface IFieldRules
    {
        IReadOnlyList<FieldRule> Fields { get; }
    }

    internal sealed class FieldRule
    {
        public FieldRule(string name, string path, PropertyInfo property, bool canFilter, bool canSort,
            string description = null, IReadOnlyList<string> operators = null)
        {
            Name = name;
            Path = path;
            Type = property.PropertyType;
            CanFilter = canFilter;
            CanSort = canSort;
            Description = description ?? property.GetCustomAttribute<DescriptionAttribute>()?.Description;
            Operators = operators;
        }

        /// <summary>One rule for every public top-level property.</summary>
        public static IReadOnlyList<FieldRule> CreateAll(Type type) =>
            type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.CanRead && p.GetIndexParameters().Length == 0)
                .GroupBy(p => p.Name).Select(g => g.First()) // hidden by "new"; the derived one comes first
                .Select(p => new FieldRule(p.Name, p.Name, p, true, true))
                .ToList();

        /// <summary>Name in requests.</summary>
        public string Name { get; }
        /// <summary>Property path in the model.</summary>
        public string Path { get; }
        public Type Type { get; }
        public bool CanFilter { get; }
        public bool CanSort { get; }
        public string Description { get; }
        /// <summary>Normalized names; null means no restriction.</summary>
        public IReadOnlyList<string> Operators { get; }
    }
}
