using QueryCraft.Operators.Filter;
using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using QueryCraft.Interfaces;
using QueryCraft.Operators;
using QueryCraft.Filtering;
using System.Reflection;

namespace QueryCraft.Convertors
{
    public class OperatorConverter: IOperatorConverter
    {
        private readonly ITypeConverter _typeConverter;
        public OperatorConverter(ITypeConverter typeConverter) 
        {
            _typeConverter = typeConverter;
        }
        public OperatorConverter(ITypeConverter typeConverter, Dictionary<string, Type> options)
        {
            _typeConverter = typeConverter;
            foreach (var key in options.Keys)
            {
                if (!options[key].IsSubclassOf(typeof(FilterOperator)))
                {
                    throw new ArgumentException($"The value associated with key '{key}' in the options dictionary must be a subclass of FilterOperator.");
                }
                operatorFactories[NormalizeName(key)] = CreateFactory(key, options[key]);
            }
        }

        // Preferred constructor is the same as in built-in operators. The older one, without a converter,
        // receives the value as text.
        private static Func<ParameterExpression, string, FilterValue, ITypeConverter, FilterOperator> CreateFactory(string name, Type operatorType)
        {
            var constructor = operatorType.GetConstructor(new[] { typeof(ParameterExpression), typeof(string), typeof(FilterValue), typeof(ITypeConverter) });
            if (constructor != null)
            {
                return (type, fieldName, value, converter) =>
                    (FilterOperator)constructor.Invoke(BindingFlags.DoNotWrapExceptions, null, new object[] { type, fieldName, value, converter }, null);
            }

            var textConstructor = operatorType.GetConstructor(new[] { typeof(ParameterExpression), typeof(string), typeof(string) });
            if (textConstructor != null)
            {
                return (type, fieldName, value, converter) =>
                    (FilterOperator)textConstructor.Invoke(BindingFlags.DoNotWrapExceptions, null, new object[] { type, fieldName, value.ToString() }, null);
            }

            throw new ArgumentException($"Operator '{name}' ({operatorType.Name}) must have a public constructor (ParameterExpression, string, FilterValue, ITypeConverter).");
        }

        internal static string NormalizeName(string name) => name.ToLowerInvariant().Replace(" ", "");

        private readonly Dictionary<string, Func<ParameterExpression, string, FilterValue, ITypeConverter, FilterOperator>> operatorFactories = new Dictionary<string, Func<ParameterExpression, string, FilterValue, ITypeConverter, FilterOperator>>()
        {
            { "eq", (type, fieldName, value, typeConverter) => new EqualOperator(type, fieldName, value, typeConverter) },
            { "ne", (type, fieldName, value, typeConverter) => new NotEqualOperator(type, fieldName, value, typeConverter) },
            { "gt", (type, fieldName, value, typeConverter) => new GreaterThanOperator(type, fieldName, value, typeConverter) },
            { "lt", (type, fieldName, value, typeConverter) => new LessThanOperator(type, fieldName, value, typeConverter) },
            { "gte", (type, fieldName, value, typeConverter) => new GreaterThanOrEqualOperator(type, fieldName, value, typeConverter) },
            { "lte", (type, fieldName, value, typeConverter) => new LessThanOrEqualOperator(type, fieldName, value, typeConverter) },
            { "in", (type, fieldName, value, typeConverter) => new InOperator(type, fieldName, value, typeConverter) },
            { "nin", (type, fieldName, value, typeConverter) => new NotInOperator(type, fieldName, value, typeConverter) },
            { "startswith", (type, fieldName, value, typeConverter) => new StartsWithOperator(type, fieldName, value, typeConverter) },
            { "endswith", (type, fieldName, value, typeConverter) => new EndsWithOperator(type, fieldName, value, typeConverter) },
            { "between", (type, fieldName, value, typeConverter) => new BetweenOperator(type, fieldName, value, typeConverter) },
            { "isnull", (type, fieldName, value, typeConverter) => new IsNullOperator(type, fieldName, value, typeConverter) },
            { "contains", (type, fieldName, value, typeConverter) => new ContainsOperator(type, fieldName, value, typeConverter) },
        };

        public FilterOperator ConvertToFilterOperator(ParameterExpression type, string operat, string fieldName, FilterValue value)
        {
            if (!operatorFactories.TryGetValue(NormalizeName(operat), out var factory))
            {
                throw new QueryCraftException(QueryErrorCode.UnknownOperator,
                    $"Unknown operator: {operat}. Available: {string.Join(", ", operatorFactories.Keys)}.");
            }

            return factory(type, fieldName, value, _typeConverter);
        }
    }
}
