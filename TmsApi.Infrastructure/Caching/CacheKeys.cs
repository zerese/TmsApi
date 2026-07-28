namespace TmsApi.Infrastructure.Caching;

public static class CacheKeys
{
    // Bump this version whenever DTO changes
    private const string SchemaVersion = "v2";

    public static string Course(string code) => $"{SchemaVersion}:course:{code}";
    public static string CoursesAll => $"{SchemaVersion}:courses:all";
    public const string CoursesTag = "courses";
}