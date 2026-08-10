using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using PGMS.Application.Common.Interfaces;

namespace PGMS.Infrastructure.Services;

/// <summary>
/// Redis-backed distributed cache service.
/// Falls back gracefully — a cache miss returns null, never throws.
/// Serializes values as JSON for portability.
/// </summary>
public sealed class CacheService(
    IDistributedCache cache,
    ILogger<CacheService> logger) : ICacheService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public async Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default) where T : class
    {
        try
        {
            var bytes = await cache.GetAsync(key, cancellationToken);
            if (bytes is null) return null;
            return JsonSerializer.Deserialize<T>(bytes, JsonOptions);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Cache GET failed for key: {Key}", key);
            return null;
        }
    }

    public async Task SetAsync<T>(string key, T value, TimeSpan? expiry = null,
        CancellationToken cancellationToken = default) where T : class
    {
        try
        {
            var bytes = JsonSerializer.SerializeToUtf8Bytes(value, JsonOptions);
            var options = new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = expiry ?? TimeSpan.FromMinutes(5)
            };
            await cache.SetAsync(key, bytes, options, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Cache SET failed for key: {Key}", key);
        }
    }

    public async Task RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        try
        {
            await cache.RemoveAsync(key, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Cache REMOVE failed for key: {Key}", key);
        }
    }

    public async Task RemoveByPrefixAsync(string prefix, CancellationToken cancellationToken = default)
    {
        // NOTE: IDistributedCache does not natively support prefix-based removal.
        // This is a no-op placeholder. For production, use StackExchange.Redis directly
        // with SCAN + DEL pattern, or use the cache-aside pattern with tagged keys.
        logger.LogWarning("RemoveByPrefixAsync is not supported by the generic IDistributedCache. " +
                          "Implement using StackExchange.Redis for prefix-based eviction. Prefix: {Prefix}", prefix);
        await Task.CompletedTask;
    }
}
