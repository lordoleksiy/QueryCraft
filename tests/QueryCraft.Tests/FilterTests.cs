using System.Globalization;
using System.Linq.Expressions;
using Newtonsoft.Json.Linq;
using QueryCraft.Filtering;
using QueryCraft.Interfaces;
using QueryCraft.Operators;
using Xunit;
using static QueryCraft.Tests.TestData;

namespace QueryCraft.Tests;

public class FilterTests
{
    [Theory]
    [InlineData("""{"Name":{"eq":"Apple"}}""", "1")]
    [InlineData("""{"Name":{"ne":"Apple"}}""", "2,3")]
    [InlineData("""{"Stock":{"gt":5}}""", "2,3")]
    [InlineData("""{"Stock":{"gte":10}}""", "2,3")]
    [InlineData("""{"Stock":{"lt":10}}""", "1")]
    [InlineData("""{"Stock":{"lte":10}}""", "1,2")]
    [InlineData("""{"Stock":{"between":[5,10]}}""", "1,2")]
    [InlineData("""{"Rating":{"between":[5,6]}}""", "3")]
    [InlineData("""{"Name":{"startsWith":"P"}}""", "2,3")]
    [InlineData("""{"Name":{"endsWith":"apple"}}""", "3")]
    [InlineData("""{"Name":{"contains":"ea"}}""", "2,3")]
    [InlineData("""{"Stock":{"in":[5,20]}}""", "1,3")]
    [InlineData("""{"Stock":{"nin":[5,20]}}""", "2")]
    [InlineData("""{"Stock":{"in":5}}""", "1")]
    [InlineData("""{"Stock":{"in":[]}}""", "")]
    [InlineData("""{"Name":{"in":["Apple","Pear, green"]}}""", "1,2")]
    [InlineData("""{"Name":{"nin":["Apple","Pear, green"]}}""", "3")]
    [InlineData("""{"Rating":{"in":[4,null]}}""", "1,2")]
    [InlineData("""{"Rating":{"isNull":true}}""", "2")]
    [InlineData("""{"Rating":{"is null":false}}""", "1,3")]
    [InlineData("""{"Name":{"isnull":true}}""", "")]
    [InlineData("""{"Stock":{"isnull":true}}""", "")]
    [InlineData("""{"Stock":{"isnull":false}}""", "1,2,3")]
    public void Operators(string json, string expected) => Assert.Equal(expected, Match(json));

    [Theory]
    [InlineData("""{"Rating":{"eq":4}}""", "1")]
    [InlineData("""{"Rating":{"eq":null}}""", "2")]
    [InlineData("""{"Rating":{"ne":null}}""", "1,3")]
    [InlineData("""{"Name":{"eq":""}}""", "")]
    [InlineData("""{"Stock":{"eq":"5"}}""", "1")]
    [InlineData("""{"Discount":{"gte":0.5}}""", "1,3")]
    [InlineData("""{"Enabled":{"eq":true}}""", "1,3")]
    [InlineData("""{"Status":{"eq":"active"}}""", "1,3")]
    [InlineData("""{"Created":{"gt":"2024-03-01T00:00:00"}}""", "2,3")]
    [InlineData("""{"Code":{"eq":"11111111-1111-1111-1111-111111111111"}}""", "1")]
    public void Types(string json, string expected) => Assert.Equal(expected, Match(json));

    [Theory]
    [InlineData("{}", "1,2,3")]
    [InlineData("""{"Stock":{"gt":5},"Enabled":{"eq":true}}""", "3")]
    [InlineData("""{"Stock":{"gt":5,"lt":20}}""", "2")]
    [InlineData("""{"and":[{"Stock":{"gt":5}},{"Enabled":{"eq":true}}]}""", "3")]
    [InlineData("""{"and":{"Stock":{"gt":5},"Enabled":{"eq":true}}}""", "3")]
    [InlineData("""{"or":[{"Id":{"eq":1}},{"Id":{"eq":2}},{"Id":{"eq":9}}]}""", "1,2")]
    [InlineData("""{"or":{"Id":{"eq":1},"Stock":{"eq":20}}}""", "1,3")]
    [InlineData("""{"or":[{"Stock":{"gt":5},"Enabled":{"eq":true}},{"Id":{"eq":1}}]}""", "1,3")]
    [InlineData("""{"not":{"Id":{"eq":1}}}""", "2,3")]
    [InlineData("""{"not":{"Stock":{"gt":5},"Enabled":{"eq":true}}}""", "1,2")]
    [InlineData("""{"or":[{"and":[{"Id":{"eq":1}},{"Stock":{"eq":5}}]},{"not":{"Id":{"lt":3}}}]}""", "1,3")]
    public void Logic(string json, string expected) => Assert.Equal(expected, Match(json));

    [Fact]
    public void Null_body_matches_everything() => Assert.Equal("1,2,3", Match((Dictionary<string, object>)null));

    [Theory]
    [InlineData("""{"Missing":{"eq":1}}""", "Missing")]
    [InlineData("""{"Stock":{"like":1}}""", "like")]
    [InlineData("""{"Stock":{"eq":"abc"}}""", "'abc' is not valid for type Int32")]
    [InlineData("""{"Rating":{"eq":"abc"}}""", "'abc' is not valid for type Int32")]
    [InlineData("""{"Price":{"eq":"1,5"}}""", "'1,5' is not valid for type Decimal")]
    [InlineData("""{"Weight":{"eq":"1,5"}}""", "'1,5' is not valid for type Double")]
    [InlineData("""{"Stock":{"eq":null}}""", "null is not a valid value")]
    [InlineData("""{"Stock":{"eq":[1]}}""", "single value")]
    [InlineData("""{"Stock":{"eq":{"a":1}}}""", "Unsupported value")]
    [InlineData("""{"Stock":{"between":[1]}}""", "exactly two")]
    [InlineData("""{"Name":{"gt":"A"}}""", "not supported for type String")]
    [InlineData("""{"Enabled":{"between":[true,false]}}""", "not supported for type Boolean")]
    [InlineData("""{"Stock":{"startswith":"1"}}""", "string fields")]
    [InlineData("""{"Name":{"contains":null}}""", "require a value")]
    [InlineData("""{"Name":{"isnull":"maybe"}}""", "true or false")]
    [InlineData("""{"Stock":5}""", "must be an object")]
    [InlineData("""{"Stock":{}}""", "must be an object")]
    [InlineData("""{"and":[]}""", "'and'")]
    [InlineData("""{"or":5}""", "'or'")]
    [InlineData("""{"or":[{}]}""", "'or'")]
    [InlineData("""{"not":[]}""", "'not'")]
    public void Invalid_filters_fail_with_ArgumentException(string json, string message)
    {
        var ex = Assert.ThrowsAny<ArgumentException>(() => Match(json));
        Assert.Contains(message, ex.Message);
    }

    [Theory]
    [InlineData("uk-UA")]
    [InlineData("en-US")]
    [InlineData("tr-TR")]
    public void Values_and_names_do_not_depend_on_server_culture(string culture)
    {
        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo(culture);
        try
        {
            Assert.Equal("2,3", Match("""{"Price":{"gt":1.5}}"""));
            Assert.Equal("3", Match("""{"Weight":{"gt":0.3}}"""));
            Assert.Equal("1,3", Match("""{"Stock":{"IN":[5,20]}}"""));
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void Accepts_plain_clr_values() => Assert.Equal("1,3", Match(new Dictionary<string, object>
    {
        ["Stock"] = new Dictionary<string, object> { ["in"] = new[] { 5, 20 } }
    }));

    [Fact]
    public void Accepts_newtonsoft_values()
    {
        var body = JObject.Parse("""{"or":[{"Stock":{"in":[5]}},{"Name":{"eq":"Pineapple"}}]}""");
        Assert.Equal("1,3", Match(body.ToObject<Dictionary<string, object>>()));
    }

    [Fact]
    public void Tree_can_be_built_without_json()
    {
        var parser = new Parsing.LinqFilterBuilder(new Convertors.OperatorConverter(new TypeConversations.TypeConverter()),
            new MVC.QueryCraftOptions().For<Product>(f => f.Allow(p => p.Id)));
        var tree = new NotNode(new ConditionNode("Id", "eq", FilterValue.Scalar("1")));
        var predicate = parser.Build(tree, typeof(Product)).GetPredicate<Product>();
        Assert.Equal(new[] { 2, 3 }, Products.AsQueryable().Where(predicate).Select(p => p.Id));
    }

    [Fact]
    public void Custom_operators_and_converters()
    {
        var parser = Parser(o =>
        {
            o.ConverterOperators["Multiple Of"] = typeof(MultipleOfOperator);
            o.ConverterOperators["textEq"] = typeof(LegacyOperator);
            o.ConverterTypes[typeof(int)] = text => text == "five" ? 5 : int.Parse(text);
        });
        Assert.Equal("2,3", Match("""{"Stock":{"multipleOf":10}}""", parser));
        Assert.Equal("1", Match("""{"Name":{"textEq":"Apple"}}""", parser));
        Assert.Equal("1", Match("""{"Stock":{"eq":"five"}}""", parser));
        Assert.Equal("3", Match("""{"Rating":{"eq":"five"}}""", parser));
    }

    public class MultipleOfOperator : FilterOperator
    {
        public MultipleOfOperator(ParameterExpression type, string field, FilterValue value, ITypeConverter converter) : base(type, field, value, converter) { }

        public override Expression<Func<T, bool>> GetPredicate<T>() => Expression.Lambda<Func<T, bool>>(
            Expression.Equal(Expression.Modulo(Property, Value), Expression.Constant(0)), TypeExpression);
    }

    public class LegacyOperator : FilterOperator
    {
        public LegacyOperator(ParameterExpression type, string field, string value) : base(type, field) => Value = Expression.Constant(value);

        public override Expression<Func<T, bool>> GetPredicate<T>() =>
            Expression.Lambda<Func<T, bool>>(Expression.Equal(Property, Value), TypeExpression);
    }
}
