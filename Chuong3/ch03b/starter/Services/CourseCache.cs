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

    // TODO(ch3b-T2): cache the list in IDistributedCache (Redis).
    //   1. term = Uri.EscapeDataString((search ?? "").Trim().ToLowerInvariant()); if it is longer than 100 characters, skip the cache.
    //   2. version = await _distributed.GetStringAsync(VersionKey) ?? "0"; key = $"courses:list:v{version}:{term}:{page}:{size}".
    //   3. GetStringAsync(key): on a hit, JsonSerializer.Deserialize<List<CourseDetailDto>> and return it (no SQL).
    //   4. on a miss call load() and SetStringAsync(key, JsonSerializer.Serialize(list), TTL 2 minutes absolute).
    //   5. a Redis outage must not take the API down: wrap the cache calls in try/catch, log a warning, fall back to load().
    public Task<IReadOnlyList<CourseDetailDto>> GetOrLoadListAsync(
        string? search, int page, int size, Func<Task<IReadOnlyList<CourseDetailDto>>> load)
        => load();

    // TODO(ch3b-T2): invalidation. Write a new random version (Guid.NewGuid().ToString("N")) to VersionKey with an
    //   absolute expiry of 1 day. Every list key built from the old version is never read again. Catch and log
    //   exceptions here too: a failed invalidation must not turn a successful write into a 500.
    public Task InvalidateListsAsync()
        => Task.CompletedTask;
}
