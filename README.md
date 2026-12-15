# Petifor – Veteriner Kliniği Randevu ve Hasta Takip Sistemi

| | |
|---|---|
| **Proje başlığı** | Petifor – Veteriner Kliniği Randevu ve Hasta Takip Sistemi |
| **Öğrenci No** | G231210576 |
| **Adı Soyadı** | Mohammad alshawa |
| **Ders Grubu** | 2. Öğretim A grubu |
| **GitHub** | https://github.com/m7mdsh4w4/Petifor |

---

## 1. Projeye Genel Bakış

Petifor, ASP.NET Core MVC ile geliştirilmiş bir veteriner kliniği yönetim sistemidir. Sistem; kliniğin hizmetlerini ve çalışma saatlerini, veteriner hekimleri ve müsaitlik saatlerini, hayvan sahiplerini ve evcil hayvanlarını, aşı kayıtlarını ve randevuları yönetir.

Hayvan sahibi sisteme üye olur, evcil hayvanlarını kaydeder, hizmeti ve uygun hekimi seçerek randevu alır. Randevu **Beklemede** durumunda oluşur; Admin veya ilgili veteriner onaylar ya da reddeder. Tamamlanan randevu için veteriner muayene notu girer.

Uygulama ayrıca iki programatik arayüz sunar:

- **REST API**: LINQ ile filtreleme yapan, DTO döndüren uç noktalar. Randevu sayfasındaki boş saat listesi bu API'yi kullanır.
- **MCP sunucusu**: Bir yapay zekâ asistanının (Claude Desktop, VS Code, MCP Inspector vb.) çağırabileceği üç araç (`uygun_saatler`, `asi_takvimi`, `randevu_olustur`).

MVC sayfaları, REST API ve MCP araçları **aynı servis katmanını** (`AppointmentService`) kullanır; randevu çakışma kuralları tek yerde yazılmıştır.

## 2. Kullanılan Teknolojiler

- ASP.NET Core MVC (.NET 10), C#
- Entity Framework Core (Code First, Migration) ve LINQ
- PostgreSQL (Npgsql)
- ASP.NET Core Identity (rol bazlı yetkilendirme)
- Bootstrap 5, HTML5, CSS3, JavaScript, jQuery (jQuery Validation)
- ModelContextProtocol.AspNetCore (MCP C# SDK)

## 3. Roller ve Özellikler

**Admin** (`g231210576@sakarya.edu.tr`)
- Klinik çalışma saatlerini düzenler.
- Hizmet (ad, süre, ücret), veteriner, müşteri ve evcil hayvan kayıtlarında tam CRUD yapar.
- Tüm randevuları görür; onaylar, reddeder, tamamlar.
- Aşı kayıtlarını yönetir.

**Veteriner**
- Kendi panelinde bugünkü programını ve bekleyen randevularını görür.
- Kendi randevularını onaylar veya reddeder.
- Tamamlanan randevu için muayene notu girer.
- Kendi müsaitlik saatlerini günceller.
- Randevusu olan hayvanların aşı kayıtlarını görür ve ekler.

**Üye (hayvan sahibi)**
- Kayıt olur ve giriş yapar.
- Birden fazla evcil hayvan ekler (tür, ırk, doğum tarihi, kilo).
- Hizmet ve veteriner seçerek randevu alır, randevusunu düzenler veya iptal eder.
- Kendi hayvanlarının aşı geçmişini görür.

## 4. İş Kuralları

- **Randevu çakışma kontrolü** (`AppointmentService.ValidateSlotAsync`):
  - Hizmet süresi bitiş saatinin hesabına dahildir.
  - Randevu kliniğin çalışma saatleri ve veterinerin müsaitlik saatleri içinde olmalıdır.
  - Veteriner seçilen hizmeti vermelidir.
  - Geçmiş tarihe veya geçmiş saate randevu alınamaz.
  - Aynı veterinerin Beklemede veya Onaylı randevularıyla çakışılamaz (art arda randevular serbesttir).
- **Randevu durumları:** Beklemede → Onaylandı → Tamamlandı; ayrıca Reddedildi ve İptal Edildi.
- Randevunun tarihi gelmeden tamamlandı olarak işaretlenemez; tamamlarken muayene notu zorunludur.
- Randevusu olan bir kayıt silinemez; açık randevuları bozacak hizmet süresi, veteriner saati veya klinik saati değişikliği engellenir.
- Randevu oluşturulurken hizmet ücreti randevuya kopyalanır; sonradan fiyat değişse geçmiş randevu değişmez.

## 5. Yetkilendirme ve Veri Güvenliği

- Üç rol vardır: Admin, Veteriner, Üye. Denetleyiciler `[Authorize(Roles = ...)]` ile korunur.
- Bir üye adres çubuğunda id değiştirerek başka bir üyenin hayvanını veya randevusunu göremez: her sorgu kayıt sahibini giriş yapan kullanıcıyla karşılaştırır ve başkasına ait id için **404** döner.
- Veteriner yalnızca kendi randevularını görür; bir hayvanın aşı kayıtlarına yalnızca o hayvanla randevusu varsa erişir.
- Tüm POST formlarında anti-forgery token kullanılır.
- Doğrulama hem istemci tarafında (jQuery Validation) hem sunucu tarafında (`DataAnnotations` + `ModelState`) yapılır.
- Bağlantı dizesi depoda yoktur; User Secrets ile saklanır.

## 6. Veritabanı Modeli (ER Diyagramı)

`Customer` ve `Vet`, `ApplicationUser` sınıfından kalıtım alır (Table-Per-Hierarchy: tek `AspNetUsers` tablosu, `Discriminator` sütunu). `Service` ile `Vet` arasında çoktan çoğa ilişki vardır (ara tablo: `ServiceVet`).

```mermaid
erDiagram
    ApplicationUser ||--o| Customer : "kalıtım (TPH)"
    ApplicationUser ||--o| Vet : "kalıtım (TPH)"

    ApplicationUser {
        string Id PK
        string Name
        string Email
    }
    Vet {
        string Specialities
        time StartingHour
        time FinishingHour
    }
    Customer ||--o{ Pet : "sahiptir"
    Pet {
        int PetId PK
        string Name
        string Type
        string Breed
        date BirthDate
        double Weight
        string CustomerId FK
    }
    Pet ||--o{ VaccineRecord : "aşı kaydı"
    VaccineRecord {
        int VaccineRecordId PK
        string Name
        date DateGiven
        date NextDoseDate
        int PetId FK
    }
    Service }o--o{ Vet : "verir (ServiceVet)"
    Service {
        int ServiceId PK
        string Name
        double Duration
        int Price
    }
    Customer ||--o{ Appointment : "randevu alır"
    Vet ||--o{ Appointment : "randevuya bakar"
    Pet ||--o{ Appointment : "için"
    Service ||--o{ Appointment : "hizmeti"
    Appointment {
        int AppointmentId PK
        string Reason
        int Status
        date Date
        time StartingHour
        time FinishingHour
        int Price
        string ExamNote
    }
    Clinic {
        time StartingHour
        time FinishingHour
    }
```

## 7. Ekran Görüntüleri

### Genel
![Ekran 1 – Ana sayfa](docs/screenshots/01-ana-sayfa.png)
*Ekran 1 – Ana sayfa*

![Ekran 2 – Hizmetler (herkese açık)](docs/screenshots/02-hizmetler.png)
*Ekran 2 – Kliniğin hizmetleri, süreleri ve ücretleri*

![Ekran 3 – Kayıt ol](docs/screenshots/03-kayit-ol.png)
*Ekran 3 – Üyelik (kayıt) sayfası*

![Ekran 4 – Giriş](docs/screenshots/04-giris.png)
*Ekran 4 – Giriş sayfası*

![Ekran 5 – İstemci tarafı doğrulama](docs/screenshots/05-istemci-dogrulama.png)
*Ekran 5 – İstemci tarafı doğrulama: boş zorunlu alan, sayfa sunucuya gitmeden uyarı verir*

### Üye (hayvan sahibi)
![Ekran 6 – Evcil hayvanlarım](docs/screenshots/06-evcil-hayvanlarim.png)
*Ekran 6 – Üyenin evcil hayvanları*

![Ekran 7 – Randevu al](docs/screenshots/07-randevu-al.png)
*Ekran 7 – Randevu alma: boş saatler REST API'den (`/api/vets/available`) gelir*

![Ekran 8 – Randevularım](docs/screenshots/08-randevularim.png)
*Ekran 8 – Üyenin randevuları ve durumları*

![Ekran 9 – Başka kullanıcının verisine erişim engeli](docs/screenshots/09-baska-kullanici-engeli.png)
*Ekran 9 – Adres çubuğunda başka bir üyenin kayıt id'si denendiğinde 404 döner*

### Veteriner
![Ekran 10 – Veteriner paneli](docs/screenshots/10-vet-paneli.png)
*Ekran 10 – Veteriner paneli: bekleyen randevular ve bugünkü program*

![Ekran 11 – Muayene notu](docs/screenshots/11-muayene-notu.png)
*Ekran 11 – Tamamlanan randevu ve veterinerin girdiği muayene notu*

![Ekran 12 – Aşı kayıtları](docs/screenshots/12-asi-kayitlari.png)
*Ekran 12 – Evcil hayvanın aşı kayıtları (aşı adı, yapıldığı tarih, sonraki doz)*

### Admin
![Ekran 13 – Admin paneli](docs/screenshots/13-admin-paneli.png)
*Ekran 13 – Admin paneli: sayılar ve bugünkü randevular*

![Ekran 14 – Klinik çalışma saatleri](docs/screenshots/14-admin-klinik.png)
*Ekran 14 – Klinik çalışma saatleri*

![Ekran 15 – Hizmet yönetimi](docs/screenshots/15-admin-hizmetler.png)
*Ekran 15 – Hizmet yönetimi (CRUD)*

![Ekran 16 – Veteriner yönetimi](docs/screenshots/16-admin-veterinerler.png)
*Ekran 16 – Veteriner yönetimi (CRUD)*

![Ekran 17 – Müşteri yönetimi](docs/screenshots/17-admin-musteriler.png)
*Ekran 17 – Müşteri yönetimi*

## 8. REST API

API denetleyicileri `Controllers/Api` klasöründedir. Tüm uç noktalar entity yerine **DTO** döndürür ve filtreleme **LINQ** ile veritabanında yapılır. Tarayıcıdan giriş yapılmış oturumla çağrılır; giriş yapılmamışsa **401** döner.

| Metot | Uç nokta | Açıklama | Durum kodları |
|---|---|---|---|
| POST | `/api/auth/token` | E-posta ve şifre ile taşıyıcı (bearer) token üretir (MCP istemcileri için) | 200, 400, 401 |
| GET | `/api/vets` | Tüm veteriner hekimleri listeler | 200, 401 |
| GET | `/api/vets?serviceId=3` | Yalnızca seçilen hizmeti veren hekimleri listeler | 200, 401 |
| GET | `/api/vets/{id}` | Tek veteriner | 200, 404, 401 |
| GET | `/api/vets/available?serviceId=3&date=2026-12-21` | Seçilen tarihte, seçilen hizmet için uygun hekimleri ve boş başlangıç saatlerini getirir | 200, 400, 404, 401 |

### Örnek istek / cevap

**İstek**
```http
GET /api/vets/available?serviceId=3&date=2026-12-21
```

**Cevap – 200 OK**
```json
[
  {
    "vetId": "a8371fcd-8957-4398-8864-f172babac129",
    "vetName": "Ayse sonmez",
    "specialities": "Genel Muayene",
    "slots": ["11:00", "11:30", "12:00", "12:30", "13:00", "13:30", "14:00"]
  },
  {
    "vetId": "5cc117bc-08ae-461e-85df-1bcd2607e22e",
    "vetName": "Mustafa yilmaz",
    "specialities": "Cerrahi",
    "slots": ["09:00", "09:30", "10:00", "10:30"]
  }
]
```

**Hata örnekleri**
- Geçmiş tarih → `400 Bad Request`: `{ "message": "Geçmiş bir tarih seçilemez." }`
- Olmayan hizmet → `404 Not Found`: `{ "message": "Hizmet bulunamadı." }`
- Olmayan veteriner id → `404 Not Found`

![Ekran 18 – /api/vets](docs/screenshots/18-api-vets.png)
*Ekran 18 – `GET /api/vets` cevabı (DTO listesi)*

![Ekran 19 – /api/vets/available](docs/screenshots/19-api-available.png)
*Ekran 19 – `GET /api/vets/available` cevabı*

![Ekran 20 – 404 cevabı](docs/screenshots/20-api-404.png)
*Ekran 20 – Olmayan kayıt için `404 Not Found`*

![Ekran 21 – Sitenin API'yi kullanması](docs/screenshots/21-api-ag-sekmesi.png)
*Ekran 21 – Randevu sayfası, saat listesini `fetch` ile bu API'den alır (tarayıcı Ağ sekmesi, durum 200)*

## 9. MCP Sunucusu

MCP sunucusu aynı uygulamanın içinde `/mcp` adresinde çalışır (Streamable HTTP). Uç nokta **yetkilendirme ile korunur**: istek `Authorization: Bearer <token>` başlığı taşımalıdır, yoksa **401** döner. Token, `POST /api/auth/token` ile alınır. Araçlar giriş yapan kullanıcının kimliğini alır ve **yalnızca o kullanıcının verisini** döndürür.

| Araç | Parametreler | Ne yapar | Yazar mı? |
|---|---|---|---|
| `uygun_saatler` | `hizmetId`, `tarih` (yyyy-MM-dd) | O gün boş olan hekimleri ve başlangıç saatlerini listeler | Hayır |
| `asi_takvimi` | `hayvanAdi` | Kullanıcının kendi hayvanının geçmiş ve yaklaşan aşılarını döner | Hayır |
| `randevu_olustur` | `hayvanAdi`, `hizmetId`, `veterinerId`, `tarih`, `saat`, `sebep` | **Beklemede** durumunda randevu oluşturur; çakışma varsa nedenini açıklar | **Evet** |

Araçlar, MVC sayfaları ve REST API ile aynı `AppointmentService` sınıfını kullanır; çakışma ve çalışma saati kuralları tek yerde bulunur.

### Örnek çağrılar

`asi_takvimi` – `hayvanAdi = "Kuku"`
```json
[
  {
    "petName": "Kuku",
    "past":     [{ "vaccineName": "kuduz", "dateGiven": "2026-12-15", "nextDoseDate": "2026-12-22" }],
    "upcoming": [{ "vaccineName": "kuduz", "dateGiven": "2026-12-15", "nextDoseDate": "2026-12-22" }]
  }
]
```

`randevu_olustur` – başarılı
```json
{
  "appointmentId": 3,
  "petName": "Kuku",
  "serviceName": "Sac kesimi",
  "vetName": "Ayse sonmez",
  "date": "2026-12-20",
  "startTime": "12:00",
  "endTime": "14:00",
  "price": 600,
  "status": "Beklemede"
}
```

`randevu_olustur` – çakışma varsa araç `Randevu oluşturulamadı: <neden>` mesajını döner.

Başka kullanıcının hayvanı sorulduğunda (örneğin Admin token'ı ile `Kuku`): `'kuku' adında size ait bir evcil hayvan bulunamadı.`

### MCP Inspector ile test

```
npx @modelcontextprotocol/inspector
```
Transport: **Streamable HTTP**, URL: `https://localhost:7259/mcp`, başlık: `Authorization: Bearer <token>`.

![Ekran 22 – MCP araç listesi](docs/screenshots/22-mcp-arac-listesi.png)
*Ekran 22 – MCP Inspector'da sunucunun sunduğu üç araç*

![Ekran 23 – uygun_saatler](docs/screenshots/23-mcp-uygun-saatler.png)
*Ekran 23 – `uygun_saatler` çağrısı ve cevabı*

![Ekran 24 – asi_takvimi](docs/screenshots/24-mcp-asi-takvimi.png)
*Ekran 24 – `asi_takvimi` çağrısı ve cevabı*

![Ekran 25 – randevu_olustur](docs/screenshots/25-mcp-randevu-olustur.png)
*Ekran 25 – `randevu_olustur` ile Beklemede randevu oluşturma*

![Ekran 26 – Çakışma açıklaması](docs/screenshots/26-mcp-cakisma.png)
*Ekran 26 – Aynı saate tekrar randevu denendiğinde çakışma nedeninin açıklanması*

![Ekran 27 – Yetki kontrolü](docs/screenshots/27-mcp-yetki.png)
*Ekran 27 – Başka bir kullanıcının token'ı ile aynı hayvan sorulduğunda "bulunamadı" cevabı*

## 10. Kurulum

1. Depoyu klonlayın ve PostgreSQL'in çalıştığından emin olun.
2. Bağlantı dizesini **User Secrets** ile verin (depoda parola yoktur):
   ```
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Database=petifor;Username=<kullanici>;Password=<parola>"
   ```
3. Veritabanını oluşturun:
   ```
   dotnet ef database update
   ```
4. Uygulamayı çalıştırın:
   ```
   dotnet run
   ```
   İlk çalıştırmada roller, klinik ve Admin hesabı otomatik oluşturulur.
5. Admin girişi: `g231210576@sakarya.edu.tr` / `sau`

## 11. Proje Yapısı

```
Controllers/        MVC denetleyicileri
Controllers/Api/    REST API denetleyicileri
Dtos/               API ve MCP için DTO sınıfları
Mcp/                MCP araçları
Models/             Varlıklar ve enum'lar
Services/           AppointmentService (iş kuralları)
ViewModels/         Form modelleri
Views/              Razor görünümleri
Data/               DbContext, migration'lar, seed
```
