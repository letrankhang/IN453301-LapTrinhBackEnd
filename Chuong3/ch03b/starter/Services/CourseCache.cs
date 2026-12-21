using System.Text.Json;
using EduHub.Api.Dtos;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;

namespace EduHub.Api.Services;

/// <summary>
/// Cache for course reads (see ICourseCache). CourseService and RegistrationService call these methods
/// around their reads and after their writes.
/// </summary>
public sealed class CourseCache : ICourseCache
{
    // Lists are cached under "courses:list:v<version>:<search>:<page>:<size>"; changing the version in Redis abandons
    // all old lists at once (they expire by TTL). This is how many keys are invalidated without scanning for them.
    private const string VersionKey = "courses:list:version";
    private const int MaxTermLength = 100;

    private readonly IMemoryCache _memory;
    private readonly IDistributedCache _distributed;
    private readonly ILogger<CourseCache> _logger;

    public CourseCache(IMemoryCache memory, IDistributedCache distributed, ILogger<CourseCache> logger)
    {
        _memory = memory;
        _distributed = distributed;
        _logger = logger;
    }

    private static string DetailKey(int id) => $"course:{id}";

    // ---- ch3b-T1: IMemoryCache, cache-aside ----

    public async Task<CourseDetailDto?> GetOrLoadDetailAsync(int id, Func<Task<CourseDetailDto?>> load)
    {
        var key = DetailKey(id);
        if (_memory.TryGetValue(key, out CourseDetailDto? cached))
            return cached;

        var dto = await load();
        if (dto is not null)   // "not found" is never cached: the course may be created a second later
            _memory.Set(key, dto, new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5),
                SlidingExpiration = TimeSpan.FromMinutes(1),
            });
        return dto;
    }

    public void RemoveDetail(int id) => _memory.Remove(DetailKey(id));

    // ---- ch3b-T2: IDistributedCache (Redis), cache-aside with a version key ----

    public async Task<IReadOnlyList<CourseDetailDto>> GetOrLoadListAsync(
        string? search, int page, int size, Func<Task<IReadOnlyList<CourseDetailDto>>> load)
    {
        var term = Uri.EscapeDataString((search ?? "").Trim().ToLowerInvariant());
        if (term.Length > MaxTermLength)
            return await load();

        string key;
        try
        {
            var version = await _distributed.GetStringAsync(VersionKey) ?? "0";
            key = $"courses:list:v{version}:{term}:{page}:{size}";
            var json = await _distributed.GetStringAsync(key);
            if (json is not null && JsonSerializer.Deserialize<List<CourseDetailDto>>(json) is { } cached)
                return cached;
        }
        catch (Exception ex)
        {
            // A Redis outage must not take the API down.
            _logger.LogWarning(ex, "Cannot read the course list from the cache; using the database");
            return await load();
        }

        var list = await load();   // outside the try blocks: a database error is not a cache error
        try
        {
            await _distributed.SetStringAsync(key, JsonSerializer.Serialize(list), new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(2),
            });
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Cannot store the course list in the cache");
        }
        return list;
    }

    public async Task InvalidateListsAsync()
    {
        try
        {
            await _distributed.SetStringAsync(VersionKey, Guid.NewGuid().ToString("N"), new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromDays(1),
            });
        }
        catch (Exception ex)
        {
            // The write already succeeded; stale lists disappear by TTL.
            _logger.LogWarning(ex, "Cannot invalidate the cached course lists");
        }
    }
}
