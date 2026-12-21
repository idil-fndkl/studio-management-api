using StudioManagement.Models;

namespace StudioManagement.Repositories;

// Veri okumak veya yazmak için hangi metotların kullanılacağını tanımlar.
// Servis aynı metotları çağırır; verinin bellekten mi veritabanından mı geldiğini bilmez.
public interface IStudioRepository
{
    // Salon, eğitmen ve ders türü
    IReadOnlyList<Room> GetRooms();
    Room AddRoom(string name);
    void UpdateRoom(Room room);
    void DeleteRoom(int id);
    IReadOnlyList<Trainer> GetTrainers();
    Trainer? GetTrainer(int id);
    Trainer AddTrainer(string name, decimal hourlyFee);
    void UpdateTrainer(Trainer trainer);
    void DeleteTrainer(int id);
    IReadOnlyList<LessonType> GetLessonTypes();
    LessonType AddLessonType(string name);
    void UpdateLessonType(LessonType lessonType);
    void DeleteLessonType(int id);

    // Silme kurallarında kullanılan bağlı kayıt sayıları
    int CountSessions(int? roomId = null, int? trainerId = null, int? lessonTypeId = null);
    int CountLessonTypeEnrollments(int lessonTypeId);

    // Ders programı
    // from/to: haftalık takvim gibi tarih aralığı sorguları için (ikisi de dahil).
    IReadOnlyList<Session> GetSessions(DateOnly? date = null, int? roomId = null, DateOnly? from = null, DateOnly? to = null);
    Session? GetSession(int id);
    Session AddSession(Session session);
    void UpdateSession(Session session);
    void DeleteSession(int id);

    // Üye–oturum kayıtları (belirli bir derse katılım)
    IReadOnlyList<SessionRegistration> GetSessionRegistrations(int? sessionId = null, int? memberId = null);
    void AddSessionRegistration(SessionRegistration registration);
    // Yalnızca bu üye–oturum eşleşmesini siler; üye ve oturum kayıtlarına dokunmaz.
    void RemoveSessionRegistration(int sessionId, int memberId);

    // Üye ve aylık aidat tutarı
    IReadOnlyList<Member> GetMembers();
    Member? GetMember(int id);
    Member AddMember(string name);
    void UpdateMemberName(int id, string name);
    void UpdateMonthlyFee(int id, decimal amount);
    // Üyeyi ve yalnızca bu üyeye ait kayıtları (ders seçimleri, oturum kayıtları, aidatlar) tek işlemde siler.
    Task DeleteMemberAsync(int id);

    // Üye ders kayıtları
    IReadOnlyList<Enrollment> GetEnrollments(int memberId);
    void ReplaceEnrollments(int memberId, IReadOnlyList<int> lessonTypeIds);

    // Aylık ödeme kayıtları
    MembershipDue? GetDue(int memberId, string period);
    void SaveDue(MembershipDue due);
    IReadOnlyList<MembershipDue> GetDues(int? memberId = null, bool? isPaid = null);
    void DeleteDue(int memberId, string period);

    // Raporlar: toplamlar veritabanında hesaplanır.
    // fromUtc dahil, toUtc hariç aralıkta ödenmiş aidatların toplamı.
    CollectionTotal GetCollectedTotal(DateTimeOffset fromUtc, DateTimeOffset toUtc);
    // period null ise tüm bekleyen aidatlar.
    CollectionTotal GetPendingTotal(string? period);
    IReadOnlyList<MonthlyCollection> GetMonthlyCollections(string fromPeriod, string toPeriod);
}
