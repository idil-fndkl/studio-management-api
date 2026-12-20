namespace StudioManagement.Services;

// Sunucunun konumu değişse bile “bugün” hesabı İstanbul saatine göre yapılır.
public class StudioClock
{
    private readonly TimeZoneInfo timeZone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");

    public TimeZoneInfo TimeZone => timeZone;
    // Ödeme anı gibi zaman damgaları UTC saklanır; gün/hafta hesabı İstanbul saatine çevrilerek yapılır.
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;

    public DateOnly Today => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, timeZone));
}
