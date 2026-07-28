using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Logging;
using TmsApi.Application.DTOs;
using TmsApi.Infrastructure.Caching;

namespace TmsApi.Infrastructure.Services;

public class CachedCourseService
{
    private readonly HybridCache _cache;
    private readonly ILogger<CachedCourseService> _logger;

    public CachedCourseService(HybridCache cache, ILogger<CachedCourseService> logger)
    {
        _cache = cache;
        _logger = logger;
    }

    public async Task<List<CourseDto>> GetAllCoursesAsync(CancellationToken ct)
    {
        var key = CacheKeys.CoursesAll;
        var dbHit = false;

        // Simplified version - use the correct overload
        var list = await _cache.GetOrCreateAsync(
            key,
            async (token) =>
            {
                dbHit = true;
                _logger.LogInformation("Cache MISS for {Key} - fetching from DB", key);
                
                // Simulate database call - replace with actual repository call
                await Task.Delay(100, token);
                return new List<CourseDto>();
            },
            new HybridCacheEntryOptions
            {
                Expiration = TimeSpan.FromMinutes(10),
                LocalCacheExpiration = TimeSpan.FromMinutes(2)
            },
            tags: [CacheKeys.CoursesTag],
            cancellationToken: ct
        );

        if (!dbHit)
            _logger.LogInformation("Cache HIT for {Key}", key);

        return list;
    }

    public async Task InvalidateCourseCacheAsync(CancellationToken ct)
    {
        _logger.LogInformation("Invalidating cache tag {Tag}", CacheKeys.CoursesTag);
        await _cache.RemoveByTagAsync(CacheKeys.CoursesTag, ct);
    }
}