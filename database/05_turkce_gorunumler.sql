-- 05_turkce_gorunumler.sql
-- Supabase Table Editor'de verileri Türkçe tablo ve sütun adlarıyla görmek için görünümler (view).
-- İsteğe bağlıdır. Gerçek tablolar ve API değişmez: API her zaman studio şemasını kullanır.
-- Görünümler ayrı "turkce" şemasındadır; tekrar çalıştırılabilir.
-- security_invoker: görünümü açan kişinin yetkileri geçerlidir, RLS atlanmaz.

CREATE SCHEMA IF NOT EXISTS turkce;
COMMENT ON SCHEMA turkce IS 'studio tablolarının Türkçe adlı görünümleri (yalnızca okuma kolaylığı için)';

CREATE OR REPLACE VIEW turkce.uyeler WITH (security_invoker = true) AS
    SELECT id, name AS ad, monthly_fee AS aylik_aidat FROM studio.members;

CREATE OR REPLACE VIEW turkce.egitmenler WITH (security_invoker = true) AS
    SELECT id, name AS ad, hourly_fee AS saatlik_ucret FROM studio.trainers;

CREATE OR REPLACE VIEW turkce.salonlar WITH (security_invoker = true) AS
    SELECT id, name AS ad FROM studio.rooms;

CREATE OR REPLACE VIEW turkce.ders_turleri WITH (security_invoker = true) AS
    SELECT id, name AS ad FROM studio.lesson_types;

CREATE OR REPLACE VIEW turkce.oturumlar WITH (security_invoker = true) AS
    SELECT id, session_date AS tarih, start_time AS saat,
           lesson_type_id AS ders_turu_id, room_id AS salon_id, trainer_id AS egitmen_id
    FROM studio.sessions;

CREATE OR REPLACE VIEW turkce.ders_kayitlari WITH (security_invoker = true) AS
    SELECT member_id AS uye_id, lesson_type_id AS ders_turu_id FROM studio.enrollments;

CREATE OR REPLACE VIEW turkce.oturum_katilimcilari WITH (security_invoker = true) AS
    SELECT session_id AS oturum_id, member_id AS uye_id, registered_at AS kayit_zamani
    FROM studio.session_registrations;

CREATE OR REPLACE VIEW turkce.aidatlar WITH (security_invoker = true) AS
    SELECT member_id AS uye_id, period AS donem, amount AS tutar,
           is_paid AS odendi, paid_at AS odeme_zamani
    FROM studio.membership_dues;

-- Görünümler internete açık Data API rollerine kapalı
REVOKE ALL ON SCHEMA turkce FROM PUBLIC;
REVOKE ALL ON ALL TABLES IN SCHEMA turkce FROM PUBLIC;
DO $$
DECLARE r text;
BEGIN
    FOREACH r IN ARRAY ARRAY['anon', 'authenticated'] LOOP
        IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = r) THEN
            EXECUTE format('REVOKE ALL ON SCHEMA turkce FROM %I', r);
            EXECUTE format('REVOKE ALL ON ALL TABLES IN SCHEMA turkce FROM %I', r);
        END IF;
    END LOOP;
END $$;

SELECT table_name AS turkce_gorunum FROM information_schema.views WHERE table_schema = 'turkce' ORDER BY 1;
