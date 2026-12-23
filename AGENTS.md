# QueryCraft

Turns a JSON filter body (`Dictionary<string, object>`) into `Expression<Func<T,bool>>` for LINQ/EF.
.NET library, netstandard2.1, NuGet package. The csproj version is only a default: releases take it from the tag.

## Commands
- Build: `dotnet build` at repo root. Do not add a solution file there: the bare command (also used in CI) would become ambiguous.
- Tests: `dotnet test tests/QueryCraft.Tests` (xunit, net8.0, includes EF Core SQLite translation). CI runs them on pull requests, pushes to main and releases.
- Release: push tag `X.Y.Z`. `.github/workflows/main.yml` packs and pushes to GitHub Packages and nuget.org.
- Deps: System.Text.Json, Microsoft.Extensions.DependencyInjection.Abstractions.
- Sample app: separate repo, github.com/lordoleksiy/QueryCraft.SampleApp.

## Map
- `Filtering/`: `FilterNode` tree (`AndNode`, `OrNode`, `NotNode`, `ConditionNode`) and `FilterValue` (null, scalar text or list). Knows nothing about JSON or LINQ.
- `Parsing/JsonFilterParser.cs`: JSON body to `FilterNode`.
- `Parsing/LinqFilterBuilder.cs`: `FilterNode` to `IOperator` tree.
- `Parsing/BodyParser.cs`: `IParser` entry point; chains the two above.
- `Querying/`: `QueryRequest` (filter, sort, skip, take) and `QueryApplier` (`IQueryApplier`), which applies it to `IQueryable<T>`.
- `Schema/QuerySchemaProvider.cs`: `IQuerySchemaProvider`, JSON Schema of a `QueryRequest` for LLM tools.
- `QueryCraftException.cs`: the error type, with `Code` and `Path`.
- `Operators/`: `IOperator`, `BaseOperator` (holds ParameterExpression), `FilterOperator` (Property = MemberExpression, Value = typed constant), `ComparisonOperator` (eq, ne, gt, gte, lt, lte), `PropertyPath` ("A.B" to a member expression), `StringFilterOperator` (startswith, endswith, contains), `ValueExpression` (makes EF Core parameterize a value).
- `Operators/Filter/`: eq, ne, gt, lt, gte, lte, in, nin, startswith, endswith, between, isnull, contains.
- `Operators/Logical/`: And, Or, Not, True.
- `Convertors/OperatorConverter.cs`: op-name to factory dictionary. Names are lowercased, spaces removed.
- `Convertors/TypeConverter.cs`: `FilterValue` to typed value, culture-invariant. Namespace `QueryCraft.TypeConversations` (does not match folder).
- `Extensions/TypeExtensions.cs`: IsComparable, TryGetDictionary, TryGetListofDictionaries.
- `MVC/DependencyRegistrar.cs`: `services.RegisterQueryCraft(opt => ...)`.
- `MVC/QueryCraftOptions.cs`: ConverterTypes (Type to Func<string,object>), ConverterOperators (name to FilterOperator subclass), field allow-list `For<T>`, AllowUnconfiguredTypes (off by default; tests turn it on in `TestData.Service`), MaxTake, MaxConditions, MaxListItems. `MVC/FieldRules.cs`: the allow-list; a rule maps the name used in requests to a property path.
- `README.md`: usage. `Operators.md`: JSON example per operator.

## Request flow
1. `IParser.Parse(dict, typeof(T))`, then `op.GetPredicate<T>()`.
2. JsonFilterParser: `and`/`or` take a list or an object, `not` an object, any other key is a property name with `{ "<op>": value }`.
3. Several keys in one object = AND, everywhere except the object form of `or`. Empty body = empty `AndNode` = TrueOperator.
4. LinqFilterBuilder checks that the property exists and is allowed (`QueryCraftOptions.GetFilterField`); OperatorConverter creates the operator, which converts the value to the property type.
5. Invalid requests throw `QueryCraftException` (an `ArgumentException`). LinqFilterBuilder adds the path and wraps `ArgumentException` from operators, so operators validate in the constructor and do not name the field: the client may know it by another name.

## How to extend (new filter operator)
1. Add class in `Operators/Filter/` deriving `FilterOperator`. Ctor: `(ParameterExpression, string fieldName, FilterValue value, ITypeConverter)`.
2. Register its name in the OperatorConverter dictionary.
3. Add it to `GetDefaultOperators` and `GetOperandSchema` in `QuerySchemaProvider`, and a case to `SchemaTests.Schema_and_parser_agree`.
4. Add a JSON example to `Operators.md` and a case to `FilterTests`.

New input format: produce a `FilterNode` tree and pass it to `LinqFilterBuilder`.

## Conventions
- JSON operator names: lowercase, no spaces.
- Convert values through TypeConverter, not directly. Put them into expressions with `ValueExpression.Create`, not `Expression.Constant`.
- Use `FilterOperator.Compare` for comparisons: it reports unsupported types as `ArgumentException`.
- Look fields up through `QueryCraftOptions`, never by reflection on a name from the request.
- `QueryTool` in README.md is a copy of the one in `AiToolTests`; change both.

## Known issues
1. `Apply` does not report that `MaxTake` cut the result off; callers count `ApplyFilter`.
2. JSON is the only input format.
3. No filtering by collections (any/all).
4. Nested fields throw NullReferenceException in memory when a related object is null.
