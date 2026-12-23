# QueryCraft

Safe filtering, sorting and paging of `IQueryable<T>` (EF Core or in-memory) from JSON. The JSON can come from a UI, an API client or an **LLM**.

```json
{
  "filter": { "price": { "gte": 100 }, "or": [{ "name": { "contains": "phone" } }, { "category": { "eq": "Audio" } }] },
  "sort": [{ "field": "price", "desc": true }],
  "take": 10
}
```

- **You decide what is exposed.** Allow-list of fields and operators, limits on page size, conditions and lists.
- **No SQL from outside.** Requests become LINQ expressions, and EF Core sends the values as SQL parameters.
- **Ready for AI tools.** A JSON Schema is generated from your model and rules, and errors tell the model how to fix its call.
- **Extensible.** Add your own operators and type converters.

## Getting started

```bash
dotnet add package QueryCraft
```

```csharp
using QueryCraft.MVC;

builder.Services.RegisterQueryCraft(opt =>
{
    opt.For<Product>(f => f
        .Allow(p => p.Id)
        .Allow(p => p.Name)
        .Allow(p => p.Price, description: "Price in EUR")
        .Allow(p => p.Category.Name, name: "category"));
    opt.MaxTake = 100;
});
```

```csharp
using QueryCraft;
using QueryCraft.Interfaces;
using QueryCraft.Querying;

[HttpPost("search")]
public IActionResult Search(QueryRequest request, [FromServices] IQueryApplier applier)
{
    try
    {
        var total = applier.ApplyFilter(_dbContext.Products, request).Count();
        var items = applier.Apply(_dbContext.Products, request).ToList();
        return Ok(new { total, items });
    }
    catch (QueryCraftException ex)
    {
        return BadRequest(new { ex.Code, ex.Path, ex.Message });
    }
}
```

Every part of the request is optional. When paging, sort by a unique field last (such as `Id`), otherwise the database may repeat or skip rows between pages.

All operators with examples: [Operators.md](https://github.com/lordoleksiy/QueryCraft/blob/main/Operators.md). Sample app: [QueryCraft.SampleApp](https://github.com/lordoleksiy/QueryCraft.SampleApp).

## Use as an LLM tool

Instead of letting a model write SQL, let it fill in a request. `IQuerySchemaProvider` describes the allowed fields, operators and value types as JSON Schema, and `QueryRequest.FromJson` reads the answer strictly: an unknown property is an error, because ignoring it would return the wrong data.

With [Microsoft.Extensions.AI](https://learn.microsoft.com/dotnet/ai/microsoft-extensions-ai) a reusable tool looks like this:

```csharp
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
```

```csharp
// at startup, in RegisterQueryCraft: every property of the projection is meant for the model
opt.For<ProductInfo>(f => f.AllowAll());
opt.MaxTake = 50;

var tool = new QueryTool<ProductInfo>("search_products", "Finds products in the catalog.",
    () => db.Products
        .Where(p => p.TenantId == currentTenant)
        .Select(p => new ProductInfo { Id = p.Id, Name = p.Name, Price = p.Price, Category = p.Category.Name }),
    applier, schemas);
```

An error the model gets back:

```
filter.Stock.gt: Field 'Stock' doesn't exist. Available: Id, Name, Price, Category.
```

Recommendations:

- **Query a projection**, as above. It limits both what can be filtered and what is returned. The allow-list limits only filtering and sorting: applied to an entity, the query still returns all its columns.
- **Put tenant and permission checks into the source query.** The request can only narrow it down.
- **Set `MaxTake`, and return the total.** The limit is off by default. When it cuts a list off, only `total` tells the model that there are more items.
- **Do not turn on strict mode** (`strict: true`) for the tool. The schema is recursive (`and`, `or`, `not`), which strict modes may not accept. QueryCraft validates the call anyway.
- **Describe the fields** with `[Description]` or `Allow(..., description: ...)`; the text goes into the schema.

The same schema and `FromJson` work with an MCP server or any provider SDK that accepts a raw JSON Schema.

## Restricting requests

Types without rules expose nothing: a request that filters or sorts gets `Field '...' doesn't exist. Available: none.` List the allowed fields:

```csharp
opt.For<Product>(f => f
    .Allow(p => p.Name, operators: new[] { "eq", "startswith" }) // no "contains", which cannot use an index
    .Allow(p => p.Description, sort: false)
    .Allow(p => p.Category.Name, name: "category"));             // nested fields always need a rule
opt.For<ProductInfo>(f => f.AllowAll());                         // every top-level property, also ones added later
```

Use `AllowAll` only for types made for the client. On an entity with a field like `PasswordHash`, a client could guess the value with `startswith`. `opt.AllowUnconfiguredTypes = true` opens all types without rules this way.

| Option | Default | Limits |
|---|---|---|
| `MaxTake` | none | `take`; also the page size when a request has no `take` |
| `MaxConditions` | 100 | conditions in one filter |
| `MaxListItems` | 1000 | items in a list, such as for `in` |

Field names ignore case, unless two names differ only by case. Nested fields are meant for databases: in-memory queries throw `NullReferenceException` if a related object is null.

## Errors

Invalid requests throw `QueryCraftException` (an `ArgumentException`) with:

- `Code`: `InvalidFormat`, `UnknownField`, `UnknownOperator`, `InvalidValue` or `LimitExceeded`;
- `Path`: where the problem is, such as `filter.or[1].price.gt`;
- `Message`: the path and what to fix. A forbidden field looks the same as a missing one.

## Only a predicate

`IParser` turns a filter body into `Expression<Func<T, bool>>`:

```csharp
Expression<Func<Product, bool>> predicate = parser.Parse(body, typeof(Product)).GetPredicate<Product>();
```

## Custom operators and types

```csharp
public class MultipleOfOperator : FilterOperator
{
    public MultipleOfOperator(ParameterExpression type, string field, FilterValue value, ITypeConverter converter)
        : base(type, field, value, converter) { }

    public override Expression<Func<T, bool>> GetPredicate<T>() => Expression.Lambda<Func<T, bool>>(
        Expression.Equal(Expression.Modulo(Property, Value), Expression.Constant(0)), TypeExpression);
}
```

```csharp
opt.ConverterOperators["multipleof"] = typeof(MultipleOfOperator);
opt.ConverterTypes[typeof(Uri)] = text => new Uri(text);
```

A custom operator appears in the JSON Schema only for fields that list it in `Allow(..., operators: ...)`.

## Contributing

Issues and pull requests are welcome. Tests: `dotnet test tests/QueryCraft.Tests`.

## License

MIT
