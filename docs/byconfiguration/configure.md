---
title: Configure
---

# Configure

[← Back to ByConfiguration](index.md)

Registers the decorated settings class directly as `T` with the given [`Lifetime`](lifetime.md).
Servicefy generates assignments to known properties. It reads values at runtime without calling
`ConfigurationBinder.Get<T>()`, `Bind` or `Configure<T>(IConfiguration)`. There is no reflection
fallback or need to enable the framework configuration binding generator.

## Signature

```csharp
[Configure("Smtp", Lifetime.Singleton)]
public class SmtpOptions
{
    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 25;
}
```

| Parameter | Description |
|-----------|-------------|
| `sectionName` | The name of the configuration section to bind, e.g. `"Smtp"`. |
| `lifetime` | The desired registration [`Lifetime`](lifetime.md) for the bound type. |

```csharp
builder.Services.AddServicefy(builder.Configuration);
```

## Supported settings and migration

Use a concrete, non-generic class accessible to generated code, with a public parameterless
constructor. Public instance properties, including inherited ones, must have public `get` and `set`
accessors. Property names are the keys by default; `[ConfigurationKeyName("server-name")]` overrides
the key. A section name can include `:` to select a subtree.

- Supported: `string`, `bool`, `char`, signed and unsigned 8/16/32/64-bit integers, `float`, `double`,
  `decimal`, enums, `Guid`, `DateTime`, `DateTimeOffset`, `DateOnly`, `TimeOnly`, `TimeSpan` and
  nullable forms. Parsing uses invariant culture where applicable and ignores case for enums.
- Missing keys preserve property initializers. An empty string maps to `null` for nullable value
  types. An invalid scalar throws `InvalidOperationException` with the key path, not the input value.
- Nested objects, collections, public instance fields, indexers, `required`, `init` and read-only
  properties are unsupported. Unlike earlier reflection-based binding, these shapes produce a
  compile-time error. Move a nested settings object to its own `[Configure("Parent:Child", ...)]`
  class, or remove the attribute and register a custom, statically typed factory.

## Lifetime and reload behavior

### Scoped / Transient — reload-aware via `IOptionsMonitor<T>`

```csharp
[Configure("TenantSettings:Database", Lifetime.Transient)]
public class TenantDatabaseConfig
{
    public string ConnectionString { get; set; } = "";
}
```
```csharp
// Equivalent registration (simplified)
var section = configuration.GetSection("TenantSettings:Database");
services.AddSingleton<IOptionsChangeTokenSource<TenantDatabaseConfig>>(
    new ConfigurationChangeTokenSource<TenantDatabaseConfig>(section));
services.Configure<TenantDatabaseConfig>(options =>
{
    if (section["ConnectionString"] is string value)
        options.ConnectionString = value;
});
services.AddTransient(sp => sp.GetRequiredService<IOptionsMonitor<TenantDatabaseConfig>>().CurrentValue);
```

The monitor caches its current instance until a configuration reload. Transient resolution reads
that instance on every request; it does not create a fresh copy each time. Scoped resolution keeps
the instance first resolved in that scope. After reload, new scopes see the new settings. A missing
section leaves the settings at their defaults. The provider must support change notifications.

### Singleton — bound once

The generated factory constructs the object and assigns its properties **on first resolution**.
A missing section throws `InvalidOperationException` at that point. The same object is returned
after configuration reloads; a singleton does not use the options monitor.

## Dependencies

Singletons require `Microsoft.Extensions.Configuration.Abstractions`. For change notifications add
[`Microsoft.Extensions.Options.ConfigurationExtensions`](https://www.nuget.org/packages/Microsoft.Extensions.Options.ConfigurationExtensions)
for scoped or transient settings. ASP.NET Core and generic-host applications commonly include it.

## Diagnostics

- [`SVCFY005`](../diagnostics.md#svcfy005) — `sectionName` or `lifetime` is omitted.
- [`SVCFY006`](../diagnostics.md#svcfy006) — the class has no public parameterless constructor.
- [`SVCFY018`](../diagnostics.md#svcfy018) — the settings type or a member is unsupported.

## See also

- [Lifetime](lifetime.md)
- [Diagnostics](../diagnostics.md)
