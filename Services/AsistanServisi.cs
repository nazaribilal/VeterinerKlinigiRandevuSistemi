using System.Globalization;
using System.Security.Claims;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol;
using VeterinerKlinigiRandevuSistemi.Data;
using VeterinerKlinigiRandevuSistemi.Mcp;
using VeterinerKlinigiRandevuSistemi.Models.Dtos.Api;
using VeterinerKlinigiRandevuSistemi.Models.Identity;
using VeterinerKlinigiRandevuSistemi.Security;

namespace VeterinerKlinigiRandevuSistemi.Services;

public partial class AsistanServisi : IAsistanServisi
{
    private static readonly CultureInfo TrCulture = CultureInfo.GetCultureInfo("tr-TR");

    private static readonly Dictionary<string, int> TurkceAylar = new(StringComparer.OrdinalIgnoreCase)
    {
        ["ocak"] = 1,
        ["subat"] = 2,
        ["mart"] = 3,
        ["nisan"] = 4,
        ["mayis"] = 5,
        ["haziran"] = 6,
        ["temmuz"] = 7,
        ["agustos"] = 8,
        ["eylul"] = 9,
        ["ekim"] = 10,
        ["kasim"] = 11,
        ["aralik"] = 12
    };

    private static readonly Dictionary<string, DayOfWeek> TurkceGunler = new(StringComparer.OrdinalIgnoreCase)
    {
        ["pazartesi"] = DayOfWeek.Monday,
        ["sali"] = DayOfWeek.Tuesday,
        ["carsamba"] = DayOfWeek.Wednesday,
        ["persembe"] = DayOfWeek.Thursday,
        ["cuma"] = DayOfWeek.Friday,
        ["cumartesi"] = DayOfWeek.Saturday,
        ["pazar"] = DayOfWeek.Sunday
    };

    private readonly VeterinerKlinigiMcpTools _mcpTools;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IAsiTakvimiServisi _asiTakvimiServisi;
    private readonly ApplicationDbContext _dbContext;

    public AsistanServisi(
        VeterinerKlinigiMcpTools mcpTools,
        UserManager<ApplicationUser> userManager,
        IAsiTakvimiServisi asiTakvimiServisi,
        ApplicationDbContext dbContext)
    {
        _mcpTools = mcpTools;
        _userManager = userManager;
        _asiTakvimiServisi = asiTakvimiServisi;
        _dbContext = dbContext;
    }

    public async Task<ServisSonucu<AsistanMesajYanitiDto>> MesajIsleAsync(
        string kullaniciId,
        string mesaj,
        CancellationToken cancellationToken = default)
    {
        var kimlikSonucu = await SunucuMcpPrincipalOlusturAsync(kullaniciId);
        if (!kimlikSonucu.BasariliMi)
        {
            return ServisSonucu<AsistanMesajYanitiDto>.Hata(kimlikSonucu.HataKodu, kimlikSonucu.Mesaj);
        }

        var (principal, kapsam) = kimlikSonucu.Veri;
        var temizMesaj = (mesaj ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(temizMesaj))
        {
            return ServisSonucu<AsistanMesajYanitiDto>.Hata(
                ServisHataKodu.Dogrulama,
                "Lütfen bir soru veya komut yazınız.");
        }

        var norm = Normalle(temizMesaj);

        // 1. Randevu oluşturma talebi (YALNIZCA ön izleme ve açık onay kartı üretir; asla doğrudan yazmaz!)
        if (RandevuOlusturmaNiyetiMi(norm))
        {
            var yanit = await RandevuOlusturmaOnIzleAsync(kullaniciId, principal, kapsam, temizMesaj, norm, cancellationToken);
            return ServisSonucu<AsistanMesajYanitiDto>.Basari(yanit);
        }

        // 2. Aşı takvimi sorgusu -> asi_takvimi_getir
        if (AsiTakvimiNiyetiMi(norm))
        {
            var yanit = await AsiTakvimiSorgulaAsync(kullaniciId, principal, kapsam, temizMesaj, norm, cancellationToken);
            return ServisSonucu<AsistanMesajYanitiDto>.Basari(yanit);
        }

        // 3. Uygun randevu saatleri sorgusu -> uygun_randevu_saatlerini_getir
        if (UygunSaatNiyetiMi(norm))
        {
            var yanit = await UygunSaatSorgulaAsync(principal, kapsam, temizMesaj, norm, cancellationToken);
            return ServisSonucu<AsistanMesajYanitiDto>.Basari(yanit);
        }

        // 4. Mevcut randevuları listeleme -> randevularimi_listele
        if (RandevuListelemeNiyetiMi(norm))
        {
            var yanit = await RandevuListeleSorgulaAsync(principal, kapsam, norm, cancellationToken);
            return ServisSonucu<AsistanMesajYanitiDto>.Basari(yanit);
        }

        // 5. Yardım / selamlama / desteklenen komutlar
        return ServisSonucu<AsistanMesajYanitiDto>.Basari(YardimYanitiOlustur(kapsam));
    }

    public async Task<ServisSonucu<AsistanMesajYanitiDto>> RandevuOnaylaVeOlusturAsync(
        string kullaniciId,
        AsistanRandevuOnayIstegiDto istek,
        CancellationToken cancellationToken = default)
    {
        if (!istek.Onaylandi)
        {
            return ServisSonucu<AsistanMesajYanitiDto>.Hata(
                ServisHataKodu.Dogrulama,
                "Randevu oluşturma işlemi için açık onayınız gereklidir.");
        }

        var kimlikSonucu = await SunucuMcpPrincipalOlusturAsync(kullaniciId);
        if (!kimlikSonucu.BasariliMi)
        {
            return ServisSonucu<AsistanMesajYanitiDto>.Hata(kimlikSonucu.HataKodu, kimlikSonucu.Mesaj);
        }

        var (principal, _) = kimlikSonucu.Veri;

        // Sunucu tarafı rol güvenliği: Admin ve Veteriner hiçbir koşulda randevu_olustur çalıştıramaz.
        if (!principal.IsInRole(Roller.Uye)
            || principal.IsInRole(Roller.Admin)
            || principal.IsInRole(Roller.Veteriner))
        {
            return ServisSonucu<AsistanMesajYanitiDto>.Hata(
                ServisHataKodu.Yetkisiz,
                "Randevu oluşturma (randevu_olustur) aracı yalnızca Üye rolündeki kullanıcılar için etkindir.");
        }

        try
        {
            var mcpSonuc = await _mcpTools.RandevuOlustur(
                istek.EvcilHayvanId,
                istek.HizmetId,
                istek.VeterinerId,
                istek.BaslangicTarihSaat,
                istek.KlinikId,
                istek.Aciklama,
                principal,
                cancellationToken);

            if (!mcpSonuc.Basarili || mcpSonuc.Veri is null)
            {
                return ServisSonucu<AsistanMesajYanitiDto>.Basari(new AsistanMesajYanitiDto
                {
                    BasariliMi = false,
                    KullanilanMcpAraci = "randevu_olustur",
                    Yanit = $"Randevu oluşturulamadı: {mcpSonuc.Mesaj}",
                    OnerilenKomutlar = RolOnerileri(RandevuErisimKapsami.Uye)
                });
            }

            var r = mcpSonuc.Veri;
            var metin = new StringBuilder();
            metin.AppendLine("Randevunuz başarıyla oluşturuldu (Durum: Bekliyor):");
            metin.AppendLine($"• Randevu No: #{r.Id}");
            metin.AppendLine($"• Evcil Hayvan: {r.EvcilHayvanAd} ({r.EvcilHayvanTur})");
            metin.AppendLine($"• Klinik: {r.KlinikAd}");
            metin.AppendLine($"• Hizmet: {r.HizmetAd} ({r.SureDakika} dk · {r.Ucret:N2} TL)");
            metin.AppendLine($"• Veteriner: {r.VeterinerAdSoyad}");
            metin.AppendLine($"• Tarih / Saat: {r.BaslangicTarihSaat:dd.MM.yyyy HH:mm} - {r.BitisTarihSaat:HH:mm}");
            if (!string.IsNullOrWhiteSpace(r.Aciklama))
            {
                metin.AppendLine($"• Not: {r.Aciklama}");
            }

            return ServisSonucu<AsistanMesajYanitiDto>.Basari(new AsistanMesajYanitiDto
            {
                BasariliMi = true,
                KullanilanMcpAraci = "randevu_olustur",
                Yanit = metin.ToString().Trim(),
                OnerilenKomutlar = ["Mevcut randevularımı listele", "Pamuk'un aşı takvimini göster"]
            });
        }
        catch (McpException ex)
        {
            return ServisSonucu<AsistanMesajYanitiDto>.Hata(
                ServisHataKodu.Yetkisiz,
                ex.Message);
        }
    }

    private async Task<AsistanMesajYanitiDto> AsiTakvimiSorgulaAsync(
        string kullaniciId,
        ClaimsPrincipal principal,
        RandevuErisimKapsami kapsam,
        string hamMesaj,
        string norm,
        CancellationToken cancellationToken)
    {
        var yaklasanGun = YaklasanGunAyristir(norm);
        var acikHayvanId = SayiEtiketiAyristir(norm, "hayvan", "evcil");

        string? hayvanAdi = null;
        if (!acikHayvanId.HasValue)
        {
            hayvanAdi = await HayvanAdiCikarAsync(kullaniciId, kapsam, hamMesaj, norm, cancellationToken);
        }

        // Eğer kullanıcı spesifik hayvan adı/ID vermediyse ve yetkili olduğu hayvanlar varsa kendi yetkili hayvanlarını sorgula.
        if (!acikHayvanId.HasValue && string.IsNullOrWhiteSpace(hayvanAdi))
        {
            var yetkiliHayvanlar = await _asiTakvimiServisi.YetkiliEvcilHayvanlariListeleAsync(
                kullaniciId, kapsam, cancellationToken: cancellationToken);

            if (yetkiliHayvanlar.Count == 0)
            {
                return new AsistanMesajYanitiDto
                {
                    BasariliMi = true,
                    KullanilanMcpAraci = "asi_takvimi_getir",
                    Yanit = kapsam == RandevuErisimKapsami.Uye
                        ? "Hesabınıza kayıtlı bir evcil hayvan bulunamadı. Önce 'Evcil Hayvanlarım' sayfasından evcil hayvan ekleyebilirsiniz."
                        : "Erişim yetkiniz kapsamında kayıtlı evcil hayvan bulunamadı.",
                    OnerilenKomutlar = RolOnerileri(kapsam)
                };
            }

            var ozet = new StringBuilder();
            var sinirli = yetkiliHayvanlar.Take(5).ToList();
            foreach (var h in sinirli)
            {
                var sonuc = await _mcpTools.AsiTakvimiGetir(h.Id, null, yaklasanGun, principal, cancellationToken);
                if (sonuc.Basarili && sonuc.Veri is { Count: > 0 })
                {
                    AsiTakvimiBicimle(ozet, sonuc.Veri[0]);
                    ozet.AppendLine();
                }
            }

            if (yetkiliHayvanlar.Count > 5)
            {
                ozet.AppendLine($"(İlk 5 hayvan gösterildi; belirli bir hayvan için adını yazabilirsiniz. Örn: \"{yetkiliHayvanlar[0].Ad}'un aşı takvimini göster\")");
            }

            return new AsistanMesajYanitiDto
            {
                BasariliMi = true,
                KullanilanMcpAraci = "asi_takvimi_getir",
                Yanit = ozet.ToString().Trim(),
                OnerilenKomutlar = RolOnerileri(kapsam)
            };
        }

        var mcpSonuc = await _mcpTools.AsiTakvimiGetir(
            acikHayvanId,
            hayvanAdi,
            yaklasanGun,
            principal,
            cancellationToken);

        if (!mcpSonuc.Basarili || mcpSonuc.Veri is null || mcpSonuc.Veri.Count == 0)
        {
            return new AsistanMesajYanitiDto
            {
                BasariliMi = false,
                KullanilanMcpAraci = "asi_takvimi_getir",
                Yanit = mcpSonuc.Mesaj,
                OnerilenKomutlar = RolOnerileri(kapsam)
            };
        }

        var sb = new StringBuilder();
        foreach (var takvim in mcpSonuc.Veri)
        {
            AsiTakvimiBicimle(sb, takvim);
            sb.AppendLine();
        }

        return new AsistanMesajYanitiDto
        {
            BasariliMi = true,
            KullanilanMcpAraci = "asi_takvimi_getir",
            Yanit = sb.ToString().Trim(),
            OnerilenKomutlar = RolOnerileri(kapsam)
        };
    }

    private async Task<AsistanMesajYanitiDto> UygunSaatSorgulaAsync(
        ClaimsPrincipal principal,
        RandevuErisimKapsami kapsam,
        string hamMesaj,
        string norm,
        CancellationToken cancellationToken)
    {
        var tarih = TarihAyristir(norm) ?? SonrakiIsGunu(DateOnly.FromDateTime(DateTime.Today));
        var hizmet = await HizmetCozumleAsync(norm, cancellationToken);

        if (hizmet is null)
        {
            return new AsistanMesajYanitiDto
            {
                BasariliMi = false,
                KullanilanMcpAraci = "uygun_randevu_saatlerini_getir",
                Yanit = "Sistemde aktif bir hizmet kaydı bulunamadı.",
                OnerilenKomutlar = RolOnerileri(kapsam)
            };
        }

        var veterinerId = await VeterinerIdCozumleAsync(norm, hizmet.KlinikId, cancellationToken);
        var tarihStr = tarih.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        var mcpSonuc = await _mcpTools.UygunRandevuSaatleriniGetir(
            hizmet.Id,
            tarihStr,
            veterinerId,
            principal,
            cancellationToken);

        if (!mcpSonuc.Basarili || mcpSonuc.Veri is null)
        {
            return new AsistanMesajYanitiDto
            {
                BasariliMi = false,
                KullanilanMcpAraci = "uygun_randevu_saatlerini_getir",
                Yanit = mcpSonuc.Mesaj,
                OnerilenKomutlar = RolOnerileri(kapsam)
            };
        }

        var veri = mcpSonuc.Veri;
        var sb = new StringBuilder();
        sb.AppendLine($"{tarih.ToString("dd MMMM yyyy dddd", TrCulture)} — {hizmet.KlinikAd} / {hizmet.Ad} ({hizmet.SureDakika} dk, {hizmet.Ucret:N2} TL):");

        if (veri.ToplamUygunSlot == 0)
        {
            sb.AppendLine("Bu tarih ve kriterler için uygun randevu saati bulunamadı.");
        }
        else
        {
            sb.AppendLine($"Toplam {veri.ToplamUygunSlot} uygun saat dilimi bulundu:");
            foreach (var grup in veri.UygunSaatler.GroupBy(s => s.VeterinerAdSoyad))
            {
                var saatler = string.Join(", ", grup.Take(12).Select(s => s.SaatDegeri));
                var fazla = grup.Count() > 12 ? $" (+{grup.Count() - 12} saat daha)" : string.Empty;
                sb.AppendLine($"• {grup.Key}: {saatler}{fazla}");
            }

            if (kapsam == RandevuErisimKapsami.Uye)
            {
                var ilk = veri.UygunSaatler[0];
                sb.AppendLine();
                sb.AppendLine($"Randevu talebi ön izlemesi için yazabilirsiniz: \"{tarih:dd.MM.yyyy} {ilk.SaatDegeri} için {hizmet.Ad} randevusu oluştur\"");
            }
        }

        return new AsistanMesajYanitiDto
        {
            BasariliMi = true,
            KullanilanMcpAraci = "uygun_randevu_saatlerini_getir",
            Yanit = sb.ToString().Trim(),
            OnerilenKomutlar = RolOnerileri(kapsam)
        };
    }

    private async Task<AsistanMesajYanitiDto> RandevuListeleSorgulaAsync(
        ClaimsPrincipal principal,
        RandevuErisimKapsami kapsam,
        string norm,
        CancellationToken cancellationToken)
    {
        string? durum = DurumAyristir(norm);
        int? veterinerId = kapsam == RandevuErisimKapsami.Admin
            ? SayiEtiketiAyristir(norm, "veteriner", "hekim")
            : null;

        var mcpSonuc = await _mcpTools.RandevularimiListele(
            durum,
            veterinerId,
            principal,
            cancellationToken);

        if (!mcpSonuc.Basarili || mcpSonuc.Veri is null)
        {
            return new AsistanMesajYanitiDto
            {
                BasariliMi = false,
                KullanilanMcpAraci = "randevularimi_listele",
                Yanit = mcpSonuc.Mesaj,
                OnerilenKomutlar = RolOnerileri(kapsam)
            };
        }

        var liste = mcpSonuc.Veri;
        if (liste.Count == 0)
        {
            return new AsistanMesajYanitiDto
            {
                BasariliMi = true,
                KullanilanMcpAraci = "randevularimi_listele",
                Yanit = string.IsNullOrEmpty(durum)
                    ? "Yetkiniz kapsamında kayıtlı randevu bulunmamaktadır."
                    : $"'{durum}' durumunda kayıtlı randevu bulunmamaktadır.",
                OnerilenKomutlar = RolOnerileri(kapsam)
            };
        }

        var sb = new StringBuilder();
        sb.AppendLine($"Toplam {liste.Count} randevu bulundu:");
        foreach (var r in liste.Take(10))
        {
            sb.AppendLine(
                $"• #{r.Id} | {r.BaslangicTarihSaat:dd.MM.yyyy HH:mm}-{r.BitisTarihSaat:HH:mm} | {r.EvcilHayvanAd} | {r.HizmetAd} | {r.VeterinerAdSoyad} | {r.DurumAdi} ({r.Ucret:N2} TL)");
        }

        if (liste.Count > 10)
        {
            sb.AppendLine($"(İlk 10 kayıt listelendi; tümü için Randevular sayfasını açabilirsiniz.)");
        }

        return new AsistanMesajYanitiDto
        {
            BasariliMi = true,
            KullanilanMcpAraci = "randevularimi_listele",
            Yanit = sb.ToString().Trim(),
            OnerilenKomutlar = RolOnerileri(kapsam)
        };
    }

    private async Task<AsistanMesajYanitiDto> RandevuOlusturmaOnIzleAsync(
        string kullaniciId,
        ClaimsPrincipal principal,
        RandevuErisimKapsami kapsam,
        string hamMesaj,
        string norm,
        CancellationToken cancellationToken)
    {
        // Admin ve Veteriner hesapları randevu_olustur aracını çalıştıramaz.
        if (!principal.IsInRole(Roller.Uye)
            || principal.IsInRole(Roller.Admin)
            || principal.IsInRole(Roller.Veteriner))
        {
            return new AsistanMesajYanitiDto
            {
                BasariliMi = false,
                KullanilanMcpAraci = "randevu_olustur",
                Yanit = "Randevu oluşturma (randevu_olustur) güvenlik kuralı gereği yalnızca Üye rolündeki kullanıcılar için etkindir. Admin ve Veteriner hesapları bu yazma aracını çalıştıramaz.",
                OnerilenKomutlar = RolOnerileri(kapsam)
            };
        }

        var aktifHayvanlar = (await _asiTakvimiServisi.YetkiliEvcilHayvanlariListeleAsync(
                kullaniciId, RandevuErisimKapsami.Uye, cancellationToken: cancellationToken))
            .Where(h => h.AktifMi)
            .ToList();

        if (aktifHayvanlar.Count == 0)
        {
            return new AsistanMesajYanitiDto
            {
                BasariliMi = false,
                KullanilanMcpAraci = "uygun_randevu_saatlerini_getir",
                Yanit = "Randevu oluşturabilmek için hesabınızda en az bir aktif evcil hayvan kaydı bulunmalıdır.",
                OnerilenKomutlar = RolOnerileri(kapsam)
            };
        }

        // Evcil hayvan çözümleme (YALNIZCA kullanıcının kendi aktif hayvanları üzerinden)
        EvcilHayvanApiDto? seciliHayvan = null;
        var acikHayvanId = SayiEtiketiAyristir(norm, "hayvan", "evcil");
        if (acikHayvanId.HasValue)
        {
            seciliHayvan = aktifHayvanlar.FirstOrDefault(h => h.Id == acikHayvanId.Value);
            if (seciliHayvan is null)
            {
                return new AsistanMesajYanitiDto
                {
                    BasariliMi = false,
                    KullanilanMcpAraci = "randevu_olustur",
                    Yanit = "Seçilen evcil hayvan bulunamadı veya randevu oluşturmaya uygun değil.",
                    OnerilenKomutlar = RolOnerileri(kapsam)
                };
            }
        }
        else
        {
            seciliHayvan = aktifHayvanlar.FirstOrDefault(h =>
                norm.Contains(Normalle(h.Ad), StringComparison.Ordinal));

            // Kullanıcı başka bir isim belirttiyse ve kendi hayvanlarında yoksa açıkça reddet.
            var adaySahipIsim = IyelikIsimAyristir(hamMesaj);
            if (seciliHayvan is null && !string.IsNullOrWhiteSpace(adaySahipIsim))
            {
                return new AsistanMesajYanitiDto
                {
                    BasariliMi = false,
                    KullanilanMcpAraci = "randevu_olustur",
                    Yanit = "Belirtilen evcil hayvan hesabınızda bulunamadı veya randevu oluşturmaya uygun değil.",
                    OnerilenKomutlar = RolOnerileri(kapsam)
                };
            }

            seciliHayvan ??= aktifHayvanlar[0];
        }

        var hizmet = await HizmetCozumleAsync(norm, cancellationToken);
        if (hizmet is null)
        {
            return new AsistanMesajYanitiDto
            {
                BasariliMi = false,
                KullanilanMcpAraci = "uygun_randevu_saatlerini_getir",
                Yanit = "Randevu için aktif hizmet bulunamadı.",
                OnerilenKomutlar = RolOnerileri(kapsam)
            };
        }

        var tarih = TarihAyristir(norm) ?? SonrakiIsGunu(DateOnly.FromDateTime(DateTime.Today));
        var istenenSaat = SaatAyristir(hamMesaj);
        var veterinerId = await VeterinerIdCozumleAsync(norm, hizmet.KlinikId, cancellationToken);

        var slotSonucu = await _mcpTools.UygunRandevuSaatleriniGetir(
            hizmet.Id,
            tarih.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            veterinerId,
            principal,
            cancellationToken);

        if (!slotSonucu.Basarili || slotSonucu.Veri is null || slotSonucu.Veri.ToplamUygunSlot == 0)
        {
            return new AsistanMesajYanitiDto
            {
                BasariliMi = false,
                KullanilanMcpAraci = "uygun_randevu_saatlerini_getir",
                Yanit = $"{tarih:dd.MM.yyyy} tarihinde {hizmet.KlinikAd} / {hizmet.Ad} için uygun saat bulunamadı. Farklı bir tarih veya hizmet deneyebilirsiniz.",
                OnerilenKomutlar = RolOnerileri(kapsam)
            };
        }

        UygunSaatDilimiDto? seciliSlot;
        if (istenenSaat.HasValue)
        {
            seciliSlot = slotSonucu.Veri.UygunSaatler.FirstOrDefault(s =>
                s.BaslangicTarihSaat.Hour == istenenSaat.Value.Hours
                && s.BaslangicTarihSaat.Minute == istenenSaat.Value.Minutes);

            if (seciliSlot is null)
            {
                var ornekSaatler = string.Join(", ", slotSonucu.Veri.UygunSaatler.Take(8).Select(s => s.SaatDegeri));
                return new AsistanMesajYanitiDto
                {
                    BasariliMi = false,
                    KullanilanMcpAraci = "uygun_randevu_saatlerini_getir",
                    Yanit = $"{tarih:dd.MM.yyyy} {istenenSaat.Value:hh\\:mm} saati uygun değil veya dolu. Uygun saatlerden bazıları: {ornekSaatler}.",
                    OnerilenKomutlar = RolOnerileri(kapsam)
                };
            }
        }
        else
        {
            seciliSlot = slotSonucu.Veri.UygunSaatler[0];
        }

        var oneri = new AsistanRandevuOnayOnerisiDto
        {
            EvcilHayvanId = seciliHayvan.Id,
            EvcilHayvanAd = seciliHayvan.Ad,
            KlinikId = hizmet.KlinikId,
            KlinikAd = hizmet.KlinikAd,
            HizmetId = hizmet.Id,
            HizmetAd = hizmet.Ad,
            SureDakika = hizmet.SureDakika,
            Ucret = hizmet.Ucret,
            VeterinerId = seciliSlot.VeterinerId,
            VeterinerAdSoyad = seciliSlot.VeterinerAdSoyad,
            BaslangicTarihSaat = seciliSlot.BaslangicTarihSaat.ToString("yyyy-MM-ddTHH:mm", CultureInfo.InvariantCulture),
            GorunenTarihSaat = $"{seciliSlot.BaslangicTarihSaat:dd.MM.yyyy HH:mm} - {seciliSlot.BitisTarihSaat:HH:mm}",
            Aciklama = "AI Asistan (MCP) üzerinden oluşturulan randevu talebi"
        };

        return new AsistanMesajYanitiDto
        {
            BasariliMi = true,
            KullanilanMcpAraci = "uygun_randevu_saatlerini_getir (onay bekliyor -> randevu_olustur)",
            Yanit = "Aşağıdaki randevu bilgileri uygun bulundu. Güvenlik gereği yazma işlemi sizin açık onayınız olmadan gerçekleştirilmez; oluşturmak için aşağıdaki onay butonuna tıklayın.",
            BekleyenRandevuOnayi = oneri,
            OnerilenKomutlar = RolOnerileri(kapsam)
        };
    }

    private async Task<ServisSonucu<(ClaimsPrincipal Principal, RandevuErisimKapsami Kapsam)>> SunucuMcpPrincipalOlusturAsync(
        string kullaniciId)
    {
        if (string.IsNullOrWhiteSpace(kullaniciId))
        {
            return ServisSonucu<(ClaimsPrincipal, RandevuErisimKapsami)>.Hata(
                ServisHataKodu.Yetkisiz,
                "Asistanı kullanmak için oturum açmanız gerekmektedir.");
        }

        var user = await _userManager.FindByIdAsync(kullaniciId);
        if (user is null || await _userManager.IsLockedOutAsync(user))
        {
            return ServisSonucu<(ClaimsPrincipal, RandevuErisimKapsami)>.Hata(
                ServisHataKodu.Yetkisiz,
                "Hesabınız aktif değil veya kilitli durumda.");
        }

        var roller = await _userManager.GetRolesAsync(user);
        if (roller.Count == 0)
        {
            return ServisSonucu<(ClaimsPrincipal, RandevuErisimKapsami)>.Hata(
                ServisHataKodu.Yetkisiz,
                "Kullanıcı hesabında yetkili rol bulunamadı.");
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id),
            new(ClaimTypes.Name, user.UserName ?? user.Email ?? user.Id),
            new(ClaimTypes.Email, user.Email ?? string.Empty)
        };

        foreach (var rol in roller)
        {
            claims.Add(new Claim(ClaimTypes.Role, rol));
        }

        var identity = new ClaimsIdentity(claims, McpBearerAuthenticationHandler.SemaAdi);
        var principal = new ClaimsPrincipal(identity);

        var kapsam = roller.Contains(Roller.Admin)
            ? RandevuErisimKapsami.Admin
            : roller.Contains(Roller.Veteriner)
                ? RandevuErisimKapsami.Veteriner
                : RandevuErisimKapsami.Uye;

        return ServisSonucu<(ClaimsPrincipal, RandevuErisimKapsami)>.Basari((principal, kapsam));
    }

    private async Task<string?> HayvanAdiCikarAsync(
        string kullaniciId,
        RandevuErisimKapsami kapsam,
        string hamMesaj,
        string norm,
        CancellationToken cancellationToken)
    {
        // Önce kullanıcının yetkili olduğu hayvan adlarından tam eşleşme ara.
        var yetkiliHayvanlar = await _asiTakvimiServisi.YetkiliEvcilHayvanlariListeleAsync(
            kullaniciId, kapsam, cancellationToken: cancellationToken);

        foreach (var h in yetkiliHayvanlar.OrderByDescending(x => x.Ad.Length))
        {
            var normAd = Normalle(h.Ad);
            if (!string.IsNullOrWhiteSpace(normAd) && norm.Contains(normAd, StringComparison.Ordinal))
            {
                return h.Ad;
            }
        }

        // Yetkili listede yoksa iyelik ekli (örn. "Karabaş'ın") ismi ayıklayıp doğrudan MCP aracına gönder (IDOR/404 testi için).
        return IyelikIsimAyristir(hamMesaj);
    }

    private sealed record CozumlenenHizmet(int Id, int KlinikId, string KlinikAd, string Ad, int SureDakika, decimal Ucret);

    private async Task<CozumlenenHizmet?> HizmetCozumleAsync(string norm, CancellationToken cancellationToken)
    {
        var aktifHizmetler = await _dbContext.Hizmetler
            .AsNoTracking()
            .Where(h => h.AktifMi && h.Klinik.AktifMi)
            .OrderBy(h => h.Id)
            .Select(h => new CozumlenenHizmet(h.Id, h.KlinikId, h.Klinik.Ad, h.Ad, h.SureDakika, h.Ucret))
            .ToListAsync(cancellationToken);

        if (aktifHizmetler.Count == 0)
        {
            return null;
        }

        var acikHizmetId = SayiEtiketiAyristir(norm, "hizmet");
        if (acikHizmetId.HasValue)
        {
            return aktifHizmetler.FirstOrDefault(h => h.Id == acikHizmetId.Value);
        }

        // Klinik adına göre daraltma (belirtildiyse)
        var klinikEslesenler = aktifHizmetler
            .Where(h => norm.Contains(Normalle(h.KlinikAd.Split(' ')[0]), StringComparison.Ordinal))
            .ToList();
        var havuz = klinikEslesenler.Count > 0 ? klinikEslesenler : aktifHizmetler;

        // Hizmet adına göre kelime eşleşmesi
        foreach (var h in havuz)
        {
            var normHizmet = Normalle(h.Ad);
            if (norm.Contains(normHizmet, StringComparison.Ordinal))
            {
                return h;
            }
        }

        // Kısmi anahtar kelime eşleşmesi
        string[][] anahtarlar =
        [
            ["kisirlastirma"],
            ["cerrahi", "ameliyat"],
            ["dis"],
            ["dermatoloji", "cilt", "tuy"],
            ["karma", "kuduz", "parazit", "asi"],
            ["muayene", "kontrol"]
        ];

        foreach (var grup in anahtarlar)
        {
            if (grup.Any(k => norm.Contains(k, StringComparison.Ordinal)))
            {
                var bulunan = havuz.FirstOrDefault(h =>
                {
                    var nh = Normalle(h.Ad);
                    return grup.Any(k => nh.Contains(k, StringComparison.Ordinal));
                });
                if (bulunan is not null)
                {
                    return bulunan;
                }
            }
        }

        return havuz.FirstOrDefault(h => Normalle(h.Ad).Contains("muayene", StringComparison.Ordinal)) ?? havuz[0];
    }

    private async Task<int?> VeterinerIdCozumleAsync(string norm, int klinikId, CancellationToken cancellationToken)
    {
        var acikId = SayiEtiketiAyristir(norm, "veteriner", "hekim");
        if (acikId.HasValue)
        {
            return acikId.Value;
        }

        var veterinerler = await _dbContext.Veterinerler
            .AsNoTracking()
            .Where(v => v.AktifMi && v.KlinikId == klinikId)
            .Select(v => new { v.Id, v.Ad, v.Soyad })
            .ToListAsync(cancellationToken);

        foreach (var v in veterinerler)
        {
            var normAd = Normalle(v.Ad);
            var normSoyad = Normalle(v.Soyad);
            if ((normAd.Length >= 3 && norm.Contains(normAd, StringComparison.Ordinal))
                || (normSoyad.Length >= 3 && norm.Contains(normSoyad, StringComparison.Ordinal)))
            {
                return v.Id;
            }
        }

        return null;
    }

    private static void AsiTakvimiBicimle(StringBuilder sb, AsiTakvimiApiDto t)
    {
        sb.AppendLine($"{t.EvcilHayvanAd} ({t.EvcilHayvanTur}) — Aşı Takvimi ({t.YaklasanGunPenceresi} gün penceresi):");
        sb.AppendLine($"• Geçmiş aşılar: {t.GecmisAsilar.Count} | Yaklaşan: {t.YaklasanAsilar.Count} | Gecikmiş: {t.GecikmisAsilar.Count}");

        if (t.GecikmisAsilar.Count > 0)
        {
            sb.AppendLine("Gecikmiş Aşılar:");
            foreach (var a in t.GecikmisAsilar)
            {
                sb.AppendLine($"  - {a.AsiAdi} (Planlanan: {a.SonrakiDozTarihi:dd.MM.yyyy})");
            }
        }

        if (t.YaklasanAsilar.Count > 0)
        {
            sb.AppendLine("Yaklaşan Aşılar:");
            foreach (var a in t.YaklasanAsilar)
            {
                sb.AppendLine($"  - {a.AsiAdi} (Sonraki doz: {a.SonrakiDozTarihi:dd.MM.yyyy}, {a.SonrakiDozaKalanGun} gün kaldı)");
            }
        }

        if (t.GecmisAsilar.Count > 0)
        {
            sb.AppendLine("Son Aşı Kayıtları:");
            foreach (var a in t.GecmisAsilar.Take(5))
            {
                var sonraki = a.SonrakiDozTarihi.HasValue ? $" · Sonraki: {a.SonrakiDozTarihi:dd.MM.yyyy}" : string.Empty;
                sb.AppendLine($"  - {a.AsiAdi} ({a.YapildigiTarih:dd.MM.yyyy}){sonraki}");
            }
        }
        else
        {
            sb.AppendLine("Bu evcil hayvan için henüz kayıtlı aşı bulunmamaktadır.");
        }
    }

    private static AsistanMesajYanitiDto YardimYanitiOlustur(RandevuErisimKapsami kapsam)
    {
        var rolAd = kapsam switch
        {
            RandevuErisimKapsami.Admin => "Admin",
            RandevuErisimKapsami.Veteriner => "Veteriner",
            _ => "Üye"
        };

        var sb = new StringBuilder();
        sb.AppendLine($"Merhaba! Ben Veteriner Kliniği MCP Demo Asistanıyım ({rolAd} oturumu).");
        sb.AppendLine("Not: Harici ücretli bir yapay zekâ modeli kullanmam; Türkçe komutlarınızı doğrudan uygulamanın gerçek MCP araçlarına ve SQL Server veritabanına yönlendiririm.");
        sb.AppendLine();
        sb.AppendLine("Kullanabileceğiniz örnek komutlar:");
        foreach (var ornek in RolOnerileri(kapsam))
        {
            sb.AppendLine($"• {ornek}");
        }

        return new AsistanMesajYanitiDto
        {
            BasariliMi = true,
            KullanilanMcpAraci = null,
            Yanit = sb.ToString().Trim(),
            OnerilenKomutlar = RolOnerileri(kapsam)
        };
    }

    private static IReadOnlyList<string> RolOnerileri(RandevuErisimKapsami kapsam)
    {
        return kapsam switch
        {
            RandevuErisimKapsami.Admin =>
            [
                "Tüm randevuları listele",
                "Bekleyen randevuları göster",
                "Pamuk'un aşı takvimini göster",
                "21 Aralık için uygun randevu saatlerini göster"
            ],
            RandevuErisimKapsami.Veteriner =>
            [
                "Mevcut randevularımı listele",
                "Bekleyen randevularımı göster",
                "21 Aralık için uygun randevu saatlerini göster"
            ],
            _ =>
            [
                "Pamuk'un yaklaşan aşılarını göster",
                "21 Aralık için uygun randevu saatlerini göster",
                "Mevcut randevularımı listele",
                "Pamuk için 21 Aralık 10:00 Genel Muayene randevusu oluştur"
            ]
        };
    }

    private static bool RandevuOlusturmaNiyetiMi(string norm)
        => norm.Contains("randevu olustur", StringComparison.Ordinal)
           || norm.Contains("randevu al", StringComparison.Ordinal)
           || norm.Contains("randevu ayarla", StringComparison.Ordinal)
           || norm.Contains("randevu kaydet", StringComparison.Ordinal)
           || norm.Contains("randevu talep", StringComparison.Ordinal)
           || (norm.Contains("randevusu", StringComparison.Ordinal) && norm.Contains("olustur", StringComparison.Ordinal));

    private static bool AsiTakvimiNiyetiMi(string norm)
        => (norm.Contains("asi", StringComparison.Ordinal) && !norm.Contains("uygun saat", StringComparison.Ordinal) && !norm.Contains("bos saat", StringComparison.Ordinal))
           || norm.Contains("takvim", StringComparison.Ordinal)
           || norm.Contains("doz", StringComparison.Ordinal)
           || norm.Contains("gecikmis", StringComparison.Ordinal);

    private static bool UygunSaatNiyetiMi(string norm)
        => norm.Contains("uygun", StringComparison.Ordinal)
           || norm.Contains("bos saat", StringComparison.Ordinal)
           || norm.Contains("musait", StringComparison.Ordinal)
           || norm.Contains("saatleri", StringComparison.Ordinal)
           || norm.Contains("saatler", StringComparison.Ordinal);

    private static bool RandevuListelemeNiyetiMi(string norm)
        => norm.Contains("randevu", StringComparison.Ordinal)
           || norm.Contains("listele", StringComparison.Ordinal);

    private static string? DurumAyristir(string norm)
    {
        if (norm.Contains("bekleyen", StringComparison.Ordinal) || norm.Contains("bekliyor", StringComparison.Ordinal))
            return "Bekliyor";
        if (norm.Contains("onayl", StringComparison.Ordinal))
            return "Onaylandi";
        if (norm.Contains("redded", StringComparison.Ordinal))
            return "Reddedildi";
        if (norm.Contains("iptal", StringComparison.Ordinal))
            return "IptalEdildi";
        if (norm.Contains("tamamlan", StringComparison.Ordinal))
            return "Tamamlandi";
        return null;
    }

    private static int YaklasanGunAyristir(string norm)
    {
        var m = GunRegex().Match(norm);
        if (m.Success && int.TryParse(m.Groups[1].Value, out var gun))
        {
            return Math.Clamp(gun, 1, 365);
        }
        return 30;
    }

    private static int? SayiEtiketiAyristir(string norm, params string[] anahtarlar)
    {
        foreach (var k in anahtarlar)
        {
            var m1 = Regex.Match(norm, $@"\b(\d+)\s*(?:numarali|nolu|no|id)?\s*{k}[a-z]*\b");
            if (m1.Success && int.TryParse(m1.Groups[1].Value, out var id1) && id1 > 0)
            {
                return id1;
            }

            var m2 = Regex.Match(norm, $@"\b{k}[a-z]*\s*(?:id|no|#)?\s*[:=]?\s*(\d+)\b");
            if (m2.Success && int.TryParse(m2.Groups[1].Value, out var id2) && id2 > 0)
            {
                return id2;
            }
        }

        return null;
    }

    private static string? IyelikIsimAyristir(string hamMesaj)
    {
        var m = IyelikIsimRegex().Match(hamMesaj);
        if (!m.Success)
        {
            return null;
        }

        var aday = m.Groups[1].Value.Trim();
        var normAday = Normalle(aday);
        if (normAday is "benim" or "kendi" or "tum" or "butun" or "yarin" or "bugun")
        {
            return null;
        }

        return aday;
    }

    private static DateOnly? TarihAyristir(string norm)
    {
        var bugun = DateOnly.FromDateTime(DateTime.Today);

        var iso = IsoTarihRegex().Match(norm);
        if (iso.Success && DateOnly.TryParseExact(iso.Value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dIso))
        {
            return dIso;
        }

        var tr = TrTarihRegex().Match(norm);
        if (tr.Success
            && int.TryParse(tr.Groups[1].Value, out var gun)
            && int.TryParse(tr.Groups[2].Value, out var ay)
            && int.TryParse(tr.Groups[3].Value, out var yil))
        {
            try { return new DateOnly(yil, ay, gun); } catch { }
        }

        var ayAdi = AyAdiTarihRegex().Match(norm);
        if (ayAdi.Success
            && int.TryParse(ayAdi.Groups[1].Value, out var g)
            && TurkceAylar.TryGetValue(ayAdi.Groups[2].Value, out var a))
        {
            var y = ayAdi.Groups[3].Success && int.TryParse(ayAdi.Groups[3].Value, out var parsedY)
                ? parsedY
                : bugun.Year;
            try
            {
                var aday = new DateOnly(y, a, g);
                if (!ayAdi.Groups[3].Success && aday < bugun)
                {
                    aday = new DateOnly(y + 1, a, g);
                }
                return aday;
            }
            catch { }
        }

        if (norm.Contains("obur gun", StringComparison.Ordinal))
            return bugun.AddDays(2);
        if (norm.Contains("yarin", StringComparison.Ordinal))
            return bugun.AddDays(1);
        if (norm.Contains("bugun", StringComparison.Ordinal))
            return bugun;

        foreach (var (gunAdi, dow) in TurkceGunler)
        {
            if (norm.Contains(gunAdi, StringComparison.Ordinal))
            {
                var fark = ((int)dow - (int)bugun.DayOfWeek + 7) % 7;
                if (fark == 0) fark = 7;
                return bugun.AddDays(fark);
            }
        }

        return null;
    }

    private static TimeSpan? SaatAyristir(string hamMesaj)
    {
        var m = SaatRegex().Match(hamMesaj);
        if (!m.Success)
        {
            return null;
        }

        if (m.Groups[1].Success
            && int.TryParse(m.Groups[1].Value, out var h1)
            && int.TryParse(m.Groups[2].Value, out var min1)
            && h1 is >= 0 and <= 23
            && min1 is >= 0 and <= 59)
        {
            return new TimeSpan(h1, min1, 0);
        }

        if (m.Groups[3].Success
            && int.TryParse(m.Groups[3].Value, out var h2)
            && h2 is >= 0 and <= 23)
        {
            var min2 = 0;
            if (m.Groups[4].Success && (!int.TryParse(m.Groups[4].Value, out min2) || min2 is < 0 or > 59))
            {
                return null;
            }
            return new TimeSpan(h2, min2, 0);
        }

        return null;
    }

    private static DateOnly SonrakiIsGunu(DateOnly tarih)
    {
        var aday = tarih.AddDays(1);
        while (aday.DayOfWeek == DayOfWeek.Sunday)
        {
            aday = aday.AddDays(1);
        }
        return aday;
    }

    private static string Normalle(string text)
    {
        var sb = new StringBuilder(text.Length);
        foreach (var ch in text.ToLower(TrCulture))
        {
            sb.Append(ch switch
            {
                'ç' => 'c',
                'ğ' => 'g',
                'ı' => 'i',
                'ö' => 'o',
                'ş' => 's',
                'ü' => 'u',
                _ => ch
            });
        }
        return sb.ToString();
    }

    [GeneratedRegex(@"\b(\d{1,3})\s*gun")]
    private static partial Regex GunRegex();

    [GeneratedRegex(@"\b([A-Za-z0-9ÇçĞğİıÖöŞşÜü]{2,30})\s*['’]\s*(?:ın|in|un|ün|nın|nin|nun|nün|a|e|ya|ye)\b", RegexOptions.IgnoreCase)]
    private static partial Regex IyelikIsimRegex();

    [GeneratedRegex(@"\b\d{4}-\d{2}-\d{2}\b")]
    private static partial Regex IsoTarihRegex();

    [GeneratedRegex(@"\b(\d{1,2})[./](\d{1,2})[./](\d{4})\b")]
    private static partial Regex TrTarihRegex();

    [GeneratedRegex(@"\b(\d{1,2})\s+(ocak|subat|mart|nisan|mayis|haziran|temmuz|agustos|eylul|ekim|kasim|aralik)(?:\s+(\d{4}))?\b")]
    private static partial Regex AyAdiTarihRegex();

    [GeneratedRegex(@"\b([01]?\d|2[0-3]):([0-5]\d)\b|\bsaat\s+([01]?\d|2[0-3])(?:[:.]([0-5]\d))?\b", RegexOptions.IgnoreCase)]
    private static partial Regex SaatRegex();
}
