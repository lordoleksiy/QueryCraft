using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using QueryCraft.Extensions;
using QueryCraft.Interfaces;
using QueryCraft.MVC;

namespace QueryCraft.Querying
{
    public class QueryApplier : IQueryApplier
    {
        private readonly IParser _parser;
        private readonly QueryCraftOptions _options;

        public QueryApplier(IParser parser, QueryCraftOptions options)
        {
            _parser = parser ?? throw new ArgumentNullException(nameof(parser));
            _options = options ?? throw new ArgumentNullException(nameof(options));
        }

        public IQueryable<T> Apply<T>(IQueryable<T> source, QueryRequest request) =>
            ApplyPage(ApplySort(ApplyFilter(source, request), request?.Sort), request?.Skip, request?.Take);

        public IQueryable<T> ApplyFilter<T>(IQueryable<T> source, QueryRequest request)
        {
            var filter = request?.Filter;
            return filter == null || filter.Count == 0
                ? source
                : source.Where(_parser.Parse(filter, typeof(T)).GetPredicate<T>());
        }

        private IQueryable<T> ApplySort<T>(IQueryable<T> source, List<SortField> sort)
        {
            if (sort == null)
            {
                return source;
            }

            var parameter = Expression.Parameter(typeof(T), typeof(T).Name);
            var query = source.Expression;
            for (int i = 0; i < sort.Count; i++)
            {
                var property = _options.GetSortProperty(typeof(T), sort[i]?.Field);
                if (!TypeExtensions.IsComparable(property.PropertyType))
                {
                    throw new ArgumentException($"Field '{property.Name}' cannot be used for sorting.");
                }

                var method = (i == 0 ? nameof(Queryable.OrderBy) : nameof(Queryable.ThenBy)) + (sort[i].Desc ? "Descending" : "");
                var key = Expression.Lambda(Expression.Property(parameter, property), parameter);
                query = Expression.Call(typeof(Queryable), method, new[] { typeof(T), property.PropertyType }, query, Expression.Quote(key));
            }

            return sort.Count == 0 ? source : source.Provider.CreateQuery<T>(query);
        }

        private IQueryable<T> ApplyPage<T>(IQueryable<T> source, int? skip, int? take)
        {
            if (skip < 0 || take < 0)
            {
                throw new ArgumentException("'skip' and 'take' cannot be negative.");
            }

            if (take > _options.MaxTake)
            {
                throw new ArgumentException($"'take' cannot be greater than {_options.MaxTake}.");
            }

            take ??= _options.MaxTake;
            if (skip > 0) source = source.Skip(skip.Value);
            if (take != null) source = source.Take(take.Value);
            return source;
        }
    }
}
