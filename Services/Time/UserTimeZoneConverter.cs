namespace TimeCapsule.Services.Time;

/// <summary>
/// Convierte horarios locales y UTC usando identificadores de zona horaria compatibles con TimeZoneInfo.
/// </summary>
public static class UserTimeZoneConverter
{
    /// <summary>
    /// Convierte una hora local con su zona horaria a UTC cuando el identificador es válido.
    /// </summary>
    /// <param name="localDateTime">Entrada utilizada por TryToUtc.</param>
    /// <param name="timeZoneId">Entrada utilizada por TryToUtc.</param>
    /// <param name="utcDateTime">Entrada utilizada por TryToUtc.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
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

    /// <summary>
    /// Convierte una hora UTC a la zona horaria del usuario indicada.
    /// </summary>
    /// <param name="utcDateTime">Entrada utilizada por ToLocal.</param>
    /// <param name="timeZoneId">Entrada utilizada por ToLocal.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public static DateTimeOffset ToLocal(DateTimeOffset utcDateTime, string timeZoneId) =>
        TimeZoneInfo.ConvertTime(utcDateTime, TimeZoneInfo.FindSystemTimeZoneById(timeZoneId));
}
