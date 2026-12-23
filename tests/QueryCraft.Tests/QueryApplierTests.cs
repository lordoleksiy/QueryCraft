using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using QueryCraft.Interfaces;
using QueryCraft.MVC;
using QueryCraft.Querying;
using Xunit;
using static QueryCraft.Tests.TestData;

namespace QueryCraft.Tests;

public class QueryApplierTests
{
    // The same settings ASP.NET Core uses for request bodies.
    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);

    private static string Run(string json, Action<QueryCraftOptions> configure = null)
    {
        var request = JsonSerializer.Deserialize<QueryRequest>(json, Web);
        return string.Join(",", Service<IQueryApplier>(configure).Apply(Products.AsQueryable(), request).Select(p => p.Id));
    }

    [Theory]
    [InlineData("{}", "1,2,3")]
    [InlineData("""{"filter":{},"sort":[]}""", "1,2,3")]
    [InlineData("""{"sort":[{"field":"Price","desc":true}]}""", "3,2,1")]
    [InlineData("""{"sort":[{"field":"Rating"}]}""", "2,1,3")]
    [InlineData("""{"sort":[{"field":"Enabled"},{"field":"Stock","desc":true}]}""", "2,3,1")]
    [InlineData("""{"skip":1}""", "2,3")]
    [InlineData("""{"take":2}""", "1,2")]
    [InlineData("""{"take":0}""", "")]
    [InlineData("""{"filter":{"Stock":{"gt":5}},"sort":[{"field":"Id","desc":true}],"skip":1,"take":5}""", "2")]
    public void Applies_request(string json, string expected) => Assert.Equal(expected, Run(json));

    [Fact]
    public void Null_request_returns_everything() =>
        Assert.Equal(3, Service<IQueryApplier>().Apply(Products.AsQueryable(), null).Count());

    [Fact]
    public void ApplyFilter_ignores_paging()
    {
        var request = JsonSerializer.Deserialize<QueryRequest>("""{"filter":{"Stock":{"gt":5}},"take":1}""", Web);
        Assert.Equal(2, Service<IQueryApplier>().ApplyFilter(Products.AsQueryable(), request).Count());
    }

    [Theory]
    [InlineData("""{"sort":[{"field":"Missing"}]}""", "Missing")]
    [InlineData("""{"sort":[{}]}""", "doesn't exist")]
    [InlineData("""{"sort":[null]}""", "doesn't exist")]
    [InlineData("""{"skip":-1}""", "negative")]
    [InlineData("""{"take":-1}""", "negative")]
    public void Rejects_invalid_requests(string json, string message) =>
        Assert.Contains(message, Assert.ThrowsAny<ArgumentException>(() => Run(json)).Message);

    [Fact]
    public void Rejects_sorting_by_non_comparable_field() =>
        Assert.Contains("sorting", Assert.Throws<QueryCraftException>(() => Service<IQueryApplier>().Apply(
            Array.Empty<Order>().AsQueryable(), new QueryRequest { Sort = new() { new() { Field = "Product" } } })).Message);

    [Fact]
    public void MaxTake_limits_page_size()
    {
        Action<QueryCraftOptions> max2 = o => o.MaxTake = 2;
        Assert.Equal("1,2", Run("{}", max2));
        Assert.Equal("1", Run("""{"take":1}""", max2));
        Assert.Throws<QueryCraftException>(() => Run("""{"take":3}""", max2));
    }

    [Fact]
    public void Allow_list_restricts_filter_and_sort()
    {
        Action<QueryCraftOptions> rules = o => o.For<Product>(f => f
            .Allow(p => p.Id)
            .Allow(p => p.Stock, sort: false)
            .Allow(p => p.Name, filter: false));

        Assert.Equal("3,2", Run("""{"filter":{"Stock":{"gt":5}},"sort":[{"field":"Id","desc":true}]}""", rules));
        Assert.Equal("1", Run("""{"sort":[{"field":"Name"}],"take":1}""", rules));
        foreach (var json in new[]
        {
            """{"filter":{"Price":{"gt":1}}}""",
            """{"filter":{"not":{"or":[{"Price":{"gt":1}}]}}}""",
            """{"filter":{"Name":{"eq":"Apple"}}}""",
            """{"sort":[{"field":"Stock"}]}""",
        })
        {
            Assert.Contains("doesn't exist", Assert.Throws<QueryCraftException>(() => Run(json, rules)).Message);
        }

        // IParser used directly follows the same rules, and so do derived types.
        Assert.Throws<QueryCraftException>(() => Match("""{"Price":{"gt":1}}""", Parser(rules)));
        Assert.Throws<QueryCraftException>(() => Parser(rules).Parse(Body("""{"Price":{"gt":1}}"""), typeof(SpecialProduct)));
    }

    [Fact]
    public void Unconfigured_types_are_closed_by_default()
    {
        var applier = new ServiceCollection().RegisterQueryCraft().BuildServiceProvider().CreateScope()
            .ServiceProvider.GetRequiredService<IQueryApplier>();

        foreach (var json in new[] { """{"sort":[{"field":"Id"}]}""", """{"filter":{"Id":{"eq":1}}}""" })
        {
            var error = Assert.Throws<QueryCraftException>(() => applier.Apply(Products.AsQueryable(), QueryRequest.FromJson(json)));
            Assert.Equal(QueryErrorCode.UnknownField, error.Code);
        }
    }

    [Fact]
    public void AllowAll_opens_top_level_properties_and_keeps_rules()
    {
        Action<QueryCraftOptions> rules = o =>
        {
            o.AllowUnconfiguredTypes = false;
            o.For<Product>(f => f.Allow(p => p.Stock, name: "quantity").Allow(p => p.Name, filter: false).AllowAll());
        };

        Assert.Equal("3", Run("""{"filter":{"Price":{"gt":5},"quantity":{"gt":5}},"sort":[{"field":"Name"}]}""", rules));
        Assert.Throws<QueryCraftException>(() => Run("""{"filter":{"Stock":{"gt":5}}}""", rules));
        Assert.Throws<QueryCraftException>(() => Run("""{"filter":{"Name":{"eq":"Apple"}}}""", rules));
        Assert.Throws<QueryCraftException>(() => Run("""{"filter":{"Category.Name":{"eq":"Fruit"}}}""", rules));
    }

    [Fact]
    public void Allow_accepts_only_properties() =>
        Assert.Throws<ArgumentException>(() => new QueryCraftOptions().For<Product>(f => f.Allow(p => p.Name.Trim())));

    private class SpecialProduct : Product { }

    private class Order
    {
        public Product Product { get; set; }
    }
}
