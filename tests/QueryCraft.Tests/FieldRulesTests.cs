using QueryCraft.Filtering;
using QueryCraft.Interfaces;
using QueryCraft.MVC;
using QueryCraft.Querying;
using Xunit;
using static QueryCraft.Tests.TestData;

namespace QueryCraft.Tests;

public class FieldRulesTests
{
    private static string Run(string json, Action<QueryCraftOptions> configure = null) => string.Join(",",
        Service<IQueryApplier>(configure).Apply(Products.AsQueryable(), QueryRequest.FromJson(json)).Select(p => p.Id));

    private static QueryCraftException Fail(string json, Action<QueryCraftOptions> configure = null) =>
        Assert.Throws<QueryCraftException>(() => Run(json, configure));

    [Theory]
    [InlineData("""{"filter":{"stock":{"gt":5}}}""", "2,3")]
    [InlineData("""{"sort":[{"field":"stock","desc":true}]}""", "3,2,1")]
    public void Field_names_ignore_case(string json, string expected) => Assert.Equal(expected, Run(json));

    [Fact]
    public void Nested_fields_need_a_rule()
    {
        Assert.Equal(QueryErrorCode.UnknownField, Fail("""{"filter":{"Category.Name":{"eq":"Fruit"}}}""").Code);
        Assert.Equal("1", Run("""{"filter":{"Stock":{"lt":10},"Category.Name":{"eq":"Fruit"}}}""",
            o => o.For<Product>(f => f.Allow(p => p.Stock).Allow(p => p.Category.Name))));
    }

    [Fact]
    public void Renamed_field_hides_the_real_name()
    {
        Action<QueryCraftOptions> rules = o => o.For<Product>(f => f.Allow(p => p.Stock, name: "quantity"));
        Assert.Equal("3,2", Run("""{"filter":{"quantity":{"gt":5}},"sort":[{"field":"quantity","desc":true}]}""", rules));

        var error = Fail("""{"filter":{"Stock":{"gt":5}}}""", rules);
        Assert.Equal("filter.Stock.gt: Field 'Stock' doesn't exist. Available: quantity.", error.Message);
        Assert.DoesNotContain("Stock", Fail("""{"filter":{"quantity":{"contains":"x"}}}""", rules).Message);
    }

    [Fact]
    public void Operators_can_be_restricted()
    {
        Action<QueryCraftOptions> rules = o => o.For<Product>(f => f.Allow(p => p.Name, operators: new[] { "eq", "Starts With" }));
        Assert.Equal("2,3", Run("""{"filter":{"Name":{"startsWith":"P"}}}""", rules));

        var error = Fail("""{"filter":{"Name":{"contains":"P"}}}""", rules);
        Assert.Equal(QueryErrorCode.UnknownOperator, error.Code);
        Assert.Contains("Available: eq, startswith.", error.Message);
    }

    [Fact]
    public void Invalid_rules_are_rejected()
    {
        var options = new QueryCraftOptions();
        Assert.Throws<ArgumentException>(() => options.For<Product>(f => f.Allow(p => p.Id, name: "or")));
        Assert.Throws<ArgumentException>(() => options.For<Product>(f => f.Allow(p => p.Id, name: "x").Allow(p => p.Stock, name: "x")));
    }

    [Theory]
    [InlineData("""{"filter":{"or":[{"Id":{"eq":1}},{"Nope":{"eq":1}}]}}""", QueryErrorCode.UnknownField, "filter.or[1].Nope.eq")]
    [InlineData("""{"filter":{"not":{"Stock":{"like":1}}}}""", QueryErrorCode.UnknownOperator, "filter.not.Stock.like")]
    [InlineData("""{"filter":{"Stock":{"gt":"many"}}}""", QueryErrorCode.InvalidValue, "filter.Stock.gt")]
    [InlineData("""{"filter":{"Name":{"gt":"a"}}}""", QueryErrorCode.InvalidValue, "filter.Name.gt")]
    [InlineData("""{"filter":{"Name":{"between":["a","b"]}}}""", QueryErrorCode.InvalidValue, "filter.Name.between")]
    [InlineData("""{"filter":{"and":[{"Stock":5}]}}""", QueryErrorCode.InvalidFormat, "filter.and[0].Stock")]
    [InlineData("""{"filter":{"or":[]}}""", QueryErrorCode.InvalidFormat, "filter.or")]
    [InlineData("""{"sort":[{"field":"Id"},{"field":"Nope"}]}""", QueryErrorCode.UnknownField, "sort[1].field")]
    [InlineData("""{"sort":[{"field":"Id"},{"field":"id","desc":true}]}""", QueryErrorCode.InvalidFormat, "sort[1].field")]
    [InlineData("""{"take":-1}""", QueryErrorCode.InvalidValue, "take")]
    [InlineData("""{"where":{"Id":{"eq":1}}}""", QueryErrorCode.InvalidFormat, "where")]
    [InlineData("""{"take":"many"}""", QueryErrorCode.InvalidFormat, "take")]
    [InlineData("""{"filter":{"Id":{"gt":1},"Id":{"lt":3}}}""", QueryErrorCode.InvalidFormat, "filter.Id")]
    [InlineData("""{"filter":{"Id":{"gt":1}},"Filter":{}}""", QueryErrorCode.InvalidFormat, "filter")]
    [InlineData("[]", QueryErrorCode.InvalidFormat, null)]
    [InlineData("null", QueryErrorCode.InvalidFormat, null)]
    [InlineData("", QueryErrorCode.InvalidFormat, null)]
    [InlineData("{", QueryErrorCode.InvalidFormat, null)]
    public void Errors_have_code_and_path(string json, QueryErrorCode code, string path)
    {
        var error = Fail(json);
        Assert.Equal(code, error.Code);
        Assert.Equal(path, error.Path);
    }

    [Fact]
    public void Limits()
    {
        Assert.Equal("2", Run("""{"filter":{"Id":{"gt":1,"lt":3}}}""", o => o.MaxConditions = 2));
        Assert.Equal(QueryErrorCode.LimitExceeded, Fail("""{"filter":{"or":[{"Id":{"gt":1,"lt":3}},{"Id":{"eq":1}}]}}""", o => o.MaxConditions = 2).Code);
        Assert.Equal(QueryErrorCode.LimitExceeded, Fail("""{"filter":{"Id":{"in":[1,2,3]}}}""", o => o.MaxListItems = 2).Code);
        Assert.Equal(QueryErrorCode.LimitExceeded, Fail("""{"take":11}""", o => o.MaxTake = 10).Code);
    }

    [Fact]
    public void Options_are_optional() => Assert.Equal("1", Match("""{"Id":{"eq":1}}"""));
}
