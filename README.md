# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

Sakarya Üniversitesi **Web Programlama** dersi kapsamında geliştirilecek web uygulaması projesidir.

## Öğrenci ve Ders Bilgileri

| Alan | Bilgi |
| :--- | :--- |
| **Öğrenci Adı** | Bilal Nazari |
| **Öğrenci Numarası** | G231210553 |
| **Ders** | Web Programlama |
| **Ders Grubu** | 1B |
| **GitHub Bağlantısı** | https://github.com/nazaribilal/VeterinerKlinigiRandevuSistemi |

## Proje Açıklaması

**Veteriner Kliniği Randevu ve Hasta Takip Sistemi**, veteriner kliniklerinde hasta (evcil hayvan) kayıtlarının, hayvan sahiplerinin, veteriner hekimlerin, randevu planlamalarının ve muayene/aşı geçmişlerinin düzenli ve güvenli bir şekilde yönetilmesini amaçlayan web tabanlı bir uygulamadır.

Sistem ile;
- Hayvan sahiplerinin randevu oluşturması ve mevcut randevularını takip etmesi,
- Veteriner hekimlerin çalışma programlarını ve hasta muayene/tedavi kayıtlarını yönetmesi,
- Klinik yöneticilerinin hizmet, personel ve randevu süreçlerini merkezi olarak kontrol etmesi

hedeflenmektedir.

## Kullanılan Teknolojiler

- **Platform & Framework:** .NET 10, ASP.NET Core MVC
- **Programlama Dili:** C#
- **Veri Erişimi (ORM):** Entity Framework Core (Code First)
- **Veritabanı:** Microsoft SQL Server 2025 Express (Instance: `.\SQLEXPRESS`)
- **Veritabanı Yönetim Aracı:** SQL Server Management Studio (SSMS)
- **Kimlik Doğrulama ve Yetkilendirme:** ASP.NET Core Identity (`Admin`, `Veteriner`, `Uye` rolleri)
- **REST API & Dokümantasyon:** ASP.NET Core Web API, LINQ, DTO, Swashbuckle (OpenAPI / Swagger – Development ortamı)
- **MCP (Model Context Protocol):** `ModelContextProtocol.AspNetCore` (Streamable HTTP MCP Server)
- **Ön Yüz (Frontend):** HTML5, CSS3, Bootstrap 5, JavaScript, jQuery
- **Sürüm Kontrolü:** Git & GitHub
- **Geliştirme Ortamı:** Visual Studio / Antigravity

## Kurulum ve Çalıştırma

1. Depoyu klonlayın ve proje dizinine geçin.
2. Geliştirme ortamında SQL Server bağlantı dizesini `.NET User Secrets` üzerinden tanımlayın (kaynak kod veya `appsettings.json` içine gerçek şifre yazılmaz):
   ```powershell
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=.\SQLEXPRESS;Database=VeterinerKlinigiDb;Trusted_Connection=True;TrustServerCertificate=True;"
   ```
3. EF Core migration'larını uygulayın ve projeyi çalıştırın:
   ```powershell
   dotnet restore
   dotnet ef database update
   dotnet run
   ```
4. Uygulama yerelde açıldığında MVC arayüzüne `/` adresinden, Development ortamında Swagger UI arayüzüne `/swagger` adresinden erişebilirsiniz.

## Kullanıcı, Rol ve Şifre Yönetimi

- **Rol Bazlı Giriş (`/Account/Login`):** Giriş ekranında **Üye Girişi**, **Veteriner Girişi** ve **Admin Girişi** seçenekleri bulunur. Seçilen giriş türü sunucu tarafında kullanıcının gerçek ASP.NET Core Identity rolüyle doğrulanır; yanlış giriş türü seçimi yetki yükseltmez ve oturum açmaz. Üye kayıt bağlantısı (`/Account/Register`) yalnızca Üye Girişi bölümünde gösterilir ve her zaman `Uye` rolü atar.
- **Role Göre Navigasyon:** Anonim, Üye, Veteriner ve Admin kullanıcıları yalnızca kendi rollerine uygun menü bağlantılarını görür; gerçek erişim denetimi Controller/Action `[Authorize]` politikalarıyla uygulanır.
- **Admin Kullanıcı Yönetimi (`/KullaniciYonetimi`):** Yalnızca `Admin` rolüne açıktır. Yeni Üye, Veteriner (`KullaniciId` bağlantısı ve uzmanlık atamalarıyla atomik) ve Admin hesabı oluşturma, rol güncelleme, hesap pasifleştirme/aktifleştirme, tek seferlik geçici şifre oluşturma (`Cache-Control: no-store`) ve güvenli silme işlemlerini destekler. Mevcut parolalar hiçbir zaman görüntülenmez; son aktif Admin hesabının silinmesi, pasifleştirilmesi veya Admin rolünün kaldırılması engellenir.
- **Şifre Değiştirme (`/Account/ChangePassword`):** Giriş yapmış Üye, Veteriner ve Admin kullanıcıları mevcut şifrelerini doğrulayarak ASP.NET Core Identity `ChangePasswordAsync` üzerinden yalnızca kendi şifrelerini değiştirebilir.

## Veritabanı Modeli (ER Diyagramı)

Uygulama, ASP.NET Core Identity tabloları (`AspNetUsers`, `AspNetRoles`, `AspNetUserTokens` vb.) ile birlikte 12 domain tablosunu EF Core Code First yaklaşımıyla yönetir. Geçmiş randevu, aşı ve muayene kayıtlarının yanlışlıkla silinmemesi için kritik ilişkilerde `Restrict` silme davranışı ve eşzamanlı randevu güvenliği için filtrelenmiş benzersiz indeks + `sp_getapplock` kullanılır.

```mermaid
erDiagram
    AspNetUsers ||--o| EvcilHayvanSahipleri : "KullaniciId"
    AspNetUsers ||--o| Veterinerler : "KullaniciId"
    AspNetUsers ||--o{ AspNetUserTokens : "UserId (MCP SHA-256)"

    Klinikler ||--o{ Hizmetler : "KlinikId"
    Klinikler ||--o{ Veterinerler : "KlinikId"

    Veterinerler ||--o{ VeterinerUzmanliklar : "VeterinerId"
    Uzmanliklar ||--o{ VeterinerUzmanliklar : "UzmanlikId"

    Veterinerler ||--o{ VeterinerHizmetler : "VeterinerId"
    Hizmetler ||--o{ VeterinerHizmetler : "HizmetId"

    Veterinerler ||--o{ CalismaSaatleri : "VeterinerId"

    EvcilHayvanSahipleri ||--o{ EvcilHayvanlar : "EvcilHayvanSahibiId"
    EvcilHayvanlar ||--o{ AsiKayitlari : "EvcilHayvanId"
    EvcilHayvanlar ||--o{ Randevular : "EvcilHayvanId"

    Veterinerler ||--o{ Randevular : "VeterinerId"
    Hizmetler ||--o{ Randevular : "HizmetId"
    Randevular ||--o| MuayeneNotlari : "RandevuId"
```

## REST API Dokümantasyonu

REST API uçları, entity sınıflarını doğrudan dışarı açmadan ayrı DTO modelleri üzerinden çalışır ve randevu/aşı iş kuralları için MVC ve MCP ile paylaşılan ortak servis katmanını (`IRandevuServisi`, `IAsiTakvimiServisi`) kullanır.

- **Kimlik Doğrulama:** Cookie Authentication (`/Account/Login`); yetkisiz `/api/*` istekleri yönlendirme yerine JSON `401` / `403` döner.
- **CSRF Koruması:** Veri değiştiren (`POST` / `DELETE`) API uçlarında `GET /api/guvenlik/antiforgery-token` ile alınan `X-CSRF-TOKEN` başlığı zorunludur.
- **Swagger / OpenAPI:** Yalnızca `Development` ortamında `/swagger` adresinde etkindir (`Production` ortamında kapalıdır).

### REST API Uçları

| Metot | Endpoint | Yetki | Açıklama |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/klinikler` | Herkese açık | Aktif klinikleri listeler (`arama` filtresi destekler). |
| `GET` | `/api/klinikler/{id}` | Herkese açık | Klinik detayını döner (`404` yoksa). |
| `GET` | `/api/klinikler/{id}/hizmetler` | Herkese açık | Kliniğin hizmetlerini listeler (`minUcret`, `maxUcret`, `maxSureDakika`). |
| `GET` | `/api/veterinerler` | Herkese açık | Aktif veterinerleri listeler (`klinikId`, `uzmanlikId`, `hizmetId`). |
| `GET` | `/api/veterinerler/{id}` | Herkese açık | Veteriner detayını, uzmanlıklarını ve çalışma saatlerini döner. |
| `GET` | `/api/veterinerler/uygun` | Herkese açık | Seçilen hizmet ve tarihte uygun hekimleri ortak `IRandevuServisi` üzerinden gruplar (`hizmetId`, `tarih`). |
| `GET` | `/api/evcil-hayvanlar` | Giriş yapmış (`Uye`/`Veteriner`/`Admin`) | Rol kapsamındaki yetkili evcil hayvanları listeler (`tur`, `arama`). |
| `GET` | `/api/evcil-hayvanlar/{id}` | Giriş yapmış (IDOR korumalı) | Yetkili olunan evcil hayvan detayını döner. |
| `GET` | `/api/evcil-hayvanlar/{id}/asilar` | Giriş yapmış (IDOR korumalı) | Evcil hayvanın geçmiş, yaklaşan ve gecikmiş aşı takvimini döner (`yaklasanGun`). |
| `GET` | `/api/randevular` | Giriş yapmış | Rol kapsamındaki randevuları listeler (`durum`, `veterinerId`, `baslangic`, `bitis`). |
| `GET` | `/api/randevular/{id}` | Giriş yapmış (IDOR korumalı) | Randevu detayını döner. |
| `GET` | `/api/randevular/uygun-saatler` | Giriş yapmış | Seçilen hizmet, tarih ve isteğe bağlı veteriner için rezerve edilebilir saat dilimlerini döner. |
| `POST` | `/api/randevular` | Yalnız `Uye` + `X-CSRF-TOKEN` | Yeni randevu oluşturur (`201 Created`, çakışmada `409 Conflict`). |
| `POST` | `/api/randevular/{id}/onayla` | `Veteriner` / `Admin` + `X-CSRF-TOKEN` | Bekleyen randevuyu onaylar (çakışma kontrollü). |
| `POST` | `/api/randevular/{id}/reddet` | `Veteriner` / `Admin` + `X-CSRF-TOKEN` | Bekleyen randevuyu reddeder. |
| `POST` | `/api/randevular/{id}/iptal` | `Uye` (kendi) / `Admin` + `X-CSRF-TOKEN` | Randevuyu iptal eder (`Veteriner` rolüne `403`). |
| `POST` | `/api/randevular/{id}/tamamla` | `Veteriner` / `Admin` + `X-CSRF-TOKEN` | Onaylı randevuyu tamamlandı olarak işaretler. |
| `GET` | `/api/raporlar/hizmet-ciro` | Yalnız `Admin` | Hizmet bazlı durum dağılımı, gerçekleşen (`Tamamlandi`) ve beklenen (`Onaylandi`) ciro raporu. |
| `GET` | `/api/raporlar/veteriner-yogunluk` | Yalnız `Admin` | Veteriner bazlı durum dağılımı, gerçekleşen ve beklenen ciro raporu. |
| `GET` | `/api/guvenlik/antiforgery-token` | Giriş yapmış | Cookie oturumu için `X-CSRF-TOKEN` değerini döner. |
| `POST` | `/api/guvenlik/mcp-token` | Giriş yapmış + `X-CSRF-TOKEN` | 7 gün geçerli kişisel MCP Bearer erişim anahtarı üretir (`Cache-Control: no-store`). |
| `DELETE` | `/api/guvenlik/mcp-token` | Giriş yapmış + `X-CSRF-TOKEN` | Aktif MCP erişim anahtarını iptal eder (`204 No Content`). |

### Örnek REST API İsteği ve Yanıtı (`POST /api/randevular`)

**İstek (`Cookie` oturumu + `X-CSRF-TOKEN` başlığı):**
```http
POST /api/randevular HTTP/1.1
Content-Type: application/json
X-CSRF-TOKEN: <ANTIFORGERY_TOKEN>

{
  "evcilHayvanId": 1,
  "hizmetId": 2,
  "veterinerId": 3,
  "baslangicTarihSaat": "2026-12-20T10:30:00",
  "aciklama": "Yıllık kontrol muayenesi"
}
```

**Örnek Yanıt (`201 Created`):**
```json
{
  "id": 15,
  "evcilHayvanId": 1,
  "evcilHayvanAd": "Pamuk",
  "evcilHayvanTur": "Kedi",
  "hizmetId": 2,
  "hizmetAd": "Genel Muayene",
  "veterinerId": 3,
  "veterinerAdSoyad": "Vet. Hek. Ayşe Demir",
  "baslangicTarihSaat": "2026-12-20T10:30:00",
  "bitisTarihSaat": "2026-12-20T11:00:00",
  "sureDakika": 30,
  "ucret": 500.00,
  "durum": 1,
  "durumAdi": "Bekliyor",
  "aciklama": "Yıllık kontrol muayenesi"
}
```

## MCP (Model Context Protocol) Entegrasyonu

Uygulama, yapay zekâ asistanlarının ve MCP istemcilerinin (MCP Inspector, VS Code, Claude Desktop vb.) ortak iş mantığı servislerine (`IRandevuServisi`, `IAsiTakvimiServisi`) güvenli şekilde erişebilmesi için **Streamable HTTP** tabanlı bir MCP sunucusu içerir.

### Endpoint ve Kimlik Doğrulama

- **MCP Endpoint:** `POST /mcp` (Streamable HTTP)
- **Kimlik Doğrulama Şeması:** `McpBearer` (`Authorization: Bearer <KISISEL_MCP_TOKEN>`)
- `/mcp` ucu yalnızca `McpBearer` şemasını kabul eder; anonim istekler veya yalnızca tarayıcı çerezi (`Cookie`) gönderen istekler `401 Unauthorized` ile reddedilir.
- Kullanıcı kimliği ve rolleri istemci parametrelerinden alınmaz; sunucu tarafında doğrulanan `ClaimsPrincipal` bağlamından elde edilir.

### Kişisel MCP Erişim Anahtarı (Token) Akışı ve Güvenlik

1. Kullanıcı önce tarayıcı veya HTTP istemcisi üzerinden `/Account/Login` ile oturum açar.
2. `GET /api/guvenlik/antiforgery-token` ile `X-CSRF-TOKEN` değerini alır.
3. `POST /api/guvenlik/mcp-token` (oturum çerezi + `X-CSRF-TOKEN` başlığıyla) çağrılarak `vkmcp.<kullaniciId>.<gizliDeger>` biçiminde 32 bayt kriptografik rastgele erişim anahtarı üretilir.
4. `DELETE /api/guvenlik/mcp-token` çağrısı ile aktif anahtar anında iptal edilebilir.

**Güvenlik ilkeleri:**
- Erişim anahtarı **7 gün** geçerlidir ve oluşturulduğu anda kullanıcıya **yalnızca bir kez** gösterilir (`Cache-Control: no-store`).
- Veritabanında (`AspNetUserTokens`) ham anahtar saklanmaz; yalnızca **SHA-256 özeti** ve son geçerlilik tarihi tutulur, doğrulama sabit zamanlı (`CryptographicOperations.FixedTimeEquals`) yapılır.
- Aynı kullanıcı için aynı anda yalnızca bir aktif anahtar bulunur; yeni anahtar üretildiğinde önceki anahtar atomik olarak geçersiz kılınır.
- Kilitlenmiş hesaplar MCP erişimi alamaz; rol değişiklikleri bir sonraki istekte anında geçerli olur.

### MCP Araçları

| Araç Adı | Tür | Parametreler | Açıklama |
| :--- | :--- | :--- | :--- |
| `uygun_randevu_saatlerini_getir` | Okuma | `hizmetId` (`int`), `tarih` (`yyyy-MM-dd`), `veterinerId` (`int?`) | Klinik ve veteriner çalışma saatleri ile mevcut aktif randevulara göre uygun saat dilimlerini `IRandevuServisi` üzerinden listeler. |
| `asi_takvimi_getir` | Okuma | `evcilHayvanId` (`int?`), `hayvanAdi` (`string?`, max 80), `yaklasanGun` (`int`, 1–365, varsayılan 30) | Yetkili olunan evcil hayvanın geçmiş, yaklaşan ve gecikmiş aşı kayıtlarını `IAsiTakvimiServisi` üzerinden getirir (`evcilHayvanId` veya `hayvanAdi` zorunludur). |
| `randevularimi_listele` | Okuma | `durum` (`string?`), `veterinerId` (`int?`, yalnız Admin) | Kullanıcının rol kapsamına göre yetkili olduğu randevuları `IRandevuServisi` üzerinden listeler. |
| `randevu_olustur` | **Yazma** | `evcilHayvanId` (`int`), `hizmetId` (`int`), `veterinerId` (`int`), `baslangicTarihSaat` (`yyyy-MM-ddTHH:mm`), `klinikId` (`int?`), `aciklama` (`string?`, max 500) | Yalnızca `Uye` rolündeki kullanıcı adına kendi aktif hayvanı için `Bekliyor` durumunda randevu oluşturur; süre, ücret, çakışma ve `sp_getapplock` kuralları `IRandevuServisi` tarafından uygulanır. |

### Rol Bazlı Yetki Matrisi

| MCP Aracı | Üye (`Uye`) | Veteriner (`Veteriner`) | Admin (`Admin`) | Anonim / Yalnız Cookie |
| :--- | :--- | :--- | :--- | :--- |
| `uygun_randevu_saatlerini_getir` | İzinli | İzinli | İzinli | `401 Unauthorized` |
| `asi_takvimi_getir` | Yalnız kendi hayvanları | Yalnız kendisine atanmış `Bekliyor` / `Onaylandi` / `Tamamlandi` randevulu hayvanlar | Tüm hayvanlar | `401 Unauthorized` |
| `randevularimi_listele` | Yalnız kendi randevuları | Yalnız kendisine atanmış randevular | Tüm randevular | `401 Unauthorized` |
| `randevu_olustur` | Yalnız kendi aktif hayvanı | Yasak (`tools/list` içinde gizli, doğrudan çağrı reddedilir) | Yasak (`tools/list` içinde gizli, doğrudan çağrı reddedilir) | `401 Unauthorized` |

### MCP Inspector Bağlantı Örneği

1. Uygulamayı yerel ortamda çalıştırın (ör. `https://localhost:<PORT>` veya `http://localhost:<PORT>`).
2. MCP Inspector'da **Transport Type** olarak **Streamable HTTP** seçin.
3. **URL:** `http://localhost:<PORT>/mcp`
4. **Custom Headers** bölümüne aşağıdaki başlığı ekleyin:
   ```text
   Authorization: Bearer <KISISEL_MCP_TOKEN>
   ```
5. **Connect** ile bağlanın; `List Tools` ile rolünüze açık araçları görüntüleyip test edebilirsiniz.

### VS Code / Claude Desktop MCP Yapılandırma Örneği

```json
{
  "mcpServers": {
    "veteriner-klinigi": {
      "type": "http",
      "url": "http://localhost:5076/mcp",
      "headers": {
        "Authorization": "Bearer <KISISEL_MCP_TOKEN>"
      }
    }
  }
}
```

### Örnek MCP Araç Çağrısı ve Yanıtı (`randevu_olustur`)

**İstek (`POST /mcp`, `Authorization: Bearer <KISISEL_MCP_TOKEN>`):**
```json
{
  "jsonrpc": "2.0",
  "id": 1,
  "method": "tools/call",
  "params": {
    "name": "randevu_olustur",
    "arguments": {
      "evcilHayvanId": 1,
      "hizmetId": 2,
      "veterinerId": 3,
      "baslangicTarihSaat": "2026-12-20T10:30",
      "aciklama": "Yıllık kontrol muayenesi"
    }
  }
}
```

**Örnek Yanıt (araç JSON içeriği):**
```json
{
  "basarili": true,
  "hataKodu": "Yok",
  "mesaj": "Randevu talebiniz başarıyla oluşturuldu ve onay bekliyor.",
  "veri": {
    "id": 15,
    "evcilHayvanId": 1,
    "evcilHayvanAd": "Pamuk",
    "hizmetAd": "Genel Muayene",
    "veterinerAdSoyad": "Vet. Hek. Ayşe Demir",
    "baslangicTarihSaat": "2026-12-20T10:30:00",
    "bitisTarihSaat": "2026-12-20T11:00:00",
    "sureDakika": 30,
    "ucret": 500.00,
    "durum": "Bekliyor",
    "durumAdi": "Bekliyor"
  }
}
```

### Uygulama İçi AI Asistan (MCP Demo Arayüzü)

Uygulama, harici ücretli bir LLM aboneliğine ihtiyaç duymadan oturum açmış kullanıcıların (Üye, Veteriner, Admin) kendi panellerinden doğrudan MCP araçlarını Türkçe komutlarla deneyebilmesi için uygulama içi **AI Asistan** sohbet paneli sunar.

- **Şeffaflık:** Arayüzde açıkça belirtildiği gibi harici bir ücretli yapay zekâ modeli kullanmaz; kural tabanlı Türkçe komut çözümleyici (`IAsistanServisi` / `AsistanServisi`) ile sunucudaki mevcut 4 MCP aracını (`VeterinerKlinigiMcpTools`) ve gerçek SQL Server veritabanını çağırır.
- **Erişim:** Üye, Veteriner ve Admin panellerindeki **AI Asistan** butonundan veya ekranın sağ alt köşesindeki yüzen **AI Asistan** butonundan mobil ve masaüstünde açılabilir.
- **Güvenlik Mimarisi:**
  - Frontend / JavaScript tarafında hiçbir MCP Bearer token veya gizli anahtar tutulmaz.
  - Sohbet uçları (`POST /api/asistan/mesaj` ve `POST /api/asistan/randevu-onayla`) Cookie Authentication + `X-CSRF-TOKEN` (`[ValidateAntiForgeryToken]`) ile korunur; anonim istekler `401` döner.
  - Sunucu tarafında kullanıcının canlı Identity durumu (kilit kontrolü dahil) ve rolleri veritabanından doğrulanarak mevcut MCP araçlarının kendi rol/IDOR kuralları aynen işletilir.
  - Yazma işlemi (`randevu_olustur`) sohbet mesajıyla doğrudan çalıştırılmaz; yalnızca `Uye` rolü için önce uygunluk doğrulanarak bir **onay kartı** gösterilir ve kullanıcı **"Onayla ve Randevuyu Oluştur"** butonuna açıkça tıkladığında kayıt oluşturulur. Admin ve Veteriner kullanıcıları yazma aracını çalıştıramaz.

