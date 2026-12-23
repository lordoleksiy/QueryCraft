using System.Linq;
using System.Linq.Expressions;

namespace QueryCraft.Operators
{
    internal static class PropertyPath
    {
        /// <summary>Turns "Category.Name" into <c>x.Category.Name</c>.</summary>
        public static MemberExpression Create(ParameterExpression parameter, string path) =>
            (MemberExpression)path.Split('.').Aggregate((Expression)parameter, Expression.Property);
    }
}
