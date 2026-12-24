using Npgsql;
using StudioManagement.Models;

namespace StudioManagement.Repositories;

// Kayıtları kalıcı saklamak için aynı veri işlemlerini PostgreSQL’de yürütür.
// Aynı sözleşme ve modeller: Controller / Service / DTO katmanları değişmez.
public class PostgresStudioRepository(NpgsqlDataSource dataSource) : IStudioRepository
{
    public void CheckConnection()
    {
        using var command = dataSource.CreateCommand("""
            SELECT id, name FROM studio.rooms LIMIT 0;
            SELECT id, name, hourly_fee FROM studio.trainers LIMIT 0;
            SELECT id, name FROM studio.lesson_types LIMIT 0;
            SELECT id, session_date, start_time, lesson_type_id, room_id, trainer_id FROM studio.sessions LIMIT 0;
            SELECT id, name, monthly_fee FROM studio.members LIMIT 0;
            SELECT member_id, lesson_type_id FROM studio.enrollments LIMIT 0;
            SELECT member_id, period, amount, is_paid, paid_at FROM studio.membership_dues LIMIT 0;
            SELECT session_id, member_id FROM studio.session_registrations LIMIT 0;
            """);
        command.ExecuteNonQuery();
    }

    // Salon, eğitmen ve ders türü
    public IReadOnlyList<Room> GetRooms() => Query("SELECT id, name FROM studio.rooms ORDER BY id",
        row => new Room(row.GetInt32(0), row.GetString(1)));
    public Room AddRoom(string name) => Query("INSERT INTO studio.rooms (name) VALUES (@name) RETURNING id, name",
        row => new Room(row.GetInt32(0), row.GetString(1)), ("name", name)).Single();
    public void UpdateRoom(Room room) => Update("UPDATE studio.rooms SET name = @name WHERE id = @id",
        ("name", room.Name), ("id", room.Id));
    public void DeleteRoom(int id) => Update("DELETE FROM studio.rooms WHERE id = @id", ("id", id));

    public IReadOnlyList<Trainer> GetTrainers() => Query("SELECT id, name, hourly_fee FROM studio.trainers ORDER BY id", ReadTrainer);
    public Trainer? GetTrainer(int id) => Query("SELECT id, name, hourly_fee FROM studio.trainers WHERE id = @id",
        ReadTrainer, ("id", id)).SingleOrDefault();
    public Trainer AddTrainer(string name, decimal hourlyFee) => Query("""
        INSERT INTO studio.trainers (name, hourly_fee) VALUES (@name, @fee) RETURNING id, name, hourly_fee
        """, ReadTrainer, ("name", name), ("fee", hourlyFee)).Single();
    public void UpdateTrainer(Trainer trainer) => Update("UPDATE studio.trainers SET name = @name, hourly_fee = @fee WHERE id = @id",
        ("name", trainer.Name), ("fee", trainer.HourlyFee), ("id", trainer.Id));
    public void DeleteTrainer(int id) => Update("DELETE FROM studio.trainers WHERE id = @id", ("id", id));
    public IReadOnlyList<LessonType> GetLessonTypes() => Query("SELECT id, name FROM studio.lesson_types ORDER BY id",
        row => new LessonType(row.GetInt32(0), row.GetString(1)));
    public LessonType AddLessonType(string name) => Query("INSERT INTO studio.lesson_types (name) VALUES (@name) RETURNING id, name",
        row => new LessonType(row.GetInt32(0), row.GetString(1)), ("name", name)).Single();
    public void UpdateLessonType(LessonType lessonType) => Update("UPDATE studio.lesson_types SET name = @name WHERE id = @id",
        ("name", lessonType.Name), ("id", lessonType.Id));
    public void DeleteLessonType(int id) => Update("DELETE FROM studio.lesson_types WHERE id = @id", ("id", id));

    // Bağlı kayıt sayıları veritabanında COUNT ile hesaplanır; satırlar belleğe çekilmez.
    public int CountSessions(int? roomId = null, int? trainerId = null, int? lessonTypeId = null) => Query("""
        SELECT count(*)::int FROM studio.sessions
        WHERE (@room::int IS NULL OR room_id = @room) AND (@trainer::int IS NULL OR trainer_id = @trainer)
          AND (@lesson::int IS NULL OR lesson_type_id = @lesson)
        """, row => row.GetInt32(0), ("room", (object?)roomId ?? DBNull.Value), ("trainer", (object?)trainerId ?? DBNull.Value),
        ("lesson", (object?)lessonTypeId ?? DBNull.Value)).Single();
    public int CountLessonTypeEnrollments(int lessonTypeId) => Query(
        "SELECT count(*)::int FROM studio.enrollments WHERE lesson_type_id = @id",
        row => row.GetInt32(0), ("id", lessonTypeId)).Single();

    // Ders programı
    public IReadOnlyList<Session> GetSessions(DateOnly? date = null, int? roomId = null, DateOnly? from = null, DateOnly? to = null)
    {
        var sql = "SELECT id, session_date, start_time, lesson_type_id, room_id, trainer_id FROM studio.sessions WHERE true";
        var parameters = new List<(string, object)>();
        if (date.HasValue) { sql += " AND session_date = @date"; parameters.Add(("date", date.Value)); }
        if (roomId.HasValue) { sql += " AND room_id = @room"; parameters.Add(("room", roomId.Value)); }
        if (from.HasValue) { sql += " AND session_date >= @from"; parameters.Add(("from", from.Value)); }
        if (to.HasValue) { sql += " AND session_date <= @to"; parameters.Add(("to", to.Value)); }
        return Query(sql + " ORDER BY session_date, start_time, id", ReadSession, parameters.ToArray());
    }
    public Session? GetSession(int id) => Query("""
        SELECT id, session_date, start_time, lesson_type_id, room_id, trainer_id
        FROM studio.sessions WHERE id = @id
        """, ReadSession, ("id", id)).SingleOrDefault();
    public Session AddSession(Session session) => Query("""
        INSERT INTO studio.sessions (session_date, start_time, lesson_type_id, room_id, trainer_id)
        VALUES (@date, @time, @lesson, @room, @trainer)
        RETURNING id, session_date, start_time, lesson_type_id, room_id, trainer_id
        """, ReadSession, ("date", session.Date), ("time", session.Time), ("lesson", session.LessonTypeId),
        ("room", session.RoomId), ("trainer", session.TrainerId)).Single();
    public void UpdateSession(Session session) => Update("""
        UPDATE studio.sessions SET session_date = @date, start_time = @time,
        lesson_type_id = @lesson, room_id = @room, trainer_id = @trainer WHERE id = @id
        """, ("date", session.Date), ("time", session.Time), ("lesson", session.LessonTypeId),
        ("room", session.RoomId), ("trainer", session.TrainerId), ("id", session.Id));

    public void DeleteSession(int id) => Update("DELETE FROM studio.sessions WHERE id = @id", ("id", id));

    // Üye–oturum kayıtları
    public IReadOnlyList<SessionRegistration> GetSessionRegistrations(int? sessionId = null, int? memberId = null) => Query("""
        SELECT session_id, member_id FROM studio.session_registrations
        WHERE (@session::int IS NULL OR session_id = @session) AND (@member::int IS NULL OR member_id = @member)
        ORDER BY session_id, member_id
        """, row => new SessionRegistration(row.GetInt32(0), row.GetInt32(1)),
        ("session", (object?)sessionId ?? DBNull.Value), ("member", (object?)memberId ?? DBNull.Value));
    public void AddSessionRegistration(SessionRegistration registration) => Update(
        "INSERT INTO studio.session_registrations (session_id, member_id) VALUES (@session, @member)",
        ("session", registration.SessionId), ("member", registration.MemberId));
    public void RemoveSessionRegistration(int sessionId, int memberId) => Update(
        "DELETE FROM studio.session_registrations WHERE session_id = @session AND member_id = @member",
        ("session", sessionId), ("member", memberId));

    // Üye ve aylık aidat tutarı
    public IReadOnlyList<Member> GetMembers() => Query("SELECT id, name, monthly_fee FROM studio.members ORDER BY id", ReadMember);
    public Member? GetMember(int id) => Query("SELECT id, name, monthly_fee FROM studio.members WHERE id = @id",
        ReadMember, ("id", id)).SingleOrDefault();
    public Member AddMember(string name) => Query("""
        INSERT INTO studio.members (name, monthly_fee) VALUES (@name, 0)
        RETURNING id, name, monthly_fee
        """, ReadMember, ("name", name)).Single();
    public void UpdateMemberName(int id, string name) => Update("UPDATE studio.members SET name = @name WHERE id = @id",
        ("name", name), ("id", id));
    public void UpdateMonthlyFee(int id, decimal amount) => Update("UPDATE studio.members SET monthly_fee = @amount WHERE id = @id",
        ("amount", amount), ("id", id));

    public async Task DeleteMemberAsync(int id)
    {
        // Üyeye bağlı kayıtlar önce silinir; hepsi tek transaction'da olduğu için yarım silme kalmaz.
        // Veritabanı beklenirken istek iş parçacığı serbest kalır (async/await).
        await using var connection = await dataSource.OpenConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await ExecuteAsync(connection, transaction, "DELETE FROM studio.enrollments WHERE member_id = @id", ("id", id));
        await ExecuteAsync(connection, transaction, "DELETE FROM studio.session_registrations WHERE member_id = @id", ("id", id));
        await ExecuteAsync(connection, transaction, "DELETE FROM studio.membership_dues WHERE member_id = @id", ("id", id));
        if (await ExecuteAsync(connection, transaction, "DELETE FROM studio.members WHERE id = @id", ("id", id)) == 0)
            throw new KeyNotFoundException("Üye bulunamadı.");
        await transaction.CommitAsync();
    }

    // Üye ders kayıtları
    public IReadOnlyList<Enrollment> GetEnrollments(int memberId) => Query("""
        SELECT member_id, lesson_type_id FROM studio.enrollments WHERE member_id = @id ORDER BY lesson_type_id
        """, row => new Enrollment(row.GetInt32(0), row.GetInt32(1)), ("id", memberId));

    public void ReplaceEnrollments(int memberId, IReadOnlyList<int> lessonTypeIds)
    {
        using var connection = dataSource.OpenConnection();
        using var transaction = connection.BeginTransaction();
        // Aynı üyenin iki eşzamanlı değişikliği birbirinin derslerini karıştırmaz.
        using var memberLock = new NpgsqlCommand("SELECT id FROM studio.members WHERE id = @id FOR UPDATE", connection, transaction);
        memberLock.Parameters.AddWithValue("id", memberId);
        if (memberLock.ExecuteScalar() is null) throw new KeyNotFoundException("Üye bulunamadı.");
        using var delete = new NpgsqlCommand("DELETE FROM studio.enrollments WHERE member_id = @id", connection, transaction);
        delete.Parameters.AddWithValue("id", memberId);
        delete.ExecuteNonQuery();
        foreach (var lessonId in lessonTypeIds)
        {
            using var insert = new NpgsqlCommand("INSERT INTO studio.enrollments (member_id, lesson_type_id) VALUES (@member, @lesson)", connection, transaction);
            insert.Parameters.AddWithValue("member", memberId);
            insert.Parameters.AddWithValue("lesson", lessonId);
            insert.ExecuteNonQuery();
        }
        transaction.Commit();
    }

    // Aylık ödeme kayıtları
    public MembershipDue? GetDue(int memberId, string period) => Query("""
        SELECT member_id, period, amount, is_paid, paid_at FROM studio.membership_dues
        WHERE member_id = @id AND period = @period
        """, ReadDue, ("id", memberId), ("period", period)).SingleOrDefault();
    public void SaveDue(MembershipDue due) => Update("""
        INSERT INTO studio.membership_dues (member_id, period, amount, is_paid, paid_at) VALUES (@id, @period, @amount, @paid, @paidAt)
        ON CONFLICT (member_id, period) DO UPDATE SET amount = EXCLUDED.amount, is_paid = EXCLUDED.is_paid, paid_at = EXCLUDED.paid_at
        """, ("id", due.MemberId), ("period", due.Period), ("amount", due.Amount), ("paid", due.IsPaid),
        ("paidAt", (object?)due.PaidAt?.UtcDateTime ?? DBNull.Value));
    public IReadOnlyList<MembershipDue> GetDues(int? memberId = null, bool? isPaid = null) => Query("""
        SELECT member_id, period, amount, is_paid, paid_at FROM studio.membership_dues
        WHERE (@member::int IS NULL OR member_id = @member) AND (@paid::boolean IS NULL OR is_paid = @paid)
        ORDER BY period DESC, member_id
        """, ReadDue, ("member", (object?)memberId ?? DBNull.Value), ("paid", (object?)isPaid ?? DBNull.Value));
    public void DeleteDue(int memberId, string period) => Update(
        "DELETE FROM studio.membership_dues WHERE member_id = @id AND period = @period", ("id", memberId), ("period", period));

    // Raporlar: SUM/COUNT veritabanında çalışır, kısmi indeksler (paid_at, period) kullanılır.
    public CollectionTotal GetCollectedTotal(DateTimeOffset fromUtc, DateTimeOffset toUtc) => Query("""
        SELECT coalesce(sum(amount), 0), count(*)::int FROM studio.membership_dues
        WHERE is_paid AND paid_at >= @from AND paid_at < @to
        """, row => new CollectionTotal(row.GetDecimal(0), row.GetInt32(1)),
        ("from", fromUtc.UtcDateTime), ("to", toUtc.UtcDateTime)).Single();
    public CollectionTotal GetPendingTotal(string? period) => Query("""
        SELECT coalesce(sum(amount), 0), count(*)::int FROM studio.membership_dues
        WHERE NOT is_paid AND (@period::text IS NULL OR period = @period)
        """, row => new CollectionTotal(row.GetDecimal(0), row.GetInt32(1)),
        ("period", (object?)period ?? DBNull.Value)).Single();
    public IReadOnlyList<MonthlyCollection> GetMonthlyCollections(string fromPeriod, string toPeriod) => Query("""
        WITH collected AS (
            SELECT to_char(paid_at AT TIME ZONE 'Europe/Istanbul', 'YYYY-MM') AS period, sum(amount) AS total, count(*)::int AS cnt
            FROM studio.membership_dues WHERE is_paid AND paid_at IS NOT NULL GROUP BY 1
        ), pending AS (
            SELECT period, sum(amount) AS total, count(*)::int AS cnt
            FROM studio.membership_dues WHERE NOT is_paid GROUP BY period
        )
        SELECT coalesce(c.period, p.period) AS period, coalesce(c.total, 0), coalesce(c.cnt, 0), coalesce(p.total, 0), coalesce(p.cnt, 0)
        FROM collected c FULL OUTER JOIN pending p ON p.period = c.period
        WHERE coalesce(c.period, p.period) BETWEEN @from AND @to
        ORDER BY 1
        """, row => new MonthlyCollection(row.GetString(0), row.GetDecimal(1), row.GetInt32(2), row.GetDecimal(3), row.GetInt32(4)),
        ("from", fromPeriod), ("to", toPeriod));

    private List<T> Query<T>(string sql, Func<NpgsqlDataReader, T> map, params (string Name, object Value)[] parameters)
    {
        using var command = CreateCommand(sql, parameters);
        using var reader = command.ExecuteReader();
        var results = new List<T>();
        while (reader.Read()) results.Add(map(reader));
        return results;
    }
    private void Update(string sql, params (string Name, object Value)[] parameters)
    {
        using var command = CreateCommand(sql, parameters);
        if (command.ExecuteNonQuery() == 0) throw new KeyNotFoundException("Kayıt bulunamadı.");
    }
    // Transaction içindeki komutlar için: etkilenen satır sayısını döndürür.
    private static async Task<int> ExecuteAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, string sql,
        params (string Name, object Value)[] parameters)
    {
        await using var command = new NpgsqlCommand(sql, connection, transaction);
        foreach (var parameter in parameters) command.Parameters.AddWithValue(parameter.Name, parameter.Value);
        return await command.ExecuteNonQueryAsync();
    }
    private NpgsqlCommand CreateCommand(string sql, (string Name, object Value)[] parameters)
    {
        var command = dataSource.CreateCommand(sql);
        foreach (var parameter in parameters) command.Parameters.AddWithValue(parameter.Name, parameter.Value);
        return command;
    }
    private static MembershipDue ReadDue(NpgsqlDataReader row) => new(row.GetInt32(0), row.GetString(1), row.GetDecimal(2),
        row.GetBoolean(3), row.IsDBNull(4) ? null : new DateTimeOffset(DateTime.SpecifyKind(row.GetDateTime(4), DateTimeKind.Utc)));
    private static Trainer ReadTrainer(NpgsqlDataReader row) => new(row.GetInt32(0), row.GetString(1), row.GetDecimal(2));
    private static Member ReadMember(NpgsqlDataReader row) => new(row.GetInt32(0), row.GetString(1), row.GetDecimal(2));
    private static Session ReadSession(NpgsqlDataReader row) => new(row.GetInt32(0), row.GetFieldValue<DateOnly>(1),
        row.GetFieldValue<TimeOnly>(2), row.GetInt32(3), row.GetInt32(4), row.GetInt32(5));
}
