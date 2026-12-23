using System.ComponentModel;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using QueryCraft.Interfaces;
using QueryCraft.MVC;

namespace QueryCraft.Tests;

public enum Status { Draft, Active }

public class Product
{
    public int Id { get; set; }
    public string Name { get; set; }
    public int Stock { get; set; }
    public int? Rating { get; set; }
    public decimal Price { get; set; }
    public decimal? Discount { get; set; }
    public double Weight { get; set; }
    public bool Enabled { get; set; }
    public Status Status { get; set; }
    public DateTime Created { get; set; }
    public Guid Code { get; set; }
    public Category Category { get; set; }
}

public class Category
{
    public int Id { get; set; }
    [Description("Category title")]
    public string Name { get; set; }
}

public static class TestData
{
    public static readonly Guid Code1 = Guid.Parse("11111111-1111-1111-1111-111111111111");

    public static Product[] Products => new[]
    {
        new Product { Id = 1, Name = "Apple", Stock = 5, Rating = 4, Price = 1.5m, Discount = 0.5m, Weight = 0.2, Enabled = true, Status = Status.Active, Created = new DateTime(2024, 1, 1), Code = Code1, Category = new Category { Id = 1, Name = "Fruit" } },
        new Product { Id = 2, Name = "Pear, green", Stock = 10, Rating = null, Price = 2.5m, Discount = null, Weight = 0.3, Enabled = false, Status = Status.Draft, Created = new DateTime(2024, 6, 1) },
        new Product { Id = 3, Name = "Pineapple", Stock = 20, Rating = 5, Price = 15m, Discount = 1m, Weight = 1.5, Enabled = true, Status = Status.Active, Created = new DateTime(2025, 1, 1), Category = new Category { Id = 2, Name = "Exotic" } },
    };

    public static Dictionary<string, object> Body(string json) =>
        JsonSerializer.Deserialize<Dictionary<string, object>>(json);

    public static IParser Parser(Action<QueryCraftOptions> configure = null) =>
        Service<IParser>(configure);

    /// <summary>Unlike the library default, types without rules are open.</summary>
    public static T Service<T>(Action<QueryCraftOptions> configure = null) =>
        new ServiceCollection().RegisterQueryCraft(o =>
            {
                o.AllowUnconfiguredTypes = true;
                configure?.Invoke(o);
            })
            .BuildServiceProvider().CreateScope().ServiceProvider.GetRequiredService<T>();

    /// <summary>Ids of matching products, e.g. "1,3".</summary>
    public static string Match(string json, IParser parser = null) => Match(Body(json), parser);

    public static string Match(Dictionary<string, object> body, IParser parser = null)
    {
        var predicate = (parser ?? Parser()).Parse(body, typeof(Product)).GetPredicate<Product>();
        return string.Join(",", Products.AsQueryable().Where(predicate).Select(p => p.Id));
    }
}
