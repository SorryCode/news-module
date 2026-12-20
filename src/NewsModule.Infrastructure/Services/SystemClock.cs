using NewsModule.Application.Abstractions;

namespace NewsModule.Infrastructure.Services;

/// <summary>Системний годинник із конвертацією між UTC і місцевим часом застосунку (за замовчуванням Europe/Kyiv).</summary>
public sealed class SystemClock : IClock
{
    private readonly TimeZoneInfo _zone;

    public SystemClock(string? timeZoneId)
    {
        _zone = Resolve(string.IsNullOrWhiteSpace(timeZoneId) ? "Europe/Kyiv" : timeZoneId);
    }

    public DateTime UtcNow => DateTime.UtcNow;

    public DateTime ToUtc(DateTime local)
    {
        var unspecified = DateTime.SpecifyKind(local, DateTimeKind.Unspecified);
        if (_zone.IsInvalidTime(unspecified))
        {
            unspecified = unspecified.AddHours(1);
        }

        return TimeZoneInfo.ConvertTimeToUtc(unspecified, _zone);
    }

    public DateTime ToLocal(DateTime utc) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), _zone);

    private static TimeZoneInfo Resolve(string id)
    {
        foreach (var candidate in new[] { id, "Europe/Kiev" })
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(candidate);
            }
            catch (TimeZoneNotFoundException)
            {
            }
            catch (InvalidTimeZoneException)
            {
            }
        }

        return TimeZoneInfo.Utc;
    }
}
