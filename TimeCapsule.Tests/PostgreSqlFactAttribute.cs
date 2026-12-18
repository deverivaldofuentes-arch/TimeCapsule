namespace TimeCapsule.Tests;

public sealed class PostgreSqlFactAttribute : FactAttribute
{
    public PostgreSqlFactAttribute()
    {
        if (!string.Equals(
                Environment.GetEnvironmentVariable("TIMECAPSULE_POSTGRES_TESTS"),
                "1",
                StringComparison.Ordinal))
        {
            Skip = "Set TIMECAPSULE_POSTGRES_TESTS=1 to run tests against the isolated PostgreSQL database.";
        }
    }
}
