using Moq;
using RedisCache.Contracts;
using RedisCache.Services;
using StackExchange.Redis;
using Xunit;

namespace RedisCache.Tests;

public class RedisCacheServiceTests
{
    private readonly Mock<IDatabase> _database = new();
    private readonly RedisCacheService _service;

    public RedisCacheServiceTests()
    {
        var redisInit = new Mock<IRedisInit>();
        redisInit.Setup(init => init.Init()).Returns(_database.Object);
        _service = new RedisCacheService(redisInit.Object);
    }

    [Fact]
    public async Task CreateAsync_WithoutTtl_StoresValueWithoutExpiration()
    {
        _database
            .Setup(database => database.StringSetAsync(
                "item:1",
                It.IsAny<RedisValue>(),
                null,
                false,
                When.Always,
                CommandFlags.None))
            .ReturnsAsync(true);

        var result = await _service.CreateAsync("item:1", "value");

        Assert.True(result);
        _database.Verify(database => database.StringSetAsync(
            "item:1",
            "\"value\"",
            null,
            false,
            When.Always,
            CommandFlags.None), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_WithTtl_UsesMillisecondsAsExpiration()
    {
        _database
            .Setup(database => database.StringSetAsync(
                "item:1",
                It.IsAny<RedisValue>(),
                TimeSpan.FromMilliseconds(5000),
                false,
                When.Always,
                CommandFlags.None))
            .ReturnsAsync(true);

        var result = await _service.CreateAsync("item:1", "value", TTL: 5000);

        Assert.True(result);
        _database.Verify(database => database.StringSetAsync(
            "item:1",
            It.IsAny<RedisValue>(),
            TimeSpan.FromMilliseconds(5000),
            false,
            When.Always,
            CommandFlags.None), Times.Once);
    }

    [Fact]
    public async Task GetAsync_WhenKeyExists_DeserializesStoredValue()
    {
        _database.Setup(database => database.KeyExists("item:1", CommandFlags.None))
            .Returns(true);
        _database.Setup(database => database.StringGetAsync("item:1", CommandFlags.None))
            .ReturnsAsync("{\"name\":\"widget\"}");

        var result = await _service.GetAsync<Dictionary<string, string>>("item:1");

        Assert.Equal("widget", result["name"]);
    }

    [Fact]
    public async Task GetAsync_WhenKeyDoesNotExist_ReturnsDefault()
    {
        _database.Setup(database => database.KeyExists("missing", CommandFlags.None))
            .Returns(false);

        var result = await _service.GetAsync<string>("missing");

        Assert.Null(result);
        _database.Verify(database => database.StringGetAsync(
            It.IsAny<RedisKey>(),
            It.IsAny<CommandFlags>()), Times.Never);
    }

    [Fact]
    public async Task GetAsync_WhenStoredValueIsNull_ReturnsDefault()
    {
        _database.Setup(database => database.KeyExists("empty", CommandFlags.None))
            .Returns(true);
        _database.Setup(database => database.StringGetAsync("empty", CommandFlags.None))
            .ReturnsAsync(RedisValue.Null);

        var result = await _service.GetAsync<string>("empty");

        Assert.Null(result);
    }

    [Fact]
    public async Task DeleteAsync_WhenKeyExists_DeletesAndReturnsTrue()
    {
        _database.Setup(database => database.KeyExists("item:1", CommandFlags.None))
            .Returns(true);
        _database.Setup(database => database.KeyDeleteAsync("item:1", CommandFlags.None))
            .ReturnsAsync(true);

        var result = await _service.DeleteAsync("item:1");

        Assert.True(result);
    }

    [Fact]
    public async Task DeleteAsync_WhenKeyDoesNotExist_ReturnsFalseWithoutDeleting()
    {
        _database.Setup(database => database.KeyExists("missing", CommandFlags.None))
            .Returns(false);

        var result = await _service.DeleteAsync("missing");

        Assert.False(result);
        _database.Verify(database => database.KeyDeleteAsync(
            It.IsAny<RedisKey>(),
            It.IsAny<CommandFlags>()), Times.Never);
    }
}
