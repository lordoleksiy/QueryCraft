using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using QueryCraft.Operators;

namespace QueryCraft.Operators.Logical
{
    public class OrOperator : BaseOperator
    {
        public List<IOperator> Operators { get; set; }
        public OrOperator(List<IOperator> operators, ParameterExpression type) : base(type)
        {
            Operators = operators;
        }

        public override Expression<Func<T, bool>> GetPredicate<T>()
        {
            if (Operators == null || Operators.Count == 0)
            {
                throw new ArgumentException("Or cannot be created with no child operators.");
            }

            Expression body = null;
            foreach (var op in Operators)
            {
                var operand = op.GetPredicate<T>().Body;
                body = body == null ? operand : Expression.OrElse(body, operand);
            }

            return Expression.Lambda<Func<T, bool>>(body, TypeExpression);
        }
    }
}
