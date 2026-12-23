using System;

namespace QueryCraft
{
    public enum QueryErrorCode
    {
        /// <summary>The request structure is wrong.</summary>
        InvalidFormat,
        /// <summary>The field is missing or not allowed; the two are deliberately not distinguished.</summary>
        UnknownField,
        /// <summary>The operator is missing or not allowed for the field.</summary>
        UnknownOperator,
        /// <summary>The value or the operator does not fit the field type.</summary>
        InvalidValue,
        /// <summary>A limit from the options is exceeded.</summary>
        LimitExceeded
    }

    /// <summary>
    /// An invalid request. The message is meant for the client and says how to fix the request,
    /// so it can also be sent back to an LLM as a tool result.
    /// </summary>
    public class QueryCraftException : ArgumentException
    {
        public QueryCraftException(QueryErrorCode code, string reason, string path = null, Exception innerException = null)
            : base(string.IsNullOrEmpty(path) ? reason : $"{path}: {reason}", innerException)
        {
            Code = code;
            Reason = reason;
            Path = path;
        }

        public QueryErrorCode Code { get; }

        /// <summary>Where the problem is, for example <c>filter.or[1].Price.gt</c>. Null if it concerns the whole request.</summary>
        public string Path { get; }

        /// <summary>The message without the path.</summary>
        public string Reason { get; }

        internal QueryCraftException At(string path) => new QueryCraftException(Code, Reason, path, this);
    }
}
