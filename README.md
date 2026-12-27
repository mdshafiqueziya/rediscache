# RedisCache

`Package.Redis.Caching` is a .NET library that provides a small asynchronous Redis cache service. Values are serialized to JSON and stored in Redis using StackExchange.Redis.

## Requirements

- .NET Standard 2.1-compatible application
- A reachable Redis server and its connection string

## Installation

```bash
dotnet add package Package.Redis.Caching --version 1.0.1
```

## Register the service

Register the cache with your application's dependency injection container, supplying a Redis connection string:

```csharp
using RedisCache.Extensions;

var builder = WebApplication.CreateBuilder(args);
var redisConnectionString = builder.Configuration.GetConnectionString("Redis");

builder.Services.AddRedisCache(redisConnectionString);
```

For example, a local Redis connection string is `localhost:6379`. In a deployed application, store the connection string in configuration or a secret store rather than hard-coding credentials.

## Use the cache

Inject `IRedisCacheService` into a service or controller:

```csharp
using RedisCache.Contracts;

public sealed class ProductService
{
    private readonly IRedisCacheService _cache;

    public ProductService(IRedisCacheService cache)
    {
        _cache = cache;
    }

    public async Task<Product> GetProductAsync(string productId)
    {
        var key = $"product:{productId}";
        var cachedProduct = await _cache.GetAsync<Product>(key);

        if (cachedProduct is not null)
            return cachedProduct;

        var product = await LoadProductAsync(productId);
        await _cache.CreateAsync(key, product, TTL: 60_000);
        return product;
    }

    private Task<Product> LoadProductAsync(string productId)
    {
        // Load the product from your data source.
        throw new NotImplementedException();
    }
}
```

`CreateAsync` accepts a key, a value of any JSON-serializable type, and an optional TTL in **milliseconds**. If the TTL is omitted (or left at its default value), the key has no expiration. It returns `true` when Redis stores the value.

`GetAsync<T>` deserializes the stored value to the requested type. It returns the type's default value when the key is missing; for reference types this is `null`.

`DeleteAsync` removes the key and returns `true` if Redis deleted it. It returns `false` when the key does not exist.

All three operations are asynchronous. The Redis connection is initialized when the cache service is created, so ensure the Redis server is reachable and the connection string is valid.

## Run tests

Run the xUnit test suite from the repository root:

```bash
dotnet test Src/RedisCache.sln
```

## License

See [LICENSE](LICENSE).
