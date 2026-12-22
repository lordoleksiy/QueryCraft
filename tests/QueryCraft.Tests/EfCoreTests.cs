using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using QueryCraft.Interfaces;
using QueryCraft.Querying;
using Xunit;
using static QueryCraft.Tests.TestData;

namespace QueryCraft.Tests;

/// <summary>EF Core throws if a predicate cannot be translated to SQL.</summary>
public class EfCoreTests
{
    [Theory]
    [InlineData("{}", "1,2,3")]
    [InlineData("""{"Stock":{"in":[5,20]}}""", "1,3")]
    [InlineData("""{"Name":{"nin":["Apple"]}}""", "2,3")]
    [InlineData("""{"Rating":{"in":[4,null]}}""", "1,2")]
    [InlineData("""{"Rating":{"isnull":true}}""", "2")]
    [InlineData("""{"Stock":{"isnull":false}}""", "1,2,3")]
    [InlineData("""{"Name":{"contains":"ea"}}""", "2,3")]
    [InlineData("""{"Name":{"startswith":"P"},"Stock":{"between":[1,10]}}""", "2")]
    [InlineData("""{"or":[{"Rating":{"gt":4}},{"Status":{"eq":"Draft"}},{"not":{"Id":{"gt":1}}}]}""", "1,2,3")]
    public void Translates_to_sql(string json, string expected)
    {
        using var db = CreateDb();

        var predicate = Parser().Parse(Json(json), typeof(Product)).GetPredicate<Product>();
        Assert.Equal(expected, string.Join(",", db.Products.Where(predicate).OrderBy(p => p.Id).Select(p => p.Id)));
    }

    [Theory]
    [InlineData("""{"Stock":{"gt":5}}""", """{"Stock":{"gt":6}}""")]
    [InlineData("""{"Name":{"contains":"a"}}""", """{"Name":{"contains":"b"}}""")]
    [InlineData("""{"Stock":{"between":[1,2]}}""", """{"Stock":{"between":[3,4]}}""")]
    [InlineData("""{"Stock":{"in":[1,2]}}""", """{"Stock":{"in":[3,4,5]}}""")]
    public void Different_values_share_one_sql_text(string first, string second)
    {
        using var db = CreateDb();
        string Sql(string json)
        {
            var predicate = Parser().Parse(Json(json), typeof(Product)).GetPredicate<Product>();
            var lines = db.Products.Where(predicate).ToQueryString().Split('\n');
            return string.Join('\n', lines.Where(line => !line.StartsWith(".param")));
        }

        Assert.Contains("@", Sql(first));
        Assert.Equal(Sql(first), Sql(second));
    }

    [Fact]
    public void Sorts_and_pages_in_sql()
    {
        using var db = CreateDb();
        var request = new QueryRequest
        {
            Filter = Json("""{"Id":{"gt":0}}"""),
            Sort = new() { new() { Field = "Enabled", Desc = true }, new() { Field = "Rating", Desc = true } },
            Skip = 1,
            Take = 1
        };
        Assert.Equal(1, Service<IQueryApplier>().Apply(db.Products, request).Single().Id);
    }

    private static Db CreateDb()
    {
        var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        var db = new Db(new DbContextOptionsBuilder<Db>().UseSqlite(connection).Options);
        db.Database.EnsureCreated();
        db.AddRange(Products);
        db.SaveChanges();
        return db;
    }

    public class Db : DbContext
    {
        public Db(DbContextOptions<Db> options) : base(options) { }
        public DbSet<Product> Products { get; set; }
    }
}
