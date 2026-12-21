using System.Globalization;
using StudioManagement.Models;
using StudioManagement.Services;

namespace StudioManagement.Repositories;

// Veritabanı olmadan çalışabilmek için örnek kayıtları uygulama belleğinde tutar.
public class MockStudioRepository : IStudioRepository
{
    private readonly object gate = new();
    private readonly List<Room> rooms = [new(1, "Salon 1"), new(2, "Salon 2"), new(3, "Salon 3")];
    private readonly List<Trainer> trainers = [new(1, "Ece", 600), new(2, "Deniz", 550), new(3, "Ada", 650), new(4, "Can", 500)];
    private readonly List<LessonType> lessonTypes = [new(1, "Reformer"), new(2, "Mat Pilates"), new(3, "Yoga")];
    private readonly List<Member> members = Enumerable.Range(1, 12)
        .Select(id => new Member(id, $"Örnek Üye {id:00}", 1800)).ToList();
    private readonly List<Enrollment> enrollments = Enumerable.Range(1, 12)
        .Select(id => new Enrollment(id, (id - 1) % 3 + 1)).ToList();
    private readonly List<Session> sessions;
    private readonly List<MembershipDue> dues;
    private readonly List<SessionRegistration> registrations = [new(1, 1), new(1, 2), new(2, 3), new(3, 4)];
    private int nextSessionId = 5;
    private int nextRoomId = 4;
    private int nextTrainerId = 5;
    private int nextLessonTypeId = 4;
    private int nextMemberId = 13;
    private readonly StudioClock clock;
    private readonly bool dailyDemoDates;
    private readonly DateOnly seedDate;

    public MockStudioRepository(StudioClock clock, bool dailyDemoDates = false)
    {
        this.clock = clock;
        this.dailyDemoDates = dailyDemoDates;
        var today = clock.Today;
        seedDate = today;
        sessions = [
            new(1, today, new TimeOnly(17, 0), 1, 1, 1),
            new(2, today, new TimeOnly(18, 0), 2, 2, 2),
            new(3, today.AddDays(1), new TimeOnly(10, 0), 3, 3, 3),
            new(4, today.AddDays(-1), new TimeOnly(16, 0), 1, 1, 4)
        ];
        var period = today.ToString("yyyy-MM", CultureInfo.InvariantCulture);
        var previous = today.AddMonths(-1).ToString("yyyy-MM", CultureInfo.InvariantCulture);
        var now = clock.UtcNow;
        // Rapor ekranında anlamlı sonuç görünsün diye ödenmiş ve bekleyen örnek aidatlar.
        dues = [new(1, period, 1800, true, now), new(2, period, 1800, false)];
        dues.AddRange(Enumerable.Range(3, 6).Select(id => new MembershipDue(id, previous, 1800, true, now.AddDays(-25 - id))));
        dues.AddRange(Enumerable.Range(3, 3).Select(id => new MembershipDue(id, period, 1800, true, now.AddDays(3 - id))));
        dues.AddRange(Enumerable.Range(6, 2).Select(id => new MembershipDue(id, period, 1800, false)));
    }

    // Kopya listeler ve değiştirilemez record'lar, verinin dışarıdan değiştirilmesini önler.

    // Salon, eğitmen ve ders türü
    public IReadOnlyList<Room> GetRooms() { lock (gate) return rooms.ToArray(); }
    public Room AddRoom(string name) { lock (gate) { var room = new Room(nextRoomId++, name); rooms.Add(room); return room; } }
    public void UpdateRoom(Room room) { lock (gate) rooms[IndexOf(rooms, x => x.Id == room.Id)] = room; }
    public void DeleteRoom(int id) { lock (gate) rooms.RemoveAt(IndexOf(rooms, x => x.Id == id)); }

    public IReadOnlyList<LessonType> GetLessonTypes() { lock (gate) return lessonTypes.ToArray(); }
    public LessonType AddLessonType(string name)
    {
        lock (gate) { var lessonType = new LessonType(nextLessonTypeId++, name); lessonTypes.Add(lessonType); return lessonType; }
    }
    public void UpdateLessonType(LessonType lessonType) { lock (gate) lessonTypes[IndexOf(lessonTypes, x => x.Id == lessonType.Id)] = lessonType; }
    public void DeleteLessonType(int id) { lock (gate) lessonTypes.RemoveAt(IndexOf(lessonTypes, x => x.Id == id)); }

    public IReadOnlyList<Trainer> GetTrainers() { lock (gate) return trainers.ToArray(); }
    public Trainer? GetTrainer(int id) { lock (gate) return trainers.Find(x => x.Id == id); }
    public Trainer AddTrainer(string name, decimal hourlyFee)
    {
        lock (gate) { var trainer = new Trainer(nextTrainerId++, name, hourlyFee); trainers.Add(trainer); return trainer; }
    }
    public void UpdateTrainer(Trainer trainer)
    {
        lock (gate) trainers[IndexOf(trainers, x => x.Id == trainer.Id)] = trainer;
    }
    public void DeleteTrainer(int id) { lock (gate) trainers.RemoveAt(IndexOf(trainers, x => x.Id == id)); }

    public int CountSessions(int? roomId = null, int? trainerId = null, int? lessonTypeId = null)
    {
        lock (gate) return sessions.Count(x => (roomId is null || x.RoomId == roomId)
            && (trainerId is null || x.TrainerId == trainerId) && (lessonTypeId is null || x.LessonTypeId == lessonTypeId));
    }
    public int CountLessonTypeEnrollments(int lessonTypeId) { lock (gate) return enrollments.Count(x => x.LessonTypeId == lessonTypeId); }

    // Kayıt bulunamazsa Postgres'teki gibi 404'e dönüşecek hata fırlatılır.
    private static int IndexOf<T>(List<T> list, Predicate<T> match)
    {
        var index = list.FindIndex(match);
        return index >= 0 ? index : throw new KeyNotFoundException("Kayıt bulunamadı.");
    }

    // Ders programı
    public IReadOnlyList<Session> GetSessions(DateOnly? date = null, int? roomId = null, DateOnly? from = null, DateOnly? to = null)
    {
        lock (gate) return sessions.Select(x => dailyDemoDates
            ? x with { Date = clock.Today.AddDays(x.Date.DayNumber - seedDate.DayNumber) } : x)
            .Where(x => (!date.HasValue || x.Date == date) &&
            (!roomId.HasValue || x.RoomId == roomId) && (!from.HasValue || x.Date >= from) && (!to.HasValue || x.Date <= to)).OrderBy(x => x.Date).ThenBy(x => x.Time).ThenBy(x => x.Id).ToArray();
    }
    public Session? GetSession(int id) { lock (gate) return sessions.Find(x => x.Id == id); }
    public Session AddSession(Session session)
    {
        lock (gate)
        {
            var saved = session with { Id = nextSessionId++ };
            sessions.Add(saved);
            return saved;
        }
    }
    public void UpdateSession(Session session)
    {
        lock (gate) sessions[sessions.FindIndex(x => x.Id == session.Id)] = session;
    }
    public void DeleteSession(int id) { lock (gate) sessions.RemoveAt(IndexOf(sessions, x => x.Id == id)); }

    // Üye–oturum kayıtları
    public IReadOnlyList<SessionRegistration> GetSessionRegistrations(int? sessionId = null, int? memberId = null)
    {
        lock (gate) return registrations.Where(x => (sessionId is null || x.SessionId == sessionId)
            && (memberId is null || x.MemberId == memberId)).ToArray();
    }
    public void AddSessionRegistration(SessionRegistration registration) { lock (gate) registrations.Add(registration); }
    public void RemoveSessionRegistration(int sessionId, int memberId)
    {
        lock (gate) registrations.RemoveAt(IndexOf(registrations, x => x.SessionId == sessionId && x.MemberId == memberId));
    }

    // Üye ve aylık aidat tutarı
    public IReadOnlyList<Member> GetMembers() { lock (gate) return members.ToArray(); }
    public Member? GetMember(int id) { lock (gate) return members.Find(x => x.Id == id); }
    public Member AddMember(string name)
    {
        lock (gate)
        {
            var member = new Member(nextMemberId++, name, 0);
            members.Add(member);
            return member;
        }
    }
    public void UpdateMemberName(int id, string name)
    {
        lock (gate)
        {
            var index = members.FindIndex(x => x.Id == id);
            members[index] = members[index] with { Name = name };
        }
    }
    public void UpdateMonthlyFee(int id, decimal amount)
    {
        lock (gate)
        {
            var index = members.FindIndex(x => x.Id == id);
            members[index] = members[index] with { MonthlyFee = amount };
        }
    }

    public Task DeleteMemberAsync(int id)
    {
        lock (gate)
        {
            // Aynı adlı başka üye olsa bile yalnızca bu kimliğe ait kayıtlar silinir.
            if (members.RemoveAll(x => x.Id == id) == 0) throw new KeyNotFoundException("Üye bulunamadı.");
            enrollments.RemoveAll(x => x.MemberId == id);
            registrations.RemoveAll(x => x.MemberId == id);
            dues.RemoveAll(x => x.MemberId == id);
        }
        return Task.CompletedTask;
    }

    // Üye ders kayıtları
    public IReadOnlyList<Enrollment> GetEnrollments(int memberId)
    {
        lock (gate) return enrollments.Where(x => x.MemberId == memberId).ToArray();
    }
    public void ReplaceEnrollments(int memberId, IReadOnlyList<int> lessonTypeIds)
    {
        lock (gate)
        {
            enrollments.RemoveAll(x => x.MemberId == memberId);
            enrollments.AddRange(lessonTypeIds.Select(id => new Enrollment(memberId, id)));
        }
    }

    // Aylık ödeme kayıtları
    public MembershipDue? GetDue(int memberId, string period)
    {
        lock (gate) return dues.Find(x => x.MemberId == memberId && x.Period == period);
    }
    public void SaveDue(MembershipDue due)
    {
        lock (gate)
        {
            dues.RemoveAll(x => x.MemberId == due.MemberId && x.Period == due.Period);
            dues.Add(due);
        }
    }
    public IReadOnlyList<MembershipDue> GetDues(int? memberId = null, bool? isPaid = null)
    {
        lock (gate) return dues.Where(x => (memberId is null || x.MemberId == memberId) && (isPaid is null || x.IsPaid == isPaid))
            .OrderByDescending(x => x.Period).ThenBy(x => x.MemberId).ToArray();
    }
    public void DeleteDue(int memberId, string period)
    {
        lock (gate) dues.RemoveAt(IndexOf(dues, x => x.MemberId == memberId && x.Period == period));
    }

    // Raporlar (bellek modunda LINQ ile; Postgres'te aynı hesap SQL ile yapılır)
    public CollectionTotal GetCollectedTotal(DateTimeOffset fromUtc, DateTimeOffset toUtc)
    {
        lock (gate)
        {
            var paid = dues.Where(x => x.IsPaid && x.PaidAt >= fromUtc && x.PaidAt < toUtc).ToArray();
            return new CollectionTotal(paid.Sum(x => x.Amount), paid.Length);
        }
    }
    public CollectionTotal GetPendingTotal(string? period)
    {
        lock (gate)
        {
            var pending = dues.Where(x => !x.IsPaid && (period is null || x.Period == period)).ToArray();
            return new CollectionTotal(pending.Sum(x => x.Amount), pending.Length);
        }
    }
    public IReadOnlyList<MonthlyCollection> GetMonthlyCollections(string fromPeriod, string toPeriod)
    {
        lock (gate)
        {
            string LocalPeriod(DateTimeOffset at) =>
                TimeZoneInfo.ConvertTime(at, clock.TimeZone).ToString("yyyy-MM", CultureInfo.InvariantCulture);
            var collected = dues.Where(x => x.IsPaid && x.PaidAt is not null)
                .GroupBy(x => LocalPeriod(x.PaidAt!.Value)).ToDictionary(g => g.Key, g => (Sum: g.Sum(x => x.Amount), Count: g.Count()));
            var pending = dues.Where(x => !x.IsPaid)
                .GroupBy(x => x.Period).ToDictionary(g => g.Key, g => (Sum: g.Sum(x => x.Amount), Count: g.Count()));
            return collected.Keys.Union(pending.Keys)
                .Where(p => string.CompareOrdinal(p, fromPeriod) >= 0 && string.CompareOrdinal(p, toPeriod) <= 0)
                .OrderBy(p => p)
                .Select(p => new MonthlyCollection(p, collected.GetValueOrDefault(p).Sum, collected.GetValueOrDefault(p).Count,
                    pending.GetValueOrDefault(p).Sum, pending.GetValueOrDefault(p).Count))
                .ToArray();
        }
    }
}
