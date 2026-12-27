using Microsoft.Extensions.DependencyInjection;
using Moq;
using RedisCache.Contracts;
using RedisCache.Extensions;
using Xunit;

namespace RedisCache.Tests;

public class RedisCacheRegistrationTests
{
    [Fact]
    public void AddRedisCache_RegistersScopedServices()
    {
        var services = new ServiceCollection();

        services.AddRedisCache("localhost:6379");

        Assert.Equal(
            ServiceLifetime.Scoped,
            services.Single(descriptor => descriptor.ServiceType == typeof(IRedisInit)).Lifetime);
        Assert.Equal(
            ServiceLifetime.Scoped,
            services.Single(descriptor => descriptor.ServiceType == typeof(IRedisCacheService)).Lifetime);

        var initDescriptor = services.Single(descriptor => descriptor.ServiceType == typeof(IRedisInit));
        var redisInit = initDescriptor.ImplementationFactory!(Mock.Of<IServiceProvider>());
        Assert.IsAssignableFrom<IRedisInit>(redisInit);
    }

    [Fact]
    public void AddRedisCache_WithBlankConnectionString_ThrowsWhenRedisInitIsResolved()
    {
        var services = new ServiceCollection();
        services.AddRedisCache(" ");

        var initDescriptor = services.Single(descriptor => descriptor.ServiceType == typeof(IRedisInit));

        Assert.Throws<ArgumentNullException>(() =>
            initDescriptor.ImplementationFactory!(Mock.Of<IServiceProvider>()));
    }

    [Fact]
    public void RedisInit_WhenConnectionFails_ThrowsRedisConnectionFailure()
    {
        var services = new ServiceCollection();
        services.AddRedisCache("127.0.0.1:1,connectTimeout=250,abortConnect=true");

        var initDescriptor = services.Single(descriptor => descriptor.ServiceType == typeof(IRedisInit));
        var redisInit = (IRedisInit)initDescriptor.ImplementationFactory!(Mock.Of<IServiceProvider>());

        var exception = Assert.Throws<Exception>(() => redisInit.Init());

        Assert.Equal(
            "Redis Connection Failure. Kindly check whether redis server is alive",
            exception.Message);
    }
}
