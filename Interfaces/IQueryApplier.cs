using System.Linq;
using QueryCraft.Querying;

namespace QueryCraft.Interfaces
{
    public interface IQueryApplier
    {
        /// <summary>Applies the filter, sorting and paging.</summary>
        IQueryable<T> Apply<T>(IQueryable<T> source, QueryRequest request);

        /// <summary>Applies only the filter, for example to count all matches.</summary>
        IQueryable<T> ApplyFilter<T>(IQueryable<T> source, QueryRequest request);
    }
}
