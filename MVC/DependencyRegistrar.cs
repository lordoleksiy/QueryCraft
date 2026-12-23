using Microsoft.Extensions.DependencyInjection;
using QueryCraft.Convertors;
using QueryCraft.Interfaces;
using QueryCraft.Parsing;
using QueryCraft.Querying;
using QueryCraft.Schema;
using QueryCraft.TypeConversations;
using System;

namespace QueryCraft.MVC
{
    public static class DependencyRegistrar
    {
        public static IServiceCollection RegisterQueryCraft(this IServiceCollection services, Action<QueryCraftOptions> configureOptions = null)
        {
            if (services == null)
            {
                throw new ArgumentNullException(nameof(services));
            }

            var options = new QueryCraftOptions();
            configureOptions?.Invoke(options);

            RegisterTypeConverter(services, options);
            RegisterOperatorConverter(services, options);
            services.AddSingleton(options);
            services.AddSingleton<IQuerySchemaProvider, QuerySchemaProvider>();
            services.AddScoped<IParser, BodyParser>();
            services.AddScoped<IQueryApplier, QueryApplier>();
            return services;
        }

        private static void RegisterTypeConverter(this IServiceCollection services, QueryCraftOptions options)
        {
            if (options != null && options.ConverterTypes !=  null)
            {
                services.AddScoped<ITypeConverter>(opt => new TypeConverter(options.ConverterTypes));
            }
            else 
            {
                services.AddScoped<ITypeConverter, TypeConverter>();
            }
        }

        private static void RegisterOperatorConverter(this IServiceCollection services, QueryCraftOptions options)
        {
            if (options != null && options.ConverterOperators != null)
            {
                services.AddScoped<IOperatorConverter>(opt => new OperatorConverter(opt.GetRequiredService<ITypeConverter>(), options.ConverterOperators));
            }
            else
            {
                services.AddScoped<IOperatorConverter, OperatorConverter>();
            }
        }
    }
}
