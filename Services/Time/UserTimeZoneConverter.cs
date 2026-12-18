namespace TimeCapsule.Services.Time;

public static class UserTimeZoneConverter
{
    public static bool TryToUtc(DateTime localDateTime, string timeZoneId, out DateTimeOffset utcDateTime)
    {
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        var unspecified = DateTime.SpecifyKind(localDateTime, DateTimeKind.Unspecified);
        if (timeZone.IsInvalidTime(unspecified) || timeZone.IsAmbiguousTime(unspecified))
        {
            utcDateTime = default;
            return false;
        }

        utcDateTime = new DateTimeOffset(
            TimeZoneInfo.ConvertTimeToUtc(unspecified, timeZone),
            TimeSpan.Zero);
        return true;
    }

    public static DateTimeOffset ToLocal(DateTimeOffset utcDateTime, string timeZoneId) =>
        TimeZoneInfo.ConvertTime(utcDateTime, TimeZoneInfo.FindSystemTimeZoneById(timeZoneId));
}
