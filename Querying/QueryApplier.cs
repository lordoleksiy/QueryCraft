using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using QueryCraft.Extensions;
using QueryCraft.Interfaces;
using QueryCraft.MVC;
using QueryCraft.Operators;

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
            if (filter == null || filter.Count == 0)
            {
                return source;
            }

            try
            {
                return source.Where(_parser.Parse(filter, typeof(T)).GetPredicate<T>());
            }
            catch (QueryCraftException ex)
            {
                throw ex.At(ex.Path == null ? "filter" : "filter." + ex.Path);
            }
        }

        private IQueryable<T> ApplySort<T>(IQueryable<T> source, List<SortField> sort)
        {
            if (sort == null)
            {
                return source;
            }

            var parameter = Expression.Parameter(typeof(T), typeof(T).Name);
            var query = source.Expression;
            var used = new HashSet<string>();
            for (int i = 0; i < sort.Count; i++)
            {
                var key = GetSortKey(parameter, sort[i]?.Field, $"sort[{i}].field", used);
                var method = (i == 0 ? nameof(Queryable.OrderBy) : nameof(Queryable.ThenBy)) + (sort[i].Desc ? "Descending" : "");
                query = Expression.Call(typeof(Queryable), method, new[] { typeof(T), key.Type }, query, Expression.Quote(Expression.Lambda(key, parameter)));
            }

            return sort.Count == 0 ? source : source.Provider.CreateQuery<T>(query);
        }

        private Expression GetSortKey(ParameterExpression parameter, string name, string path, HashSet<string> used)
        {
            FieldRule field;
            try
            {
                field = _options.GetSortField(parameter.Type, name);
            }
            catch (QueryCraftException ex)
            {
                throw ex.At(path);
            }

            if (!TypeExtensions.IsComparable(field.Type))
            {
                throw new QueryCraftException(QueryErrorCode.InvalidValue, $"Field '{field.Name}' cannot be used for sorting.", path);
            }

            // Repeating a field changes nothing in the result but makes the SQL arbitrarily long.
            if (!used.Add(field.Path))
            {
                throw new QueryCraftException(QueryErrorCode.InvalidFormat, $"Field '{field.Name}' is repeated.", path);
            }

            return PropertyPath.Create(parameter, field.Path);
        }

        private IQueryable<T> ApplyPage<T>(IQueryable<T> source, int? skip, int? take)
        {
            if (skip < 0 || take < 0)
            {
                throw new QueryCraftException(QueryErrorCode.InvalidValue, "Cannot be negative.", skip < 0 ? "skip" : "take");
            }

            if (take > _options.MaxTake)
            {
                throw new QueryCraftException(QueryErrorCode.LimitExceeded, $"Cannot be greater than {_options.MaxTake}.", "take");
            }

            take ??= _options.MaxTake;
            if (skip > 0) source = source.Skip(skip.Value);
            if (take != null) source = source.Take(take.Value);
            return source;
        }
    }
}
