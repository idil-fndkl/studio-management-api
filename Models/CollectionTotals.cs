namespace StudioManagement.Models;

// Rapor sorgularının sonuçları: toplamlar veritabanında SUM/COUNT ile hesaplanır.
public record CollectionTotal(decimal Amount, int Count);

// Bir aya ait tahsilat (ödeme tarihine göre) ve bekleyen aidat (döneme göre) toplamı.
public record MonthlyCollection(string Period, decimal Collected, int PaidCount, decimal Pending, int PendingCount);
