using System.Collections.Generic;

namespace QueryCraft.Querying
{
    /// <summary>Request body with a filter, sorting and paging. Every part is optional.</summary>
    public class QueryRequest
    {
        public Dictionary<string, object> Filter { get; set; }
        public List<SortField> Sort { get; set; }
        public int? Skip { get; set; }
        public int? Take { get; set; }
    }

    public class SortField
    {
        public string Field { get; set; }
        public bool Desc { get; set; }
    }
}
