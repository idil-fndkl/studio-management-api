namespace StudioManagement.Models;

// Üyenin belirli bir aya ait ödeme tutarını ve ödeme durumunu temsil eder.
// PaidAt: ödemenin alındığı an (UTC). Haftalık/aylık tahsilat raporu bu tarihe göre hesaplanır.
public record MembershipDue(
    int MemberId,
    string Period,
    decimal Amount,
    bool IsPaid,
    DateTimeOffset? PaidAt = null);
