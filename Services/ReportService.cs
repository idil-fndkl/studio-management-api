using System.ComponentModel.DataAnnotations;
using System.Globalization;
using StudioManagement.DTOs;
using StudioManagement.Models;
using StudioManagement.Repositories;

namespace StudioManagement.Services;

// Tahsilat raporlarını gerçek aidat kayıtlarından hesaplar.
// Tahsilat = ödenmiş aidatlar (ödeme tarihine göre). Bekleyen = ödenmemiş aidatlar (döneme göre).
// Örnek: biri ödenmiş biri bekleyen iki adet 1.000 TL aidat → tahsilat 1.000 TL, bekleyen 1.000 TL.
// Performans: toplamlar repository'de SQL SUM/COUNT ile hesaplanır; kayıtlar API belleğine çekilmez.
public class ReportService(IStudioRepository repository, StudioClock clock)
{
    public CollectionSummaryDto GetSummary(DateOnly? date)
    {
        var day = date ?? clock.Today;

        // Hafta pazartesi başlar, pazar biter (İstanbul saatiyle).
        var weekStart = day.AddDays(-(((int)day.DayOfWeek + 6) % 7));
        var weekEnd = weekStart.AddDays(6);
        var week = repository.GetCollectedTotal(ToUtc(weekStart), ToUtc(weekEnd.AddDays(1)));

        var monthStart = new DateOnly(day.Year, day.Month, 1);
        var monthEnd = monthStart.AddMonths(1).AddDays(-1);
        var period = monthStart.ToString("yyyy-MM", CultureInfo.InvariantCulture);
        var month = repository.GetCollectedTotal(ToUtc(monthStart), ToUtc(monthEnd.AddDays(1)));
        var monthPending = repository.GetPendingTotal(period);
        var totalPending = repository.GetPendingTotal(null);

        return new CollectionSummaryDto(day,
            new CollectionPeriodDto(weekStart, weekEnd, week.Amount, week.Count),
            new MonthSummaryDto(period, monthStart, monthEnd, month.Amount, month.Count, monthPending.Amount, monthPending.Count),
            totalPending.Amount, totalPending.Count, "TRY");
    }

    // Son N ayın tahsilat ve bekleyen toplamları (en eski ay önce). Veri olmayan ay 0 olarak döner.
    public IReadOnlyList<MonthlyCollectionDto> GetMonthly(DateOnly? date, int months)
    {
        if (months is < 1 or > 24) throw new ValidationException("Ay sayısı 1 ile 24 arasında olmalıdır.");
        var last = new DateOnly((date ?? clock.Today).Year, (date ?? clock.Today).Month, 1);
        var first = last.AddMonths(-(months - 1));
        var rows = repository.GetMonthlyCollections(first.ToString("yyyy-MM", CultureInfo.InvariantCulture),
            last.ToString("yyyy-MM", CultureInfo.InvariantCulture)).ToDictionary(x => x.Period);
        return Enumerable.Range(0, months).Select(i =>
        {
            var period = first.AddMonths(i).ToString("yyyy-MM", CultureInfo.InvariantCulture);
            var row = rows.GetValueOrDefault(period) ?? new MonthlyCollection(period, 0, 0, 0, 0);
            return new MonthlyCollectionDto(period, row.Collected, row.PaidCount, row.Pending, row.PendingCount);
        }).ToArray();
    }

    // Takip listesi: ödenmemiş tüm aidatlar, en eski dönem önce.
    public IReadOnlyList<PendingDueDto> GetPendingDues()
    {
        var names = repository.GetMembers().ToDictionary(x => x.Id, x => x.Name);
        return repository.GetDues(isPaid: false)
            .OrderBy(x => x.Period).ThenBy(x => x.MemberId)
            .Select(x => new PendingDueDto(x.MemberId, names.GetValueOrDefault(x.MemberId, $"#{x.MemberId}"), x.Period, x.Amount))
            .ToArray();
    }

    // İstanbul'daki gün başlangıcını UTC zamana çevirir (ödeme tarihleri UTC saklanır).
    private DateTimeOffset ToUtc(DateOnly localDay) =>
        new(TimeZoneInfo.ConvertTimeToUtc(localDay.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified), clock.TimeZone), TimeSpan.Zero);
}
