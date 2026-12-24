namespace StudioManagement.DTOs;

// Raporlar ekranının API yanıtları. Tutarlar TRY'dir.
public record CollectionPeriodDto(DateOnly Start, DateOnly End, decimal Collected, int PaidCount);

public record MonthSummaryDto(string Period, DateOnly Start, DateOnly End, decimal Collected, int PaidCount,
    decimal Pending, int PendingCount);

public record CollectionSummaryDto(
    DateOnly Date,
    CollectionPeriodDto Week,
    MonthSummaryDto Month,
    decimal TotalPending,
    int TotalPendingCount,
    string Currency);

public record MonthlyCollectionDto(string Period, decimal Collected, int PaidCount, decimal Pending, int PendingCount);

public record PendingDueDto(int MemberId, string MemberName, string Period, decimal Amount);
