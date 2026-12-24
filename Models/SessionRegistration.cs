namespace StudioManagement.Models;

// Bir üyenin belirli bir oturuma (tarih + saat) kaydını temsil eder.
// Enrollment'tan farkı: Enrollment ders türü seçimidir, bu ise somut bir derse katılımdır.
public record SessionRegistration(
    int SessionId,
    int MemberId);
