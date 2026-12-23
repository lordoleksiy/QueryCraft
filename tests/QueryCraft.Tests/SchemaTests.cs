using System.Text.Json;
using System.Text.Json.Nodes;
using Json.Schema;
using QueryCraft.Interfaces;
using QueryCraft.MVC;
using QueryCraft.Querying;
using Xunit;
using static QueryCraft.Tests.TestData;

namespace QueryCraft.Tests;

public class SchemaTests
{
    private static JsonElement Schema<T>(Action<QueryCraftOptions> configure = null) =>
        Service<IQuerySchemaProvider>(configure).GetSchema<T>();

    private static bool IsValid(JsonElement schema, string json) =>
        JsonSchema.FromText(schema.GetRawText()).Evaluate(JsonNode.Parse(json)).IsValid;

    private static void Rules(QueryCraftOptions options)
    {
        options.MaxTake = 50;
        options.For<Product>(f => f
            .Allow(p => p.Id).Allow(p => p.Name).Allow(p => p.Stock, sort: false).Allow(p => p.Rating).Allow(p => p.Price)
            .Allow(p => p.Enabled).Allow(p => p.Status).Allow(p => p.Created).Allow(p => p.Code)
            .Allow(p => p.Category.Name, name: "category", operators: new[] { "eq", "in" }));
    }

    // The schema and the parser must agree, otherwise a model is told to send what is then rejected.
    [Theory]
    [InlineData("{}", true)]
    [InlineData("""{"filter":{"Stock":{"gt":5,"lte":20},"Name":{"contains":"a"}},"sort":[{"field":"Price","desc":true}],"skip":0,"take":50}""", true)]
    [InlineData("""{"filter":{"or":[{"Id":{"in":[1,2]}},{"not":{"and":[{"Enabled":{"eq":true}}]}}]}}""", true)]
    [InlineData("""{"filter":{"Rating":{"eq":null}}}""", true)]
    [InlineData("""{"filter":{"Rating":{"in":[1,null]},"Price":{"between":[1.5,2]}}}""", true)]
    [InlineData("""{"filter":{"Rating":{"isnull":true}}}""", true)]
    [InlineData("""{"filter":{"Status":{"nin":["Draft"]}}}""", true)]
    [InlineData("""{"filter":{"Created":{"gte":"2024-03-01T00:00:00Z"}}}""", true)]
    [InlineData("""{"filter":{"Code":{"eq":"11111111-1111-1111-1111-111111111111"}}}""", true)]
    [InlineData("""{"filter":{"category":{"eq":"Fruit"}}}""", true)]
    [InlineData("""{"filter":{"category":{"contains":"F"}}}""", false)]
    [InlineData("""{"filter":{"Weight":{"gt":1}}}""", false)]
    [InlineData("""{"filter":{"Stock":{"eq":null}}}""", false)]
    [InlineData("""{"filter":{"Stock":{"contains":"1"}}}""", false)]
    [InlineData("""{"filter":{"Stock":{"between":[1]}}}""", false)]
    [InlineData("""{"filter":{"Name":{"gt":"a"}}}""", false)]
    [InlineData("""{"filter":{"Enabled":{"gt":true}}}""", false)]
    [InlineData("""{"filter":{"Status":{"eq":"Nope"}}}""", false)]
    [InlineData("""{"filter":{"Status":{"gt":"Draft"}}}""", false)]
    [InlineData("""{"filter":{"or":[]}}""", false)]
    [InlineData("""{"filter":{"Stock":5}}""", false)]
    [InlineData("""{"sort":[{"field":"Stock"}]}""", false)]
    [InlineData("""{"sort":[{"desc":true}]}""", false)]
    [InlineData("""{"take":51}""", false)]
    [InlineData("""{"where":{}}""", false)]
    public void Schema_and_parser_agree(string json, bool valid)
    {
        Assert.Equal(valid, IsValid(Schema<Product>(Rules), json));

        // Id 2 has no category, which only a database handles without an exception.
        var products = Products.Where(p => p.Category != null).AsQueryable();
        var error = Record.Exception(() => Service<IQueryApplier>(Rules).Apply(products, QueryRequest.FromJson(json)).ToList());
        if (valid) Assert.Null(error);
        else Assert.IsType<QueryCraftException>(error);
    }

    [Fact]
    public void Contains_only_allowed_fields_with_descriptions()
    {
        var schema = Schema<Product>(Rules);
        Assert.DoesNotContain("Weight", schema.GetRawText());
        var filter = schema.GetProperty("$defs").GetProperty("filter").GetProperty("properties");
        Assert.Equal("Category title", filter.GetProperty("category").GetProperty("description").GetString());
        Assert.Equal(filter.GetProperty("Id").GetRawText(), filter.GetProperty("Stock").GetRawText()); // shared definition
    }

    [Fact]
    public void Unconfigured_types_expose_simple_properties_only()
    {
        var filter = Schema<Product>().GetProperty("$defs").GetProperty("filter").GetProperty("properties");
        Assert.True(filter.TryGetProperty("Weight", out _));
        Assert.False(filter.TryGetProperty("Category", out _));
    }

    [Fact]
    public void Closed_types_have_neither_filter_nor_sort()
    {
        var schema = Schema<Product>(o => o.AllowUnconfiguredTypes = false);
        Assert.True(IsValid(schema, """{"take":1}"""));
        Assert.False(IsValid(schema, """{"filter":{}}"""));
        Assert.False(IsValid(schema, """{"sort":[]}"""));
    }

    [Fact]
    public void Other_types()
    {
        var schema = Schema<Other>(o => o.ConverterTypes[typeof(Uri)] = text => new Uri(text));
        const string json = """
            {"filter":{"Day":{"gt":"2024-01-01"},"Time":{"lt":"10:30:00"},"Moment":{"lte":"2024-01-01T00:00:00+02:00"},
            "Duration":{"gt":"01:00:00"},"Big":{"eq":9000000000},"Site":{"eq":"https://example.com"},"Status":{"in":["Active",null]}}}
            """;
        Assert.True(IsValid(schema, json));
        Service<IQueryApplier>(o => o.ConverterTypes[typeof(Uri)] = text => new Uri(text))
            .Apply(Array.Empty<Other>().AsQueryable(), QueryRequest.FromJson(json));
    }

    private class Other
    {
        public DateOnly Day { get; set; }
        public TimeOnly? Time { get; set; }
        public DateTimeOffset Moment { get; set; }
        public TimeSpan Duration { get; set; }
        public long Big { get; set; }
        public Uri Site { get; set; }
        public Status? Status { get; set; }
        public byte[] Data { get; set; }
        public List<Product> Products { get; set; }
        public string this[int index] => null;
    }
}
