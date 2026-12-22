using QueryCraft.Filtering;
using QueryCraft.Interfaces;
using QueryCraft.Operators;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq.Expressions;

namespace QueryCraft.TypeConversations
{
    public class TypeConverter: ITypeConverter
    {
        public TypeConverter() { }
        public TypeConverter(Dictionary<Type, Func<string, object>> options) 
        {
            foreach (var key in options.Keys)
            {
                Converters[key] = options[key];
            }
        }

        // Nullable types fall back to the converter of the underlying type; other types to TypeDescriptor.
        private readonly Dictionary<Type, Func<string, object>> Converters = new Dictionary<Type, Func<string, object>>()
        {
            { typeof(DateTime), value => DateTime.Parse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind) },
            { typeof(int), value => int.Parse(value, CultureInfo.InvariantCulture) },
            { typeof(bool), value => bool.Parse(value) },
            { typeof(double), value => double.Parse(value, NumberStyles.Float, CultureInfo.InvariantCulture) },
            { typeof(string), value => value },
            { typeof(Guid), value => Guid.Parse(value) }
        };

        public object GetTypedValue(FilterValue value, Type type)
        {
            var underlyingType = Nullable.GetUnderlyingType(type);

            if (value.IsList)
            {
                throw new ArgumentException($"Expected a single value but got a list: {value}");
            }

            if (value.IsNull)
            {
                return !type.IsValueType || underlyingType != null
                    ? (object)null
                    : throw new ArgumentException($"null is not a valid value for type {type.Name}.");
            }

            try
            {
                if (Converters.TryGetValue(type, out var converter))
                {
                    return converter(value.Text);
                }

                if (underlyingType != null)
                {
                    return string.IsNullOrWhiteSpace(value.Text) ? null : GetTypedValue(value, underlyingType);
                }

                return TypeDescriptor.GetConverter(type).ConvertFromInvariantString(value.Text);
            }
            catch (Exception ex) when (!(ex is ConversionException))
            {
                throw new ConversionException($"Value '{value.Text}' is not valid for type {type.Name}.", ex);
            }
        }

        public Expression GetTypedValueExpression(FilterValue value, Type type) =>
            ValueExpression.Create(GetTypedValue(value, type), type);

        public Array GetTypedArray(FilterValue value, Type elementType)
        {
            var items = value.IsList ? value.Items : new[] { value };
            var array = Array.CreateInstance(elementType, items.Count);

            for (int i = 0; i < items.Count; i++)
            {
                array.SetValue(GetTypedValue(items[i], elementType), i);
            }
            return array;
        }

        // Marks an already described failure so the nullable -> underlying recursion does not wrap it twice.
        private sealed class ConversionException : ArgumentException
        {
            public ConversionException(string message, Exception inner) : base(message, inner) { }
        }
    }
}
