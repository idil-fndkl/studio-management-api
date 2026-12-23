# Studio Management API

Pilates/yoga stüdyosu için yönetim paneli backend'i: üyeler, salonlar, eğitmenler, ders türleri,
ders programı, üye–oturum kayıtları, aidatlar ve tahsilat raporları.

- **Teknoloji:** .NET 10 Web API (controller tabanlı), Swagger, PostgreSQL (Supabase), Npgsql
- **Mimari:** Controller → Service → Repository. Controller isteği alır, Service iş kuralını uygular,
  Repository veritabanı işlemini yapar.
- **Arayüz:** [studio-management-ui](../studio-management-ui) (React + Vite). React veriyi Supabase'den
  doğrudan değil, yalnızca bu API üzerinden alır ve değiştirir.

İnternet Programcılığı I ve Yazılım Mimarisi dersleri için ortak proje.

---

## 1. Çalıştırma

Ön koşul: [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

**Visual Studio:** `StudioManagement.slnx` dosyasını açın, üstteki profil listesinden `http`'yi seçip ▶ ile çalıştırın.

**VS Code / terminal** (proje klasöründe):

```sh
dotnet restore --locked-mode
dotnet build --no-restore
dotnet run --no-build --launch-profile http
```

- API: http://localhost:5050
- Swagger: http://localhost:5050/swagger/index.html

> **Visual Studio ipucu:** Swagger ve arayüzle deneme yaparken **Hata Ayıkla → Hata Ayıklama Olmadan Başlat (Ctrl+F5)**
> kullanın. ▶ (F5) ile hata ayıklarken, API'nin bilerek döndürdüğü 400/404/409 yanıtlarında (ör. oturumu olan
> salonu silmek) Visual Studio istisna satırında durur; **Devam Et** ile sürer. Bu bir hata değildir.

Varsayılan **Memory** modunda veriler bellekte tutulur ve API yeniden başlayınca sıfırlanır.
Kalıcı veri için aşağıdaki Supabase adımlarıyla **Postgres** modunda çalıştırın.

## 2. Supabase bağlantısı

1. Supabase'de boş bir proje açın. **SQL Editor**'da sırasıyla şu dosyaların içeriğini çalıştırın:
   1. `database/01_schema.sql`: tablolar, ilişkiler, RLS, `studio_backend` rolü (hocanın dosyası)
   2. `database/02_seed.sql`: örnek salon, eğitmen, üye ve oturumlar (hocanın dosyası)
   3. `database/03_proje_eklentileri.sql`: **projede eklenenler**: yeni tablo, sütun, yetki ve örnek veriler
   4. `database/04_ornek_veriler.sql` (isteğe bağlı): sunum için gerçekçi örnek veriler; 24 üye, 3 eğitmen, 3 ders türü, 1 salon, son 4 ve sonraki 2 haftanın oturumları, katılımcılar ve 6 aylık aidat geçmişi. Tekrar çalıştırılırsa kayıt eklemez.
   5. `database/05_turkce_gorunumler.sql` (isteğe bağlı): Supabase Table Editor'de verileri Türkçe adlarla görmek için ayrı `turkce` şemasında görünümler (uyeler, egitmenler, salonlar, ders_turleri, oturumlar, ders_kayitlari, oturum_katilimcilari, aidatlar). Gerçek tablolar ve API değişmez.
2. Backend rolüne parola verin (SQL Editor'da, parolayı hiçbir dosyaya yazmayın):
   ```sql
   ALTER ROLE studio_backend PASSWORD 'güçlü-bir-parola';
   ```
3. Supabase **Connect** panelinden **Session pooler** bilgilerini alın (host, port).
   Kullanıcı adı `studio_backend.<project-ref>` olur.
4. Bağlantıyı yalnızca kendi bilgisayarınızda, user-secrets'e kaydedin (proje klasöründe):
   ```sh
   dotnet user-secrets set "ConnectionStrings:StudioDatabase" "Host=<host>;Port=<port>;Database=postgres;Username=studio_backend.<project-ref>;Password=<parola>;SSL Mode=VerifyFull;Timeout=15"
   ```
   Sertifika hatası alırsanız Supabase **Database Settings → SSL Configuration** bölümünden sertifikayı indirip
   bağlantının sonuna `;Root Certificate=C:\yol\prod-ca-2021.crt` ekleyin. Doğrulamayı kapatmayın.
5. Postgres modunda başlatın:
   - Windows PowerShell: `$env:Storage__Provider = "Postgres"; dotnet run --launch-profile http`
   - Mac/Linux: `Storage__Provider=Postgres dotnet run --launch-profile http`
   - Visual Studio: üstteki profil listesinden **`supabase`** profilini seçip ▶ ile çalıştırın
     (bu profil `Storage__Provider=Postgres` ayarlıdır).
   - Terminal: `dotnet run --launch-profile supabase`

**Kalıcılık kontrolü:** Swagger'da `POST /api/members/createMember` ile üye ekleyin. API'yi kapatıp açın.
`GET /api/members/getMembers` sonucunda üye hâlâ görünmeli. Supabase **Table Editor → studio.members** tablosunda da görünür.

> Bağlantı dizesi, parola veya Supabase anahtarı `appsettings.json`, README ya da GitHub'a konmaz.

---

## 3. Başlangıç projesi ve katkılarım

Başlangıç reposu: [goncakoprulu/studio-management-api](https://github.com/goncakoprulu/studio-management-api).
Git geçmişi hocanın commit'leriyle başlar. Sonraki commit'ler bu projede eklenenlerdir (`developer` dalı).

### Hazır gelenler (başlangıç projesi)
- Controller / Service / Repository yapısı, Memory ve Postgres repository'leri, Swagger, CORS
- Üye listeleme, ekleme, güncelleme
- Salon, eğitmen ve ders türü **listeleme**, eğitmen saatlik ücreti
- Oturum listeleme (tarih/salon filtresi), ekleme, güncelleme
- Üyenin ders türü seçimleri, aylık aidat tanımı, dönem ödemesi (okuma/kaydetme)
- `01_schema.sql`, `02_seed.sql`

### Değiştirdiklerim
| Dosya | Değişiklik |
|---|---|
| `Controllers/ApiExceptionFilter.cs` | `ConflictException` ve yabancı anahtar ihlali → **409 Conflict** |
| `Program.cs` | CORS'a `DELETE` metodu, yeni servislerin kaydı |
| `Models/MembershipDue.cs` | `PaidAt` (ödeme tarihi) alanı |
| `Services/MembershipFeeService.cs` | Ödeme tarihinin tutulması, aidat listesi ve silme |
| `Services/SessionService.cs` | Oturum silme kuralı, tarih aralığı (from/to) filtresi |
| `Services/Room/Trainer/LessonTypeService.cs` | Ekleme, güncelleme, silme ve silme koruması |
| `Repositories/*` | Yeni veri işlemleri (Memory ve Postgres için aynı sözleşme) |

### Eklediklerim
| Özellik | Uç nokta | Servis metodu |
|---|---|---|
| Üye silme | `DELETE /api/members/deleteMember/{id}` | `MemberService.DeleteMemberAsync` |
| Salon CRUD | `GET getRoomById/{id}`, `POST createRoom`, `PUT updateRoom/{id}`, `DELETE deleteRoom/{id}` | `RoomService.Create/Update/Delete` |
| Eğitmen CRUD | `GET getTrainerById/{id}`, `POST createTrainer`, `PUT updateTrainer/{id}`, `DELETE deleteTrainer/{id}` | `TrainerService.Create/Update/Delete` |
| Ders türü CRUD | `GET getLessonTypeById/{id}`, `POST createLessonType`, `PUT updateLessonType/{id}`, `DELETE deleteLessonType/{id}` | `LessonTypeService.Create/Update/Delete` |
| Oturum silme | `DELETE /api/sessions/deleteSession/{id}` | `SessionService.Delete` |
| Üye–oturum kayıtları | `GET getSessionMembers/{id}`, `POST addSessionMember/{id}`, `DELETE removeSessionMember/{sessionId}/{memberId}`, `GET /api/members/getMemberSessions/{id}` | `SessionRegistrationService` |
| Aidat listesi ve silme | `GET /api/members/getMemberDues/{id}`, `DELETE /api/members/deleteMemberDue/{id}/{period}` | `MembershipFeeService.GetDues/DeleteDue` |
| Raporlar | `GET /api/reports/getCollectionSummary?date=`, `getMonthlyCollections?months=`, `getPendingDues` | `ReportService` |
| Haftalık takvim (ek) | `GET /api/sessions/getSessions?from=&to=` | `SessionService.GetSessions` |

Yeni dosyalar: `Services/ConflictException.cs`, `Services/SessionRegistrationService.cs`, `Services/ReportService.cs`,
`Controllers/ReportsController.cs`, `Models/SessionRegistration.cs`, `Models/CollectionTotals.cs`, `DTOs/ReportDtos.cs`,
`database/03_proje_eklentileri.sql`, `database/04_ornek_veriler.sql`, `database/05_turkce_gorunumler.sql`, `StudioManagement.slnx`.

---

## 4. İş kuralları ve alınan kararlar

**Silme kimlikle yapılır.** Aynı adlı iki üyeden biri silinirse yalnızca seçilen `id` silinir.

**Üye silme:** Üyenin ders türü seçimleri, oturum kayıtları ve aidatları da aynı transaction'da silinir
(`PostgresStudioRepository.DeleteMemberAsync`). Yarım silme kalmaz.

**Bağlı kaydı olan tanım silinmez (409 Conflict):**
| Silinmek istenen | Engelleyen durum | Kodun yeri |
|---|---|---|
| Salon | Salonda oturum var | `RoomService.Delete` |
| Eğitmen | Eğitmenin oturumu var | `TrainerService.Delete` |
| Ders türü | Bu derse ait oturum veya bu dersi seçmiş üye var | `LessonTypeService.Delete` |
| Oturum | Oturuma kayıtlı üye var | `SessionService.Delete` |

Servis kontrolü `ConflictException` fırlatır, `ApiExceptionFilter` bunu 409'a çevirir. Mesaj kullanıcıyı yönlendirir
(ör. "Önce bu oturumları başka bir salona taşıyın"). Veritabanındaki yabancı anahtarlar ikinci güvencedir:
servisten kaçan bir ihlal de 409 döner.

**Yanlış üye–oturum kaydını kaldırma:** `removeSessionMember` yalnızca `session_registrations` satırını siler.
Üye, oturum ve üyenin diğer kayıtları korunur.

**Raporlar:**
- *Tahsilat* = ödenmiş aidatlar, **ödeme tarihine** (`paid_at`) göre. *Bekleyen* = ödenmemiş aidatlar, **döneme** göre.
  Biri ödenmiş, biri bekleyen iki adet 1.000 TL aidat → tahsilat 1.000 TL, bekleyen 1.000 TL.
- Hafta pazartesi başlar. Gün sınırları İstanbul saatine göre hesaplanır, `paid_at` UTC saklanır.
- **Performans:** Toplamlar API belleğinde değil, veritabanında `SUM`/`COUNT` ile hesaplanır.
  Kısmi indeksler kullanılır: `paid_at WHERE is_paid`, `period WHERE NOT is_paid`. Kayıt sayısı artsa da API'ye
  yalnızca birkaç satır sonuç gelir.
- `paid_at`: bekliyor → ödendi geçişinde kaydedilir, tutar düzeltilince korunur, bekliyor yapılınca silinir.
  `CHECK (is_paid OR paid_at IS NULL)` kuralı vardır.

**Doğrulama:** Boş/kısa ad, negatif tutar, yanlış tarih/saat/dönem biçimi hem DTO attribute'larıyla hem serviste
reddedilir (400 ve açıklayıcı mesaj). Bulunamayan kayıt 404, çakışma 409, başarılı silme 204 döner.

**Üye silme akışı (yönergedeki örnekle aynı ad):** `MembersController.Delete` → `MemberService.DeleteMemberAsync`
→ `IStudioRepository.DeleteMemberAsync` → `PostgresStudioRepository.DeleteMemberAsync` (tek transaction, `async/await`).
Başlangıç projesindeki diğer metotlar senkron olduğu için onlara dokunulmadı.

---

## 5. Swagger'da deneme örnekleri

| İşlem | Gövde / adres | Beklenen |
|---|---|---|
| Salon ekle | `POST /api/rooms/createRoom` `{"name":"Salon 4"}` | 201 |
| Boş adla salon | `{"name":"  "}` | 400 |
| Oturumu olan salonu sil | `DELETE /api/rooms/deleteRoom/1` | 409 + mesaj |
| Oturuma üye ekle | `POST /api/sessions/addSessionMember/1` `{"memberId":5}` | 200, katılımcı listesi |
| Aynı üyeyi tekrar ekle | aynı istek | 409 |
| Yanlış kaydı kaldır | `DELETE /api/sessions/removeSessionMember/1/2` | 200, üye ve oturum durur |
| Aidatı ödendi yap | `PUT /api/members/updateMemberDue/2/2026-12` `{"amount":1800,"isPaid":true}` | 200, `paidAt` dolu |
| Hatalı aidatı sil | `DELETE /api/members/deleteMemberDue/2/2026-12` | 204 |
| Rapor | `GET /api/reports/getCollectionSummary` | hafta/ay tahsilat, bekleyen |

## 6. Sık takılınan yerler
- `dotnet` bulunamıyor: runtime değil **SDK 10** kurun, terminali yeniden açın.
- 5050 kullanımda: açık kalan API'yi durdurun.
- Swagger 404: `http` profiliyle (Development) çalıştırın.
- React'te ağ hatası: API açık mı, CORS'ta `http://localhost:5173` var mı (`appsettings.json`)?
- Postgres modunda "şema doğrulanamadı": üç SQL dosyasının da sırayla çalıştığını ve bağlantı bilgisini kontrol edin.
