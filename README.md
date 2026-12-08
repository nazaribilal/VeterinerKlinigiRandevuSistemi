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

## Kullanılması Planlanan Teknolojiler

- **Platform & Framework:** .NET 10, ASP.NET Core MVC
- **Programlama Dili:** C#
- **Veri Erişimi (ORM):** Entity Framework Core
- **Veritabanı:** Microsoft SQL Server 2025 Express (Instance: `.\SQLEXPRESS`)
- **Veritabanı Yönetim Aracı:** SQL Server Management Studio (SSMS)
- **Kimlik Doğrulama ve Yetkilendirme:** ASP.NET Core Identity
- **Ön Yüz (Frontend):** HTML5, CSS3, Bootstrap, JavaScript
- **Sürüm Kontrolü:** Git & GitHub
- **Geliştirme Ortamı:** Visual Studio / Antigravity

## Güvenlik ve Gizli Bilgiler

- Gerçek veritabanı şifreleri, API anahtarları, token'lar veya diğer gizli bilgiler GitHub deposuna kesinlikle gönderilmez.
- ASP.NET Core geliştirme ortamında hassas yapılandırma ayarları **.NET User Secrets** kullanılarak yerel olarak saklanır.
- Üretim ortamında gizli bilgiler **ortam değişkenleri (Environment Variables)** veya güvenli bir **secret yönetim sistemi** üzerinden yönetilir.
- Gerçek şifreler veya gizli bilgiler `appsettings.json`, `appsettings.Development.json`, kaynak kodları veya `README.md` içerisine yazılmaz.
- `appsettings.json` dosyasında yalnızca gizli bilgi içermeyen genel veya örnek ayarlar bulundurulur.
