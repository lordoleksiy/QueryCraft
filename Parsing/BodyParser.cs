using System;
using System.Collections.Generic;
using QueryCraft.Interfaces;
using QueryCraft.MVC;
using QueryCraft.Operators;

namespace QueryCraft.Parsing
{
    public class BodyParser : IParser
    {
        private readonly JsonFilterParser _jsonParser = new JsonFilterParser();
        private readonly LinqFilterBuilder _linqBuilder;

        public BodyParser(IOperatorConverter operatorConverter, QueryCraftOptions options = null)
        {
            _linqBuilder = new LinqFilterBuilder(operatorConverter, options);
        }

        public IOperator Parse(Dictionary<string, object> filterBody, Type type) =>
            _linqBuilder.Build(_jsonParser.Parse(filterBody), type);
    }
}
