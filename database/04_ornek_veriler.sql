-- 04_ornek_veriler.sql
-- Sunum için gerçekçi örnek veriler: üyeler, eğitmenler, ders türleri, oturumlar,
-- katılımcılar ve son 6 ayın aidatları. 01, 02 ve 03'ten sonra çalıştırılır.
-- İsteğe bağlıdır. Tekrar çalıştırılırsa hiçbir şey eklemez (Zeynep Kaya kaydı işaret olarak kullanılır).

DO $$
DECLARE
    today date := (CURRENT_TIMESTAMP AT TIME ZONE 'Europe/Istanbul')::date;
BEGIN
    IF EXISTS (SELECT 1 FROM studio.members WHERE name = 'Zeynep Kaya') THEN
        RAISE NOTICE 'Örnek veriler zaten eklenmiş, işlem atlandı.';
        RETURN;
    END IF;

    INSERT INTO studio.rooms (name) VALUES ('Teras Salonu');

    INSERT INTO studio.trainers (name, hourly_fee) VALUES
        ('Selin Aydın', 700), ('Mert Yılmaz', 600), ('Elif Demir', 650);

    INSERT INTO studio.lesson_types (name) VALUES
        ('Barre'), ('Esneme ve Mobilite'), ('Fonksiyonel Antrenman');

    INSERT INTO studio.members (name, monthly_fee) VALUES
        ('Zeynep Kaya', 2200), ('Ayşe Yıldız', 1800), ('Mehmet Öztürk', 2000), ('Elif Şahin', 2400),
        ('Can Arslan', 1800), ('Deniz Koç', 2200), ('Ece Kurt', 1600), ('Burak Çelik', 2000),
        ('Selin Aksoy', 2400), ('Emre Doğan', 1800), ('Merve Polat', 2200), ('Kerem Aydın', 1600),
        ('İrem Güneş', 2000), ('Oğuz Kaplan', 1800), ('Buse Erdem', 2400), ('Cem Yalçın', 2200),
        ('Gizem Tekin', 1800), ('Arda Özkan', 2000), ('Nazlı Bulut', 1600), ('Tolga Kılıç', 2200),
        ('Sude Acar', 2400), ('Barış Uçar', 1800), ('Melis Duman', 2000), ('Onur Çakır', 2200);

    -- Her yeni üye bir veya iki ders türüne kayıtlı
    INSERT INTO studio.enrollments (member_id, lesson_type_id)
    SELECT m.id, lt.id
    FROM studio.members m
    CROSS JOIN LATERAL (
        SELECT id FROM studio.lesson_types ORDER BY id
        OFFSET (m.id % (SELECT count(*) FROM studio.lesson_types)) LIMIT 1 + (m.id % 2)
    ) lt
    WHERE m.id > 12
    ON CONFLICT DO NOTHING;

    -- Son 4 hafta ve önümüzdeki 2 hafta: pazar hariç her gün 3-4 oturum
    INSERT INTO studio.sessions (session_date, start_time, lesson_type_id, room_id, trainer_id)
    SELECT d::date, slot.t::time,
           lt.ids[1 + ((extract(doy FROM d)::int + slot.n) % array_length(lt.ids, 1))],
           r.ids[1 + ((slot.n) % array_length(r.ids, 1))],
           tr.ids[1 + ((extract(doy FROM d)::int * 2 + slot.n) % array_length(tr.ids, 1))]
    FROM generate_series(today - 28, today + 13, interval '1 day') AS d
    CROSS JOIN (VALUES (0, '09:00'), (1, '12:30'), (2, '18:00'), (3, '19:30')) AS slot(n, t)
    CROSS JOIN (SELECT array_agg(id ORDER BY id) ids FROM studio.lesson_types) lt
    CROSS JOIN (SELECT array_agg(id ORDER BY id) ids FROM studio.rooms) r
    CROSS JOIN (SELECT array_agg(id ORDER BY id) ids FROM studio.trainers) tr
    WHERE extract(isodow FROM d) <> 7
      AND NOT (extract(isodow FROM d) = 6 AND slot.n = 3)
      AND NOT EXISTS (SELECT 1 FROM studio.sessions s
                      WHERE s.session_date = d::date AND s.start_time = slot.t::time);

    -- Oturum katılımcıları: her oturuma yaklaşık 4-8 üye
    INSERT INTO studio.session_registrations (session_id, member_id, registered_at)
    SELECT s.id, m.id, (s.session_date - 3)::timestamp AT TIME ZONE 'Europe/Istanbul'
    FROM studio.sessions s
    JOIN studio.members m ON (m.id * 7 + s.id * 3) % 6 = 0
    WHERE s.id > 4
    ON CONFLICT DO NOTHING;

    -- Son 6 ayın aidatları: geçmiş aylar çoğunlukla ödenmiş, bu ay bir kısmı bekliyor
    INSERT INTO studio.membership_dues (member_id, period, amount, is_paid, paid_at)
    SELECT m.id, to_char(p, 'YYYY-MM'), m.monthly_fee, paid,
           CASE WHEN paid THEN least(
               (p::date + (m.id % 20) + 1 + time '10:30') AT TIME ZONE 'Europe/Istanbul',
               now()) END
    FROM studio.members m
    CROSS JOIN generate_series(date_trunc('month', today) - interval '5 months',
                               date_trunc('month', today), interval '1 month') AS p
    CROSS JOIN LATERAL (SELECT CASE
        WHEN date_trunc('month', p) = date_trunc('month', today)
            THEN m.id % 3 <> 0 AND (p::date + (m.id % 20) + 1) <= today
        WHEN date_trunc('month', p) = date_trunc('month', today) - interval '1 month'
            THEN m.id % 7 <> 0
        ELSE m.id % 11 <> 0 END AS paid) x
    ON CONFLICT DO NOTHING;
END $$;

-- Özet
SELECT (SELECT count(*) FROM studio.members) AS uye,
       (SELECT count(*) FROM studio.trainers) AS egitmen,
       (SELECT count(*) FROM studio.rooms) AS salon,
       (SELECT count(*) FROM studio.lesson_types) AS ders_turu,
       (SELECT count(*) FROM studio.sessions) AS oturum,
       (SELECT count(*) FROM studio.session_registrations) AS katilim,
       (SELECT count(*) FROM studio.membership_dues) AS aidat;
