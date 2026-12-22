using System.ComponentModel;
using System.Text.Json;
using Microsoft.Extensions.AI;
using QueryCraft.Interfaces;
using QueryCraft.MVC;
using QueryCraft.Querying;
using Xunit;
using static QueryCraft.Tests.TestData;

namespace QueryCraft.Tests;

/// <summary>The README recipe for LLM tools. Keep QueryTool in sync with README.md.</summary>
public class AiToolTests
{
    public class QueryTool<T> : AIFunction
    {
        private readonly Func<IQueryable<T>> _source;
        private readonly IQueryApplier _applier;

        public QueryTool(string name, string description, Func<IQueryable<T>> source, IQueryApplier applier, IQuerySchemaProvider schemas)
        {
            Name = name;
            Description = description;
            JsonSchema = schemas.GetSchema<T>();
            _source = source;
            _applier = applier;
        }

        public override string Name { get; }
        public override string Description { get; }
        public override JsonElement JsonSchema { get; }

        protected override ValueTask<object> InvokeCoreAsync(AIFunctionArguments arguments, CancellationToken cancellationToken)
        {
            try
            {
                var json = JsonSerializer.SerializeToElement(new Dictionary<string, object>(arguments));
                return new(_applier.Apply(_source(), QueryRequest.FromJson(json)).ToList());
            }
            catch (QueryCraftException ex)
            {
                return new("Error: " + ex.Message); // the model reads it and corrects the call
            }
        }
    }

    public class ProductInfo
    {
        public int Id { get; set; }
        public string Name { get; set; }
        [Description("Price in EUR")]
        public decimal Price { get; set; }
        public string Category { get; set; }
    }

    [Fact]
    public async Task Tool_queries_a_projection_in_sql()
    {
        using var db = EfCoreTests.CreateDb();
        Action<QueryCraftOptions> options = o => o.MaxTake = 50;
        var tool = new QueryTool<ProductInfo>("search_products", "Finds products.",
            () => db.Products.Select(p => new ProductInfo { Id = p.Id, Name = p.Name, Price = p.Price, Category = p.Category.Name }),
            Service<IQueryApplier>(options), Service<IQuerySchemaProvider>(options));

        Assert.Contains("Price in EUR", tool.JsonSchema.GetRawText());

        async Task<object> Call(string json) =>
            await tool.InvokeAsync(new AIFunctionArguments(JsonSerializer.Deserialize<Dictionary<string, object>>(json)));

        var found = Assert.IsType<List<ProductInfo>>(await Call("""{"filter":{"Category":{"in":["Fruit","Exotic"]}},"sort":[{"field":"Id","desc":true}]}"""));
        Assert.Equal(new[] { 3, 1 }, found.Select(p => p.Id));
        Assert.Equal("Error: filter.Stock.gt: Field 'Stock' doesn't exist. Available: Id, Name, Price, Category.", await Call("""{"filter":{"Stock":{"gt":1}}}"""));
    }
}
