-- Proje kapsamında eklenen özelliklerin veritabanı değişiklikleri.
-- 01_schema.sql ve 02_seed.sql'den SONRA, Supabase SQL Editor'da yönetici (postgres) rolüyle çalıştırın.
-- Tekrar çalıştırılabilir: var olan nesneleri bozmaz.
BEGIN;

-- 1) Üye silme: backend rolü üyeyi ve üyeye ait aidat kayıtlarını silebilir.
--    (enrollments tablosunda DELETE yetkisi 01_schema.sql'de zaten var.)
GRANT DELETE ON studio.members TO studio_backend;
GRANT DELETE ON studio.membership_dues TO studio_backend;

-- 2) Salon, eğitmen ve ders türü CRUD: ekleme, ad güncelleme ve silme yetkileri.
--    Oturumu olan kaydın silinmesini servis engeller (409); yabancı anahtarlar ikinci güvencedir.
GRANT INSERT, DELETE ON studio.rooms, studio.trainers, studio.lesson_types TO studio_backend;
GRANT UPDATE (name) ON studio.rooms, studio.trainers, studio.lesson_types TO studio_backend;
GRANT USAGE, SELECT ON SEQUENCE studio.rooms_id_seq, studio.trainers_id_seq, studio.lesson_types_id_seq TO studio_backend;

-- 3) Ders programı: oturum silme ve üye–oturum kayıtları.
GRANT DELETE ON studio.sessions TO studio_backend;

-- Üyenin belirli bir oturuma (tarih + saat) katılım kaydı. Aynı üye aynı oturuma iki kez kaydolamaz.
CREATE TABLE IF NOT EXISTS studio.session_registrations (
    session_id integer NOT NULL REFERENCES studio.sessions(id),
    member_id integer NOT NULL REFERENCES studio.members(id),
    registered_at timestamptz NOT NULL DEFAULT now(),
    PRIMARY KEY (session_id, member_id)
);
CREATE INDEX IF NOT EXISTS session_registrations_member_idx ON studio.session_registrations(member_id);
REVOKE ALL ON studio.session_registrations FROM PUBLIC;
GRANT SELECT, INSERT, DELETE ON studio.session_registrations TO studio_backend;
ALTER TABLE studio.session_registrations ENABLE ROW LEVEL SECURITY;
ALTER TABLE studio.session_registrations FORCE ROW LEVEL SECURITY;
DO $$
DECLARE api_role text;
BEGIN
    IF NOT EXISTS (SELECT 1 FROM pg_policies WHERE schemaname = 'studio' AND tablename = 'session_registrations' AND policyname = 'backend_access') THEN
        CREATE POLICY backend_access ON studio.session_registrations FOR ALL TO studio_backend USING (true) WITH CHECK (true);
    END IF;
    -- Supabase Data API rolleri bu tabloya erişemez; React veriyi yalnızca API üzerinden alır.
    FOREACH api_role IN ARRAY ARRAY['anon','authenticated','service_role'] LOOP
        IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = api_role) THEN
            EXECUTE format('REVOKE ALL ON studio.session_registrations FROM %I', api_role);
        END IF;
    END LOOP;
END $$;

-- Örnek kayıtlar (yalnızca ilgili oturum ve üyeler varsa eklenir).
INSERT INTO studio.session_registrations (session_id, member_id)
SELECT v.session_id, v.member_id FROM (VALUES (1, 1), (1, 2), (2, 3), (3, 4)) AS v(session_id, member_id)
WHERE EXISTS (SELECT 1 FROM studio.sessions s WHERE s.id = v.session_id)
  AND EXISTS (SELECT 1 FROM studio.members m WHERE m.id = v.member_id)
ON CONFLICT DO NOTHING;

-- 4) Aidatlar: ödeme tarihi. Haftalık/aylık tahsilat raporu ödemenin alındığı ana göre hesaplanır.
ALTER TABLE studio.membership_dues ADD COLUMN IF NOT EXISTS paid_at timestamptz;
-- Daha önce ödendi olarak kaydedilmiş aidatlara tahmini ödeme tarihi verilir.
UPDATE studio.membership_dues SET paid_at = CASE
        WHEN period = to_char(now() AT TIME ZONE 'Europe/Istanbul', 'YYYY-MM') THEN now()
        ELSE ((period || '-01')::date + time '12:00') AT TIME ZONE 'Europe/Istanbul' END
    WHERE is_paid AND paid_at IS NULL;
UPDATE studio.membership_dues SET paid_at = NULL WHERE NOT is_paid AND paid_at IS NOT NULL;
DO $$
BEGIN
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'membership_dues_paid_at_check') THEN
        -- Bekleyen aidatın ödeme tarihi olamaz.
        ALTER TABLE studio.membership_dues ADD CONSTRAINT membership_dues_paid_at_check CHECK (is_paid OR paid_at IS NULL);
    END IF;
END $$;
-- Rapor sorguları için: ödenmişlerde ödeme tarihine, bekleyenlerde döneme göre arama.
CREATE INDEX IF NOT EXISTS membership_dues_paid_at_idx ON studio.membership_dues (paid_at) WHERE is_paid;
CREATE INDEX IF NOT EXISTS membership_dues_pending_idx ON studio.membership_dues (period) WHERE NOT is_paid;

-- Rapor ekranında anlamlı sonuç için örnek aidatlar (varsa dokunulmaz):
-- üye 3-8 geçen ay ödemiş; bu ay 3-5 ödemiş, 6-7 bekliyor.
INSERT INTO studio.membership_dues (member_id, period, amount, is_paid, paid_at)
SELECT m.id, to_char((now() AT TIME ZONE 'Europe/Istanbul') - interval '1 month', 'YYYY-MM'), 1800, true,
       now() - make_interval(days => 25 + m.id)
FROM studio.members m WHERE m.id BETWEEN 3 AND 8
ON CONFLICT DO NOTHING;
INSERT INTO studio.membership_dues (member_id, period, amount, is_paid, paid_at)
SELECT m.id, to_char(now() AT TIME ZONE 'Europe/Istanbul', 'YYYY-MM'), 1800, m.id <= 5,
       CASE WHEN m.id <= 5 THEN now() - make_interval(days => m.id - 3) END
FROM studio.members m WHERE m.id BETWEEN 3 AND 7
ON CONFLICT DO NOTHING;

COMMIT;
