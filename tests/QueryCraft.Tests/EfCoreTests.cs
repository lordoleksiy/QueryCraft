using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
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
        using var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        using var db = new Db(new DbContextOptionsBuilder<Db>().UseSqlite(connection).Options);
        db.Database.EnsureCreated();
        db.AddRange(Products);
        db.SaveChanges();

        var predicate = Parser().Parse(Json(json), typeof(Product)).GetPredicate<Product>();
        Assert.Equal(expected, string.Join(",", db.Products.Where(predicate).OrderBy(p => p.Id).Select(p => p.Id)));
    }

    public class Db : DbContext
    {
        public Db(DbContextOptions<Db> options) : base(options) { }
        public DbSet<Product> Products { get; set; }
    }
}
