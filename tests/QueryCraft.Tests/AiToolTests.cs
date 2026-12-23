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
                var request = QueryRequest.FromJson(JsonSerializer.SerializeToElement(new Dictionary<string, object>(arguments)));
                var items = _applier.Apply(_source(), request).ToList();
                var total = _applier.ApplyFilter(_source(), request).Count(); // shows the model that there are more items
                return new(new { total, items });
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
        Action<QueryCraftOptions> options = o =>
        {
            o.For<ProductInfo>(f => f.AllowAll());
            o.MaxTake = 2;
        };
        var tool = new QueryTool<ProductInfo>("search_products", "Finds products.",
            () => db.Products.Select(p => new ProductInfo { Id = p.Id, Name = p.Name, Price = p.Price, Category = p.Category.Name }),
            Service<IQueryApplier>(options), Service<IQuerySchemaProvider>(options));

        Assert.Contains("Price in EUR", tool.JsonSchema.GetRawText());

        async Task<JsonElement> Call(string json) => JsonSerializer.SerializeToElement(
            await tool.InvokeAsync(new AIFunctionArguments(JsonSerializer.Deserialize<Dictionary<string, object>>(json))));

        static IEnumerable<int> Ids(JsonElement result) => result.GetProperty("items").EnumerateArray().Select(p => p.GetProperty("Id").GetInt32());

        var found = await Call("""{"filter":{"Category":{"in":["Fruit","Exotic"]}},"sort":[{"field":"Id","desc":true}]}""");
        Assert.Equal(new[] { 3, 1 }, Ids(found));
        Assert.Equal(2, found.GetProperty("total").GetInt32());

        // MaxTake cuts the list off, and the model can see it.
        var cut = await Call("""{"sort":[{"field":"Id"}]}""");
        Assert.Equal(new[] { 1, 2 }, Ids(cut));
        Assert.Equal(3, cut.GetProperty("total").GetInt32());
        Assert.Contains("Default: 2.", tool.JsonSchema.GetRawText());

        Assert.Equal("Error: filter.Stock.gt: Field 'Stock' doesn't exist. Available: Id, Name, Price, Category.", (await Call("""{"filter":{"Stock":{"gt":1}}}""")).GetString());
    }
}
