# QueryCraft Operators

QueryCraft supports a variety of operators that enable flexible and expressive filtering when constructing API requests. Here is a breakdown of supported operators along with examples of their usage:

Rules:

- The request body is the filter itself, without a wrapper object. An empty body matches everything.
- Operator names ignore case and spaces: `isNull`, `isnull` and `is null` are the same.
- Several conditions in one object are joined with AND: `{ "field1": { "gt": 1, "lt": 5 } }`. The exception is `or` given an object, `{ "or": { ... } }`, which joins its fields with OR.
- `eq` and `ne` accept `null` for nullable fields.
- Numbers and dates do not depend on the server culture: use `1.5` and ISO 8601 dates.
- Field names ignore case. A field of a related object is written with a dot, `"Category.Name"`, and must be allowed on the server first.
- Invalid filters throw `QueryCraftException`, which is an `ArgumentException`.

## Equality (Eq)

```json
{
  "field1": {
    "eq": "value1"
  }
}
```

## Inequality (Ne)

```json
{
  "field2": {
    "ne": "value2"
  }
}
```

## Greater Than (Gt)

```json
{
  "field3": {
    "gt": 10
  }
}
```

## Less Than (Lt)

```json
{
  "field4": {
    "lt": 20
  }
}
```

## Greater Than or Equal To (Gte)

```json
{
  "field5": {
    "gte": 100
  }
}
```

## Less Than or Equal To (Lte)

```json
{
  "field6": {
    "lte": 200
  }
}
```

## In (In)

```json
{
  "field7": {
    "in": ["value3", "value4", "value5"]
  }
}
```

## Not In (Nin)

```json
{
  "field8": {
    "nin": ["value6", "value7"]
  }
}
```

## Starts With (StartsWith)

```json
{
  "field11": {
    "startsWith": "abc"
  }
}
```

## Ends With (EndsWith)

```json
{
  "field12": {
    "endsWith": "xyz"
  }
}
```

## Contains (Contains)

```json
{
  "field14": {
    "contains": "abc"
  }
}
```

## Between (Between)

```json
{
  "field13": {
    "between": [10, 20]
  }
}
```

## Is Null (IsNull)

```json
{
  "field15": {
    "isNull": true
  }
}
```

## Logical AND (And)

```json
{
  "and": [
    {
      "field1": {
        "eq": "value1"
      }
    },
    {
      "field2": {
        "gt": 10
      }
    }
  ]
}
```

## Logical OR (Or)

```json
{
  "or": [
    {
      "field3": {
        "lt": 5
      }
    },
    {
      "field4": {
        "gte": 100
      }
    }
  ]
}
```

## Logical NOT (Not)

```json
{
  "not": {
    "field5": {
      "eq": "value2"
    }
  }
}
```

These operators provide powerful capabilities for constructing dynamic and sophisticated queries in your API requests using the QueryCraft library.

# Examples of right request bodies:

1. Using the logical AND operator:

```json
{
  "and": [
    {
      "field1": {
        "between": [10, 100]
      }
    },
    {
      "field2": {
        "eq": "Vendor"
      }
    },
    {
      "field3": {
        "is null": true
      }
    }
  ]
}
```

2. Using the logical OR operator with nested AND conditions:

```json
{
  "or": [
    {
      "and": [
        {
          "field4": {
            "is null": true
          }
        },
        {
          "field1": {
            "lt": 10
          }
        }
      ]
    },
    {
      "and": [
        {
          "field5": {
            "startswith": "O"
          }
        },
        {
          "field5": {
            "endswith": "l"
          }
        },
        {
          "field1": {
            "gt": 100
          }
        }
      ]
    }
  ]
}
```

3. Multiple conditions with various operators:

```json
{
  "field6": {
    "gt": "2021-01-01T00:00:00"
  },
  "field1": {
    "between": [100, 500]
  },
  "field2": {
    "eq": "Vendor"
  },
  "field3": {
    "is null": false
  },
  "field7": {
    "lt": "2025-01-01T00:00:00"
  }
}
```

4. Hybrid structure with both OR and nested AND conditions:

```json
{
  "or": [
    {
      "and": {
        "field6": {
          "gt": "2021-01-01T00:00:00"
        },
        "field1": {
          "between": [100, 500]
        },
        "field2": {
          "eq": "Vendor"
        },
        "field3": {
          "is null": false
        },
        "field7": {
          "lt": "2025-01-01T00:00:00"
        }
      }
    },
    {
      "and": [
        {
          "field5": {
            "startswith": "O"
          }
        },
        {
          "field5": {
            "endswith": "l"
          }
        },
        {
          "field1": {
            "gt": 100
          }
        }
      ]
    }
  ]
}
```

These examples now use generic field names (field1, field2, etc.) for better readability.

