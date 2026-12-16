using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using VeterinerKlinigiRandevuSistemi.Models.Dtos.Api;
using VeterinerKlinigiRandevuSistemi.Models.Enums;
using VeterinerKlinigiRandevuSistemi.Models.Identity;
using VeterinerKlinigiRandevuSistemi.Models.ViewModels.Randevu;
using VeterinerKlinigiRandevuSistemi.Security;
using VeterinerKlinigiRandevuSistemi.Services;

namespace VeterinerKlinigiRandevuSistemi.Mcp;

[McpServerToolType]
[Authorize(Policy = YetkiPolitikalari.McpErisim)]
public sealed class VeterinerKlinigiMcpTools
{
    private static readonly string[] DesteklenenTarihSaatFormatlari =
    [
        "yyyy-MM-ddTHH:mm",
        "yyyy-MM-ddTHH:mm:ss",
        "yyyy-MM-dd HH:mm",
        "yyyy-MM-dd HH:mm:ss"
    ];

    private readonly IRandevuServisi _randevuServisi;
    private readonly IAsiTakvimiServisi _asiTakvimiServisi;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public VeterinerKlinigiMcpTools(
        IRandevuServisi randevuServisi,
        IAsiTakvimiServisi asiTakvimiServisi,
        IHttpContextAccessor httpContextAccessor)
    {
        _randevuServisi = randevuServisi;
        _asiTakvimiServisi = asiTakvimiServisi;
        _httpContextAccessor = httpContextAccessor;
    }

    [McpServerTool(Name = "uygun_randevu_saatlerini_getir", ReadOnly = true)]
    [Description("Seçilen hizmet, tarih (yyyy-MM-dd) ve isteğe bağlı veteriner ID bilgisine göre klinik/hekim çalışma saatleri ve mevcut randevuları dikkate alarak uygun randevu saat dilimlerini getirir.")]
    public async Task<McpAracYaniti<McpUygunSaatlerVerisi>> UygunRandevuSaatleriniGetir(
        [Description("Hizmet kimlik numarası (pozitif tam sayı).")] int hizmetId,
        [Description("Sorgulanacak tarih (kesin format: yyyy-MM-dd, örn: 2026-12-20).")] string tarih,
        [Description("İsteğe bağlı veteriner hekim kimlik numarası (pozitif tam sayı).")] int? veterinerId = null,
        ClaimsPrincipal? user = null,
        CancellationToken cancellationToken = default)
    {
        _ = DogrulanmisKullaniciAl(user);

        if (hizmetId <= 0)
        {
            return McpAracYaniti<McpUygunSaatlerVerisi>.Hata(
                ServisHataKodu.Dogrulama,
                "Geçerli bir hizmetId (1 veya daha büyük) giriniz.");
        }

        if (veterinerId.HasValue && veterinerId.Value <= 0)
        {
            return McpAracYaniti<McpUygunSaatlerVerisi>.Hata(
                ServisHataKodu.Dogrulama,
                "Geçerli bir veterinerId (1 veya daha büyük) giriniz.");
        }

        if (string.IsNullOrWhiteSpace(tarih)
            || !DateOnly.TryParseExact(tarih.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var seciliTarih))
        {
            return McpAracYaniti<McpUygunSaatlerVerisi>.Hata(
                ServisHataKodu.Dogrulama,
                "Tarih kesin olarak yyyy-MM-dd formatında olmalıdır (örn: 2026-12-20).");
        }

        var sonuc = await _randevuServisi.UygunSaatleriGetirAsync(
            hizmetId,
            seciliTarih,
            veterinerId,
            cancellationToken);

        if (!sonuc.BasariliMi)
        {
            return McpAracYaniti<McpUygunSaatlerVerisi>.Hata(sonuc.HataKodu, sonuc.Mesaj);
        }

        var saatler = sonuc.Veri ?? [];
        var veri = new McpUygunSaatlerVerisi
        {
            HizmetId = hizmetId,
            Tarih = seciliTarih.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            VeterinerId = veterinerId,
            ToplamUygunSlot = saatler.Count,
            UygunSaatler = saatler
        };

        var mesaj = string.IsNullOrWhiteSpace(sonuc.Mesaj)
            ? $"{saatler.Count} uygun saat dilimi bulundu."
            : sonuc.Mesaj;

        return McpAracYaniti<McpUygunSaatlerVerisi>.Basari(veri, mesaj);
    }

    [McpServerTool(Name = "asi_takvimi_getir", ReadOnly = true)]
    [Description("Kullanıcının yetkili olduğu evcil hayvanın geçmiş aşılarını, yaklaşan dozlarını ve gecikmiş aşılarını getirir. evcilHayvanId veya hayvanAdi parametrelerinden en az biri verilmelidir.")]
    public async Task<McpAracYaniti<IReadOnlyList<AsiTakvimiApiDto>>> AsiTakvimiGetir(
        [Description("İsteğe bağlı evcil hayvan kimlik numarası (pozitif tam sayı).")] int? evcilHayvanId = null,
        [Description("İsteğe bağlı evcil hayvan adı (en fazla 80 karakter).")] string? hayvanAdi = null,
        [Description("Yaklaşan aşı penceresi (gün cinsinden, 1 ile 365 arası; varsayılan 30).")] int yaklasanGun = 30,
        ClaimsPrincipal? user = null,
        CancellationToken cancellationToken = default)
    {
        var (_, userId, kapsam) = DogrulanmisKullaniciAl(user);

        var adVerildi = !string.IsNullOrWhiteSpace(hayvanAdi);
        if (!evcilHayvanId.HasValue && !adVerildi)
        {
            return McpAracYaniti<IReadOnlyList<AsiTakvimiApiDto>>.Hata(
                ServisHataKodu.Dogrulama,
                "evcilHayvanId veya hayvanAdi parametrelerinden en az biri zorunludur.");
        }

        if (evcilHayvanId.HasValue && evcilHayvanId.Value <= 0)
        {
            return McpAracYaniti<IReadOnlyList<AsiTakvimiApiDto>>.Hata(
                ServisHataKodu.Dogrulama,
                "evcilHayvanId pozitif bir tam sayı olmalıdır.");
        }

        if (adVerildi && hayvanAdi!.Trim().Length > 80)
        {
            return McpAracYaniti<IReadOnlyList<AsiTakvimiApiDto>>.Hata(
                ServisHataKodu.Dogrulama,
                "hayvanAdi en fazla 80 karakter olabilir.");
        }

        if (yaklasanGun is < 1 or > 365)
        {
            return McpAracYaniti<IReadOnlyList<AsiTakvimiApiDto>>.Hata(
                ServisHataKodu.Dogrulama,
                "yaklasanGun 1 ile 365 arasında olmalıdır.");
        }

        if (evcilHayvanId.HasValue)
        {
            var tekTakvim = await _asiTakvimiServisi.AsiTakvimiGetirAsync(
                evcilHayvanId.Value,
                userId,
                kapsam,
                yaklasanGun,
                cancellationToken);

            if (tekTakvim is null)
            {
                return McpAracYaniti<IReadOnlyList<AsiTakvimiApiDto>>.Hata(
                    ServisHataKodu.Bulunamadi,
                    "Belirtilen kriterlere uygun evcil hayvan kaydı bulunamadı.");
            }

            return McpAracYaniti<IReadOnlyList<AsiTakvimiApiDto>>.Basari(
                [tekTakvim],
                "Aşı takvimi getirildi.");
        }

        var takvimler = await _asiTakvimiServisi.HayvanAdinaGoreAsiTakvimiGetirAsync(
            hayvanAdi!.Trim(),
            userId,
            kapsam,
            yaklasanGun,
            cancellationToken);

        if (takvimler.Count == 0)
        {
            return McpAracYaniti<IReadOnlyList<AsiTakvimiApiDto>>.Hata(
                ServisHataKodu.Bulunamadi,
                "Belirtilen kriterlere uygun evcil hayvan kaydı bulunamadı.");
        }

        return McpAracYaniti<IReadOnlyList<AsiTakvimiApiDto>>.Basari(
            takvimler,
            $"{takvimler.Count} evcil hayvan için aşı takvimi getirildi.");
    }

    [McpServerTool(Name = "randevularimi_listele", ReadOnly = true)]
    [Description("Kimliği doğrulanmış kullanıcının rol kapsamına göre yetkili olduğu randevuları listeler (Üye: kendi randevuları, Veteriner: atanan randevular, Admin: tüm randevular).")]
    public async Task<McpAracYaniti<IReadOnlyList<McpRandevuBilgisi>>> RandevularimiListele(
        [Description("İsteğe bağlı randevu durumu filtresi (Bekliyor, Onaylandi, Reddedildi, IptalEdildi, Tamamlandi).")] string? durum = null,
        [Description("İsteğe bağlı veteriner ID filtresi (yalnızca Admin rolü tarafından kullanılabilir).")] int? veterinerId = null,
        ClaimsPrincipal? user = null,
        CancellationToken cancellationToken = default)
    {
        var (_, userId, kapsam) = DogrulanmisKullaniciAl(user);

        RandevuDurumu? durumFiltresi = null;
        if (!string.IsNullOrWhiteSpace(durum))
        {
            var temizDurum = durum.Trim();
            // Yalnızca tanımlı enum adlarını kabul et (keyfi sayısal string'leri reddet).
            if (int.TryParse(temizDurum, out _)
                || !Enum.TryParse<RandevuDurumu>(temizDurum, ignoreCase: true, out var parsedDurum)
                || !Enum.IsDefined(parsedDurum))
            {
                return McpAracYaniti<IReadOnlyList<McpRandevuBilgisi>>.Hata(
                    ServisHataKodu.Dogrulama,
                    "Geçersiz durum değeri. İzin verilen değerler: Bekliyor, Onaylandi, Reddedildi, IptalEdildi, Tamamlandi.");
            }
            durumFiltresi = parsedDurum;
        }

        if (veterinerId.HasValue && veterinerId.Value <= 0)
        {
            return McpAracYaniti<IReadOnlyList<McpRandevuBilgisi>>.Hata(
                ServisHataKodu.Dogrulama,
                "veterinerId pozitif bir tam sayı olmalıdır.");
        }

        var etkinVeterinerFiltresi = kapsam == RandevuErisimKapsami.Admin ? veterinerId : null;

        var liste = await _randevuServisi.RandevulariListeleAsync(
            userId,
            kapsam,
            durumFiltresi,
            etkinVeterinerFiltresi,
            cancellationToken);

        var sonuc = liste.Select(McpRandevuDonustur).ToList();
        return McpAracYaniti<IReadOnlyList<McpRandevuBilgisi>>.Basari(
            sonuc,
            $"{sonuc.Count} randevu kaydı listelendi.");
    }

    [McpServerTool(Name = "randevu_olustur", ReadOnly = false, Destructive = false)]
    [Authorize(Policy = YetkiPolitikalari.McpSadeceUye)]
    [Description("Yalnızca Üye rolündeki kullanıcı adına kendi aktif evcil hayvanı için Bekliyor durumunda yeni randevu oluşturur. Çakışma veya kural ihlali varsa nedenini açıklar.")]
    public async Task<McpAracYaniti<McpRandevuBilgisi>> RandevuOlustur(
        [Description("Randevu alınacak evcil hayvan kimlik numarası (pozitif tam sayı).")] int evcilHayvanId,
        [Description("Hizmet kimlik numarası (pozitif tam sayı).")] int hizmetId,
        [Description("Veteriner hekim kimlik numarası (pozitif tam sayı).")] int veterinerId,
        [Description("Randevu başlangıç tarih ve saati (ISO formatı: yyyy-MM-ddTHH:mm, örn: 2026-12-20T10:30).")] string baslangicTarihSaat,
        [Description("İsteğe bağlı klinik kimlik numarası (pozitif tam sayı).")] int? klinikId = null,
        [Description("İsteğe bağlı randevu açıklaması veya şikayet notu (en fazla 500 karakter).")] string? aciklama = null,
        ClaimsPrincipal? user = null,
        CancellationToken cancellationToken = default)
    {
        var (principal, userId, _) = DogrulanmisKullaniciAl(user);

        // İkinci savunma katmanı: Yalnızca saf Üye rolü randevu oluşturabilir; Admin ve Veteriner hiçbir koşulda çalıştıramaz.
        if (!principal.IsInRole(Roller.Uye)
            || principal.IsInRole(Roller.Admin)
            || principal.IsInRole(Roller.Veteriner))
        {
            throw new McpException("Access forbidden: Bu araç yalnızca Üye rolündeki kullanıcılar tarafından kullanılabilir.");
        }

        if (evcilHayvanId <= 0 || hizmetId <= 0 || veterinerId <= 0)
        {
            return McpAracYaniti<McpRandevuBilgisi>.Hata(
                ServisHataKodu.Dogrulama,
                "evcilHayvanId, hizmetId ve veterinerId pozitif tam sayı olmalıdır.");
        }

        if (klinikId.HasValue && klinikId.Value <= 0)
        {
            return McpAracYaniti<McpRandevuBilgisi>.Hata(
                ServisHataKodu.Dogrulama,
                "klinikId pozitif bir tam sayı olmalıdır.");
        }

        if (string.IsNullOrWhiteSpace(baslangicTarihSaat)
            || !DateTime.TryParseExact(
                baslangicTarihSaat.Trim(),
                DesteklenenTarihSaatFormatlari,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var parsedBaslangic))
        {
            return McpAracYaniti<McpRandevuBilgisi>.Hata(
                ServisHataKodu.Dogrulama,
                "baslangicTarihSaat geçerli ISO formatında olmalıdır (örn: 2026-12-20T10:30).");
        }

        if (aciklama is not null && aciklama.Trim().Length > 500)
        {
            return McpAracYaniti<McpRandevuBilgisi>.Hata(
                ServisHataKodu.Dogrulama,
                "Randevu açıklaması en fazla 500 karakter olabilir.");
        }

        var istek = new RandevuOlusturIstegi
        {
            EvcilHayvanId = evcilHayvanId,
            KlinikId = klinikId,
            HizmetId = hizmetId,
            VeterinerId = veterinerId,
            BaslangicTarihSaat = parsedBaslangic,
            Aciklama = aciklama
        };

        var sonuc = await _randevuServisi.RandevuOlusturAsync(userId, istek, cancellationToken);
        if (!sonuc.BasariliMi)
        {
            return McpAracYaniti<McpRandevuBilgisi>.Hata(sonuc.HataKodu, sonuc.Mesaj);
        }

        return McpAracYaniti<McpRandevuBilgisi>.Basari(
            McpRandevuDonustur(sonuc.Veri!),
            sonuc.Mesaj);
    }

    private (ClaimsPrincipal Principal, string UserId, RandevuErisimKapsami Kapsam) DogrulanmisKullaniciAl(ClaimsPrincipal? user)
    {
        var principal = user?.Identity?.IsAuthenticated == true
            ? user
            : _httpContextAccessor.HttpContext?.User;

        if (principal?.Identity?.IsAuthenticated != true
            || !string.Equals(principal.Identity.AuthenticationType, McpBearerAuthenticationHandler.SemaAdi, StringComparison.Ordinal))
        {
            throw new McpException("Unauthorized: MCP araçları için geçerli bir McpBearer oturumu gereklidir.");
        }

        var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new McpException("Unauthorized: Doğrulanmış kullanıcı kimliği bulunamadı.");
        }

        RandevuErisimKapsami? kapsam = principal.IsInRole(Roller.Admin)
            ? RandevuErisimKapsami.Admin
            : principal.IsInRole(Roller.Veteriner)
                ? RandevuErisimKapsami.Veteriner
                : principal.IsInRole(Roller.Uye)
                    ? RandevuErisimKapsami.Uye
                    : null;

        if (!kapsam.HasValue)
        {
            throw new McpException("Access forbidden: Kullanıcının geçerli bir rol yetkisi bulunmamaktadır.");
        }

        return (principal, userId, kapsam.Value);
    }

    private static McpRandevuBilgisi McpRandevuDonustur(RandevuOzetDto r)
    {
        return new McpRandevuBilgisi
        {
            Id = r.Id,
            EvcilHayvanId = r.EvcilHayvanId,
            EvcilHayvanAd = r.EvcilHayvanAd,
            EvcilHayvanTur = r.EvcilHayvanTur,
            SahipAdSoyad = r.SahipAdSoyad,
            KlinikId = r.KlinikId,
            KlinikAd = r.KlinikAd,
            HizmetId = r.HizmetId,
            HizmetAd = r.HizmetAd,
            VeterinerId = r.VeterinerId,
            VeterinerAdSoyad = r.VeterinerAdSoyad,
            BaslangicTarihSaat = r.BaslangicTarihSaat,
            BitisTarihSaat = r.BitisTarihSaat,
            SureDakika = r.SureDakika,
            Ucret = r.Ucret,
            Durum = r.Durum,
            DurumAdi = RandevuDurumYardimcisi.Etiket(r.Durum),
            Aciklama = r.Aciklama,
            DurumNotu = r.DurumNotu
        };
    }
}
