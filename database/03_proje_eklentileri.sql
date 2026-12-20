-- Proje kapsamında eklenen özelliklerin veritabanı değişiklikleri.
-- 01_schema.sql ve 02_seed.sql'den SONRA, Supabase SQL Editor'da yönetici (postgres) rolüyle çalıştırın.
-- Tekrar çalıştırılabilir: var olan nesneleri bozmaz.
BEGIN;

-- 1) Üye silme: backend rolü üyeyi ve üyeye ait aidat kayıtlarını silebilir.
--    (enrollments tablosunda DELETE yetkisi 01_schema.sql'de zaten var.)
GRANT DELETE ON studio.members TO studio_backend;
GRANT DELETE ON studio.membership_dues TO studio_backend;

COMMIT;
