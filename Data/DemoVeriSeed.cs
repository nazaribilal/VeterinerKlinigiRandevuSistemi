using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiRandevuSistemi.Models.Entities;

namespace VeterinerKlinigiRandevuSistemi.Data;

public static class DemoVeriSeed
{
    private sealed record KlinikTanimi(
        string Ad,
        string Adres,
        string Telefon,
        string? Eposta,
        TimeSpan AcilisSaati,
        TimeSpan KapanisSaati,
        string CalismaGunleri,
        string Aciklama);

    private sealed record UzmanlikTanimi(string Ad, string Aciklama);

    private sealed record HizmetTanimi(
        string KlinikAdi,
        string Ad,
        string Aciklama,
        int SureDakika,
        decimal Ucret);

    private sealed record VardiyaTanimi(DayOfWeek Gun, TimeSpan Baslangic, TimeSpan Bitis);

    private sealed record VeterinerTanimi(
        string KlinikAdi,
        string Unvan,
        string Ad,
        string Soyad,
        string Telefon,
        string IletisimEposta,
        string LisansNo,
        string[] UzmanlikAdlari,
        string[] HizmetAdlari,
        VardiyaTanimi[] Vardiyalar);

    private static readonly KlinikTanimi[] OrnekKlinikler =
    [
        new(
            "Serdivan Pati Veteriner Kliniği",
            "Arabacıalanı Mah. Mehmet Akif Ersoy Cad. No:42, Serdivan / Sakarya",
            "0264 211 45 10",
            "iletisim@serdivanpati.example",
            new TimeSpan(8, 30, 0),
            new TimeSpan(19, 30, 0),
            "Pazartesi - Cumartesi",
            "Genel muayene, koruyucu aşılama ve diş sağlığı hizmetleri sunan modern klinik."),
        new(
            "Adapazarı Merkez Veteriner Kliniği",
            "Cumhuriyet Mah. Atatürk Bulvarı No:118, Adapazarı / Sakarya",
            "0264 277 62 20",
            "iletisim@adapazarimerkezvet.example",
            new TimeSpan(9, 0, 0),
            new TimeSpan(19, 0, 0),
            "Pazartesi - Cumartesi",
            "Cerrahi operasyonlar, ortopedi ve kapsamlı klinik takip hizmetleri."),
        new(
            "Sapanca Doğa Veteriner Kliniği",
            "Rüstempaşa Mah. Bağdat Cad. No:27, Sapanca / Sakarya",
            "0264 582 34 30",
            "iletisim@sapancadogavet.example",
            new TimeSpan(9, 0, 0),
            new TimeSpan(18, 0, 0),
            "Pazartesi - Cuma",
            "Evcil hayvan koruyucu hekimlik, parazit takibi ve dermatoloji kliniği.")
    ];

    private static readonly UzmanlikTanimi[] OrnekUzmanliklar =
    [
        new("İç Hastalıkları ve Genel Muayene", "Kedi ve köpeklerde rutin sağlık kontrolü, tanı ve dahiliye takibi."),
        new("Aşılama ve Koruyucu Hekimlik", "Yıllık aşı takvimi planlaması, kuduz/karma aşı ve iç-dış parazit koruma."),
        new("Cerrahi ve Ortopedi", "Kısırlaştırma, yumuşak doku cerrahisi ve ortopedik müdahaleler."),
        new("Diş Sağlığı ve Dermatoloji", "Ağız-diş bakımı, diş taşı temizliği ve cilt hastalıkları tedavisi.")
    ];

    private static readonly HizmetTanimi[] OrnekHizmetler =
    [
        new("Serdivan Pati Veteriner Kliniği", "Genel Muayene", "Kapsamlı fiziksel muayene, ateş-nabız ölçümü ve genel sağlık değerlendirmesi.", 30, 500m),
        new("Serdivan Pati Veteriner Kliniği", "Karma Aşı Uygulaması", "Kedi ve köpekler için koruyucu karma aşı uygulaması ve takip kaydı.", 20, 650m),
        new("Serdivan Pati Veteriner Kliniği", "Diş Taşı Temizliği", "Ultrasonik cihaz ile diş taşı temizliği ve ağız sağlığı kontrolü.", 45, 1400m),

        new("Adapazarı Merkez Veteriner Kliniği", "Genel Muayene", "Detaylı klinik muayene ve koruyucu sağlık danışmanlığı.", 30, 480m),
        new("Adapazarı Merkez Veteriner Kliniği", "Kısırlaştırma Operasyonu", "Pre-operatif kontrol dahil steril ortamda kısırlaştırma cerrahisi.", 60, 3200m),
        new("Adapazarı Merkez Veteriner Kliniği", "Yumuşak Doku Cerrahisi", "Kitle alımı, yara onarımı ve yumuşak doku cerrahi işlemleri.", 60, 2800m),

        new("Sapanca Doğa Veteriner Kliniği", "Genel Muayene", "Rutin hasta kontrolü, kilo takibi ve beslenme değerlendirmesi.", 30, 450m),
        new("Sapanca Doğa Veteriner Kliniği", "Kuduz ve Parazit Aşı Paketi", "Yıllık kuduz aşısı ile iç-dış parazit koruyucu uygulaması.", 25, 550m),
        new("Sapanca Doğa Veteriner Kliniği", "Dermatoloji Kontrolü", "Tüy dökülmesi, alerji ve cilt enfeksiyonları için muayene ve tedavi planı.", 30, 600m)
    ];

    private static readonly VeterinerTanimi[] OrnekVeterinerler =
    [
        new(
            "Serdivan Pati Veteriner Kliniği",
            "Vet. Hek.",
            "Ayşe",
            "Demir",
            "0532 410 11 01",
            "hekim.ayse@serdivanpati.example",
            "TR-54-1001",
            ["İç Hastalıkları ve Genel Muayene", "Aşılama ve Koruyucu Hekimlik", "Diş Sağlığı ve Dermatoloji"],
            ["Genel Muayene", "Karma Aşı Uygulaması", "Diş Taşı Temizliği"],
            [
                new(DayOfWeek.Monday, new(9, 0, 0), new(17, 0, 0)),
                new(DayOfWeek.Tuesday, new(9, 0, 0), new(17, 0, 0)),
                new(DayOfWeek.Wednesday, new(9, 0, 0), new(17, 0, 0)),
                new(DayOfWeek.Thursday, new(9, 0, 0), new(17, 0, 0)),
                new(DayOfWeek.Friday, new(9, 0, 0), new(17, 0, 0)),
                new(DayOfWeek.Saturday, new(10, 0, 0), new(15, 0, 0))
            ]),
        new(
            "Adapazarı Merkez Veteriner Kliniği",
            "Uzm. Vet. Hek.",
            "Selin",
            "Yılmaz",
            "0532 410 22 02",
            "hekim.selin@adapazarimerkezvet.example",
            "TR-54-1002",
            ["Cerrahi ve Ortopedi", "İç Hastalıkları ve Genel Muayene"],
            ["Genel Muayene", "Kısırlaştırma Operasyonu", "Yumuşak Doku Cerrahisi"],
            [
                new(DayOfWeek.Monday, new(9, 30, 0), new(18, 0, 0)),
                new(DayOfWeek.Tuesday, new(9, 30, 0), new(18, 0, 0)),
                new(DayOfWeek.Wednesday, new(9, 30, 0), new(18, 0, 0)),
                new(DayOfWeek.Thursday, new(9, 30, 0), new(18, 0, 0)),
                new(DayOfWeek.Friday, new(9, 30, 0), new(18, 0, 0)),
                new(DayOfWeek.Saturday, new(10, 0, 0), new(15, 0, 0))
            ]),
        new(
            "Sapanca Doğa Veteriner Kliniği",
            "Vet. Hek.",
            "Kerem",
            "Arslan",
            "0532 410 33 03",
            "hekim.kerem@sapancadogavet.example",
            "TR-54-1003",
            ["Aşılama ve Koruyucu Hekimlik", "Diş Sağlığı ve Dermatoloji"],
            ["Genel Muayene", "Kuduz ve Parazit Aşı Paketi", "Dermatoloji Kontrolü"],
            [
                new(DayOfWeek.Monday, new(9, 30, 0), new(17, 30, 0)),
                new(DayOfWeek.Tuesday, new(9, 30, 0), new(17, 30, 0)),
                new(DayOfWeek.Wednesday, new(9, 30, 0), new(17, 30, 0)),
                new(DayOfWeek.Thursday, new(9, 30, 0), new(17, 30, 0)),
                new(DayOfWeek.Friday, new(9, 30, 0), new(17, 30, 0))
            ])
    ];

    public static async Task SeedAsync(IServiceProvider serviceProvider, CancellationToken cancellationToken = default)
    {
        using var scope = serviceProvider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DemoVeriSeed");

        // 1. Klinikler (idempotent: Ada göre kontrol edilir, mevcut kullanıcı verilerine dokunulmaz)
        var klinikSozlugu = new Dictionary<string, Klinik>(StringComparer.OrdinalIgnoreCase);
        var mevcutKlinikler = await dbContext.Klinikler.ToListAsync(cancellationToken);
        foreach (var k in mevcutKlinikler)
        {
            klinikSozlugu[k.Ad] = k;
        }

        var eklenenKlinik = 0;
        foreach (var tanim in OrnekKlinikler)
        {
            if (klinikSozlugu.ContainsKey(tanim.Ad))
            {
                continue;
            }

            var yeni = new Klinik
            {
                Ad = tanim.Ad,
                Adres = tanim.Adres,
                Telefon = tanim.Telefon,
                Eposta = tanim.Eposta,
                AcilisSaati = tanim.AcilisSaati,
                KapanisSaati = tanim.KapanisSaati,
                CalismaGunleri = tanim.CalismaGunleri,
                Aciklama = tanim.Aciklama,
                AktifMi = true
            };
            dbContext.Klinikler.Add(yeni);
            klinikSozlugu[yeni.Ad] = yeni;
            eklenenKlinik++;
        }

        if (eklenenKlinik > 0)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        // 2. Uzmanlık Alanları (idempotent: Ada göre kontrol edilir)
        var uzmanlikSozlugu = new Dictionary<string, Uzmanlik>(StringComparer.OrdinalIgnoreCase);
        var mevcutUzmanliklar = await dbContext.Uzmanliklar.ToListAsync(cancellationToken);
        foreach (var u in mevcutUzmanliklar)
        {
            uzmanlikSozlugu[u.Ad] = u;
        }

        var eklenenUzmanlik = 0;
        foreach (var tanim in OrnekUzmanliklar)
        {
            if (uzmanlikSozlugu.ContainsKey(tanim.Ad))
            {
                continue;
            }

            var yeni = new Uzmanlik
            {
                Ad = tanim.Ad,
                Aciklama = tanim.Aciklama
            };
            dbContext.Uzmanliklar.Add(yeni);
            uzmanlikSozlugu[yeni.Ad] = yeni;
            eklenenUzmanlik++;
        }

        if (eklenenUzmanlik > 0)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        // 3. Hizmetler (idempotent: KlinikId + Ad benzersiz anahtarına göre kontrol edilir)
        var mevcutHizmetler = await dbContext.Hizmetler.ToListAsync(cancellationToken);
        var hizmetSozlugu = new Dictionary<(int KlinikId, string Ad), Hizmet>();
        foreach (var h in mevcutHizmetler)
        {
            hizmetSozlugu[(h.KlinikId, h.Ad.ToLowerInvariant())] = h;
        }

        var eklenenHizmet = 0;
        foreach (var tanim in OrnekHizmetler)
        {
            if (!klinikSozlugu.TryGetValue(tanim.KlinikAdi, out var klinik))
            {
                continue;
            }

            var anahtar = (klinik.Id, tanim.Ad.ToLowerInvariant());
            if (hizmetSozlugu.ContainsKey(anahtar))
            {
                continue;
            }

            var yeni = new Hizmet
            {
                KlinikId = klinik.Id,
                Ad = tanim.Ad,
                Aciklama = tanim.Aciklama,
                SureDakika = tanim.SureDakika,
                Ucret = tanim.Ucret,
                AktifMi = true
            };
            dbContext.Hizmetler.Add(yeni);
            hizmetSozlugu[anahtar] = yeni;
            eklenenHizmet++;
        }

        if (eklenenHizmet > 0)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        // 4. Veterinerler (idempotent: LisansNo veya IletisimEposta ile kontrol edilir; Identity hesabı OLUŞTURULMAZ)
        var mevcutVeterinerler = await dbContext.Veterinerler.ToListAsync(cancellationToken);
        var eklenenVeteriner = 0;
        var eklenenVetUzmanlik = 0;
        var eklenenVetHizmet = 0;
        var eklenenCalismaSaati = 0;

        foreach (var tanim in OrnekVeterinerler)
        {
            if (!klinikSozlugu.TryGetValue(tanim.KlinikAdi, out var klinik))
            {
                continue;
            }

            var vet = mevcutVeterinerler.FirstOrDefault(v =>
                string.Equals(v.LisansNo, tanim.LisansNo, StringComparison.OrdinalIgnoreCase)
                || string.Equals(v.Eposta, tanim.IletisimEposta, StringComparison.OrdinalIgnoreCase));

            if (vet is null)
            {
                vet = new Veteriner
                {
                    KlinikId = klinik.Id,
                    KullaniciId = null, // Kullanıcı hesabı veya giriş bilgisi üretilmez.
                    Unvan = tanim.Unvan,
                    Ad = tanim.Ad,
                    Soyad = tanim.Soyad,
                    Telefon = tanim.Telefon,
                    Eposta = tanim.IletisimEposta,
                    LisansNo = tanim.LisansNo,
                    AktifMi = true
                };
                dbContext.Veterinerler.Add(vet);
                await dbContext.SaveChangesAsync(cancellationToken);
                mevcutVeterinerler.Add(vet);
                eklenenVeteriner++;
            }

            // 5. Veteriner - Uzmanlık ilişkileri
            var mevcutVetUzmIdleri = await dbContext.VeterinerUzmanliklar
                .AsNoTracking()
                .Where(vu => vu.VeterinerId == vet.Id)
                .Select(vu => vu.UzmanlikId)
                .ToListAsync(cancellationToken);
            var vetUzmSet = mevcutVetUzmIdleri.ToHashSet();

            foreach (var uzmAd in tanim.UzmanlikAdlari)
            {
                if (uzmanlikSozlugu.TryGetValue(uzmAd, out var uzm) && vetUzmSet.Add(uzm.Id))
                {
                    dbContext.VeterinerUzmanliklar.Add(new VeterinerUzmanlik
                    {
                        VeterinerId = vet.Id,
                        UzmanlikId = uzm.Id
                    });
                    eklenenVetUzmanlik++;
                }
            }

            // 6. Veteriner - Hizmet ilişkileri (aynı klinikteki hizmetler)
            var mevcutVetHizIdleri = await dbContext.VeterinerHizmetler
                .AsNoTracking()
                .Where(vh => vh.VeterinerId == vet.Id)
                .Select(vh => vh.HizmetId)
                .ToListAsync(cancellationToken);
            var vetHizSet = mevcutVetHizIdleri.ToHashSet();

            foreach (var hizAd in tanim.HizmetAdlari)
            {
                var hizAnahtar = (vet.KlinikId, hizAd.ToLowerInvariant());
                if (hizmetSozlugu.TryGetValue(hizAnahtar, out var hiz) && vetHizSet.Add(hiz.Id))
                {
                    dbContext.VeterinerHizmetler.Add(new VeterinerHizmet
                    {
                        VeterinerId = vet.Id,
                        HizmetId = hiz.Id
                    });
                    eklenenVetHizmet++;
                }
            }

            // 7. Veteriner Çalışma Saatleri (çakışmasız ve mükerrersiz kontrol)
            var mevcutSaatler = await dbContext.CalismaSaatleri
                .AsNoTracking()
                .Where(c => c.VeterinerId == vet.Id)
                .ToListAsync(cancellationToken);

            foreach (var vardiya in tanim.Vardiyalar)
            {
                var cakisiyorMu = mevcutSaatler.Any(m =>
                    m.Gun == vardiya.Gun
                    && m.BaslangicSaati < vardiya.Bitis
                    && m.BitisSaati > vardiya.Baslangic);

                if (!cakisiyorMu)
                {
                    var yeniSaat = new CalismaSaati
                    {
                        VeterinerId = vet.Id,
                        Gun = vardiya.Gun,
                        BaslangicSaati = vardiya.Baslangic,
                        BitisSaati = vardiya.Bitis,
                        AktifMi = true
                    };
                    dbContext.CalismaSaatleri.Add(yeniSaat);
                    mevcutSaatler.Add(yeniSaat);
                    eklenenCalismaSaati++;
                }
            }

            await dbContext.SaveChangesAsync(cancellationToken);
        }

        if (eklenenKlinik + eklenenUzmanlik + eklenenHizmet + eklenenVeteriner + eklenenVetUzmanlik + eklenenVetHizmet + eklenenCalismaSaati > 0)
        {
            logger.LogInformation(
                "Örnek klinik verileri eklendi: Klinik={Klinik}, Uzmanlik={Uzmanlik}, Hizmet={Hizmet}, Veteriner={Veteriner}, VetUzmanlik={VetUzm}, VetHizmet={VetHiz}, CalismaSaati={Saat}",
                eklenenKlinik, eklenenUzmanlik, eklenenHizmet, eklenenVeteriner, eklenenVetUzmanlik, eklenenVetHizmet, eklenenCalismaSaati);
        }
    }
}
