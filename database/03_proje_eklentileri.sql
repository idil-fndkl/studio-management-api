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

COMMIT;
