using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiRandevuSistemi.Data;
using VeterinerKlinigiRandevuSistemi.Models.Dtos.Api;
using VeterinerKlinigiRandevuSistemi.Models.Entities;
using VeterinerKlinigiRandevuSistemi.Models.Enums;

namespace VeterinerKlinigiRandevuSistemi.Services;

public class AsiTakvimiServisi : IAsiTakvimiServisi
{
    private readonly ApplicationDbContext _dbContext;

    public AsiTakvimiServisi(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<EvcilHayvanApiDto>> YetkiliEvcilHayvanlariListeleAsync(
        string kullaniciId,
        RandevuErisimKapsami kapsam,
        string? tur = null,
        string? arama = null,
        CancellationToken cancellationToken = default)
    {
        var sorgu = YetkiliEvcilHayvanSorgusu(kullaniciId, kapsam);

        if (!string.IsNullOrWhiteSpace(tur))
        {
            var temizTur = tur.Trim();
            sorgu = sorgu.Where(e => e.Tur == temizTur);
        }

        if (!string.IsNullOrWhiteSpace(arama))
        {
            var temizArama = arama.Trim();
            sorgu = sorgu.Where(e => e.Ad.Contains(temizArama) || e.Irk.Contains(temizArama));
        }

        return await EvcilHayvanProjeksiyonu(sorgu)
            .OrderBy(e => e.Ad)
            .ToListAsync(cancellationToken);
    }

    public Task<EvcilHayvanApiDto?> YetkiliEvcilHayvanDetayGetirAsync(
        int evcilHayvanId,
        string kullaniciId,
        RandevuErisimKapsami kapsam,
        CancellationToken cancellationToken = default)
    {
        var sorgu = YetkiliEvcilHayvanSorgusu(kullaniciId, kapsam)
            .Where(e => e.Id == evcilHayvanId);

        return EvcilHayvanProjeksiyonu(sorgu).FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<AsiTakvimiApiDto?> AsiTakvimiGetirAsync(
        int evcilHayvanId,
        string kullaniciId,
        RandevuErisimKapsami kapsam,
        int yaklasanGun = 30,
        CancellationToken cancellationToken = default)
    {
        var pencere = Math.Clamp(yaklasanGun, 1, 365);

        var hayvan = await YetkiliEvcilHayvanSorgusu(kullaniciId, kapsam)
            .Where(e => e.Id == evcilHayvanId)
            .Select(e => new
            {
                e.Id,
                e.Ad,
                e.Tur,
                SahipAdSoyad = e.EvcilHayvanSahibi.Ad + " " + e.EvcilHayvanSahibi.Soyad,
                Asilar = e.AsiKayitlari
                    .OrderByDescending(a => a.YapildigiTarih)
                    .Select(a => new
                    {
                        a.Id,
                        a.EvcilHayvanId,
                        a.AsiAdi,
                        a.YapildigiTarih,
                        a.SonrakiDozTarihi,
                        a.Notlar
                    })
                    .ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (hayvan is null)
        {
            return null;
        }

        return AsiTakvimiOlustur(
            hayvan.Id,
            hayvan.Ad,
            hayvan.Tur,
            hayvan.SahipAdSoyad,
            hayvan.Asilar.Select(a => (a.Id, a.EvcilHayvanId, a.AsiAdi, a.YapildigiTarih, a.SonrakiDozTarihi, a.Notlar)),
            pencere);
    }

    public async Task<IReadOnlyList<AsiTakvimiApiDto>> HayvanAdinaGoreAsiTakvimiGetirAsync(
        string hayvanAdi,
        string kullaniciId,
        RandevuErisimKapsami kapsam,
        int yaklasanGun = 30,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(hayvanAdi))
        {
            return [];
        }

        var pencere = Math.Clamp(yaklasanGun, 1, 365);
        var aranan = hayvanAdi.Trim();

        var hayvanlar = await YetkiliEvcilHayvanSorgusu(kullaniciId, kapsam)
            .Where(e => e.Ad.Contains(aranan))
            .OrderBy(e => e.Ad)
            .Select(e => new
            {
                e.Id,
                e.Ad,
                e.Tur,
                SahipAdSoyad = e.EvcilHayvanSahibi.Ad + " " + e.EvcilHayvanSahibi.Soyad,
                Asilar = e.AsiKayitlari
                    .OrderByDescending(a => a.YapildigiTarih)
                    .Select(a => new
                    {
                        a.Id,
                        a.EvcilHayvanId,
                        a.AsiAdi,
                        a.YapildigiTarih,
                        a.SonrakiDozTarihi,
                        a.Notlar
                    })
                    .ToList()
            })
            .ToListAsync(cancellationToken);

        return hayvanlar
            .Select(h => AsiTakvimiOlustur(
                h.Id,
                h.Ad,
                h.Tur,
                h.SahipAdSoyad,
                h.Asilar.Select(a => (a.Id, a.EvcilHayvanId, a.AsiAdi, a.YapildigiTarih, a.SonrakiDozTarihi, a.Notlar)),
                pencere))
            .ToList();
    }

    private IQueryable<EvcilHayvan> YetkiliEvcilHayvanSorgusu(string kullaniciId, RandevuErisimKapsami kapsam)
    {
        var temel = _dbContext.EvcilHayvanlar.AsNoTracking();

        if (kapsam == RandevuErisimKapsami.Admin)
        {
            return temel;
        }

        if (string.IsNullOrWhiteSpace(kullaniciId))
        {
            return temel.Where(_ => false);
        }

        return kapsam switch
        {
            // Veteriner yalnızca kendisine atanmış Bekliyor / Onaylandi / Tamamlandi randevusu bulunan hayvanlara erişebilir.
            RandevuErisimKapsami.Veteriner => temel.Where(e =>
                e.Randevular.Any(r =>
                    r.Veteriner.KullaniciId == kullaniciId
                    && (r.Durum == RandevuDurumu.Bekliyor
                        || r.Durum == RandevuDurumu.Onaylandi
                        || r.Durum == RandevuDurumu.Tamamlandi))),
            _ => temel.Where(e => e.EvcilHayvanSahibi.KullaniciId == kullaniciId)
        };
    }

    private static IQueryable<EvcilHayvanApiDto> EvcilHayvanProjeksiyonu(IQueryable<EvcilHayvan> sorgu)
    {
        return sorgu.Select(e => new EvcilHayvanApiDto
        {
            Id = e.Id,
            Ad = e.Ad,
            Tur = e.Tur,
            Irk = e.Irk,
            DogumTarihi = DateOnly.FromDateTime(e.DogumTarihi),
            KiloKg = e.KiloKg,
            Notlar = e.Notlar,
            AktifMi = e.AktifMi,
            SahipAdSoyad = e.EvcilHayvanSahibi.Ad + " " + e.EvcilHayvanSahibi.Soyad,
            AsiKaydiSayisi = e.AsiKayitlari.Count,
            RandevuSayisi = e.Randevular.Count
        });
    }

    private static AsiTakvimiApiDto AsiTakvimiOlustur(
        int evcilHayvanId,
        string evcilHayvanAd,
        string evcilHayvanTur,
        string sahipAdSoyad,
        IEnumerable<(int Id, int EvcilHayvanId, string AsiAdi, DateTime YapildigiTarih, DateTime? SonrakiDozTarihi, string? Notlar)> asilar,
        int yaklasanGun)
    {
        var bugun = DateOnly.FromDateTime(DateTime.Today);
        var yaklasanSinir = bugun.AddDays(yaklasanGun);

        var tumAsilar = asilar
            .Select(a =>
            {
                var sonrakiDoz = a.SonrakiDozTarihi.HasValue
                    ? DateOnly.FromDateTime(a.SonrakiDozTarihi.Value)
                    : (DateOnly?)null;

                return new AsiKaydiApiDto
                {
                    Id = a.Id,
                    EvcilHayvanId = a.EvcilHayvanId,
                    AsiAdi = a.AsiAdi,
                    YapildigiTarih = DateOnly.FromDateTime(a.YapildigiTarih),
                    SonrakiDozTarihi = sonrakiDoz,
                    SonrakiDozaKalanGun = sonrakiDoz.HasValue ? sonrakiDoz.Value.DayNumber - bugun.DayNumber : null,
                    Notlar = a.Notlar
                };
            })
            .OrderByDescending(a => a.YapildigiTarih)
            .ToList();

        var yaklasanlar = tumAsilar
            .Where(a => a.SonrakiDozTarihi.HasValue
                        && a.SonrakiDozTarihi.Value >= bugun
                        && a.SonrakiDozTarihi.Value <= yaklasanSinir)
            .OrderBy(a => a.SonrakiDozTarihi)
            .ToList();

        var gecikmisler = tumAsilar
            .Where(a => a.SonrakiDozTarihi.HasValue && a.SonrakiDozTarihi.Value < bugun)
            .OrderBy(a => a.SonrakiDozTarihi)
            .ToList();

        return new AsiTakvimiApiDto
        {
            EvcilHayvanId = evcilHayvanId,
            EvcilHayvanAd = evcilHayvanAd,
            EvcilHayvanTur = evcilHayvanTur,
            SahipAdSoyad = sahipAdSoyad,
            YaklasanGunPenceresi = yaklasanGun,
            GecmisAsilar = tumAsilar,
            YaklasanAsilar = yaklasanlar,
            GecikmisAsilar = gecikmisler
        };
    }
}
