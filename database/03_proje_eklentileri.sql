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

COMMIT;
