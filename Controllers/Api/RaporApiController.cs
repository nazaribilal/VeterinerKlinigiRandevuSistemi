using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiRandevuSistemi.Data;
using VeterinerKlinigiRandevuSistemi.Models.Dtos.Api;
using VeterinerKlinigiRandevuSistemi.Models.Entities;
using VeterinerKlinigiRandevuSistemi.Models.Enums;
using VeterinerKlinigiRandevuSistemi.Security;
using VeterinerKlinigiRandevuSistemi.Services;

namespace VeterinerKlinigiRandevuSistemi.Controllers.Api;

[Route("api/raporlar")]
[Authorize(Policy = YetkiPolitikalari.SadeceAdmin)]
public class RaporApiController : ApiControllerBase
{
    private readonly ApplicationDbContext _dbContext;

    public RaporApiController(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    /// <summary>
    /// Hizmet türüne göre durum dağılımı, gerçekleşen ciro (yalnızca Tamamlandi) ve beklenen ciro (yalnızca Onaylandi) raporu.
    /// </summary>
    [HttpGet("hizmet-ciro")]
    [ProducesResponseType(typeof(HizmetCiroRaporuApiDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiHataYanitiDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiHataYanitiDto), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiHataYanitiDto), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<HizmetCiroRaporuApiDto>> HizmetCiroRaporuGetir(
        [FromQuery] string? baslangic = null,
        [FromQuery] string? bitis = null,
        [FromQuery] int? klinikId = null,
        CancellationToken cancellationToken = default)
    {
        if (!TarihAraligiAyristir(baslangic, bitis, out var baslangicTarihi, out var bitisTarihi, out var hataMesaji))
        {
            return HataYanitiOlustur(StatusCodes.Status400BadRequest, nameof(ServisHataKodu.Dogrulama), hataMesaji!);
        }

        var sorgu = FiltreliRandevuSorgusu(baslangicTarihi, bitisTarihi, klinikId);

        var satirlar = await sorgu
            .GroupBy(r => new
            {
                r.HizmetId,
                HizmetAd = r.Hizmet.Ad,
                r.Hizmet.KlinikId,
                KlinikAd = r.Hizmet.Klinik.Ad
            })
            .Select(g => new HizmetCiroRaporSatiriDto
            {
                HizmetId = g.Key.HizmetId,
                HizmetAd = g.Key.HizmetAd,
                KlinikId = g.Key.KlinikId,
                KlinikAd = g.Key.KlinikAd,
                ToplamRandevuSayisi = g.Count(),
                BekleyenSayisi = g.Count(r => r.Durum == RandevuDurumu.Bekliyor),
                OnaylananSayisi = g.Count(r => r.Durum == RandevuDurumu.Onaylandi),
                ReddedilenSayisi = g.Count(r => r.Durum == RandevuDurumu.Reddedildi),
                IptalEdilenSayisi = g.Count(r => r.Durum == RandevuDurumu.IptalEdildi),
                TamamlananSayisi = g.Count(r => r.Durum == RandevuDurumu.Tamamlandi),
                GerceklesenCiro = g.Where(r => r.Durum == RandevuDurumu.Tamamlandi).Sum(r => (decimal?)r.Ucret) ?? 0m,
                BeklenenCiro = g.Where(r => r.Durum == RandevuDurumu.Onaylandi).Sum(r => (decimal?)r.Ucret) ?? 0m
            })
            .OrderByDescending(x => x.GerceklesenCiro)
            .ThenByDescending(x => x.ToplamRandevuSayisi)
            .ThenBy(x => x.HizmetAd)
            .ToListAsync(cancellationToken);

        return Ok(new HizmetCiroRaporuApiDto
        {
            BaslangicTarihi = baslangicTarihi,
            BitisTarihi = bitisTarihi,
            KlinikId = klinikId,
            GenelOzet = GenelOzetHesapla(satirlar),
            Hizmetler = satirlar
        });
    }

    /// <summary>
    /// Veteriner bazlı durum dağılımı, gerçekleşen ciro (yalnızca Tamamlandi) ve beklenen ciro (yalnızca Onaylandi) raporu.
    /// </summary>
    [HttpGet("veteriner-yogunluk")]
    [ProducesResponseType(typeof(VeterinerYogunlukRaporuApiDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiHataYanitiDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiHataYanitiDto), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiHataYanitiDto), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<VeterinerYogunlukRaporuApiDto>> VeterinerYogunlukRaporuGetir(
        [FromQuery] string? baslangic = null,
        [FromQuery] string? bitis = null,
        [FromQuery] int? klinikId = null,
        CancellationToken cancellationToken = default)
    {
        if (!TarihAraligiAyristir(baslangic, bitis, out var baslangicTarihi, out var bitisTarihi, out var hataMesaji))
        {
            return HataYanitiOlustur(StatusCodes.Status400BadRequest, nameof(ServisHataKodu.Dogrulama), hataMesaji!);
        }

        var sorgu = FiltreliRandevuSorgusu(baslangicTarihi, bitisTarihi, klinikId);

        var hamSatirlar = await sorgu
            .GroupBy(r => new
            {
                r.VeterinerId,
                r.Veteriner.Unvan,
                r.Veteriner.Ad,
                r.Veteriner.Soyad,
                r.Veteriner.KlinikId,
                KlinikAd = r.Veteriner.Klinik.Ad
            })
            .Select(g => new
            {
                g.Key.VeterinerId,
                g.Key.Unvan,
                g.Key.Ad,
                g.Key.Soyad,
                g.Key.KlinikId,
                g.Key.KlinikAd,
                ToplamRandevuSayisi = g.Count(),
                BekleyenSayisi = g.Count(r => r.Durum == RandevuDurumu.Bekliyor),
                OnaylananSayisi = g.Count(r => r.Durum == RandevuDurumu.Onaylandi),
                ReddedilenSayisi = g.Count(r => r.Durum == RandevuDurumu.Reddedildi),
                IptalEdilenSayisi = g.Count(r => r.Durum == RandevuDurumu.IptalEdildi),
                TamamlananSayisi = g.Count(r => r.Durum == RandevuDurumu.Tamamlandi),
                GerceklesenCiro = g.Where(r => r.Durum == RandevuDurumu.Tamamlandi).Sum(r => (decimal?)r.Ucret) ?? 0m,
                BeklenenCiro = g.Where(r => r.Durum == RandevuDurumu.Onaylandi).Sum(r => (decimal?)r.Ucret) ?? 0m
            })
            .OrderByDescending(x => x.ToplamRandevuSayisi)
            .ThenBy(x => x.Ad)
            .ToListAsync(cancellationToken);

        var satirlar = hamSatirlar.Select(x => new VeterinerYogunlukRaporSatiriDto
        {
            VeterinerId = x.VeterinerId,
            VeterinerAdSoyad = string.IsNullOrWhiteSpace(x.Unvan) ? $"{x.Ad} {x.Soyad}" : $"{x.Unvan} {x.Ad} {x.Soyad}",
            KlinikId = x.KlinikId,
            KlinikAd = x.KlinikAd,
            ToplamRandevuSayisi = x.ToplamRandevuSayisi,
            BekleyenSayisi = x.BekleyenSayisi,
            OnaylananSayisi = x.OnaylananSayisi,
            ReddedilenSayisi = x.ReddedilenSayisi,
            IptalEdilenSayisi = x.IptalEdilenSayisi,
            TamamlananSayisi = x.TamamlananSayisi,
            GerceklesenCiro = x.GerceklesenCiro,
            BeklenenCiro = x.BeklenenCiro
        }).ToList();

        return Ok(new VeterinerYogunlukRaporuApiDto
        {
            BaslangicTarihi = baslangicTarihi,
            BitisTarihi = bitisTarihi,
            KlinikId = klinikId,
            GenelOzet = GenelOzetHesapla(satirlar),
            Veterinerler = satirlar
        });
    }

    private IQueryable<Randevu> FiltreliRandevuSorgusu(DateOnly? baslangicTarihi, DateOnly? bitisTarihi, int? klinikId)
    {
        var sorgu = _dbContext.Randevular.AsNoTracking();

        if (baslangicTarihi.HasValue)
        {
            var altSinir = baslangicTarihi.Value.ToDateTime(TimeOnly.MinValue);
            sorgu = sorgu.Where(r => r.BaslangicTarihSaat >= altSinir);
        }

        if (bitisTarihi.HasValue && bitisTarihi.Value < DateOnly.MaxValue)
        {
            var ustSinir = bitisTarihi.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);
            sorgu = sorgu.Where(r => r.BaslangicTarihSaat < ustSinir);
        }

        if (klinikId.HasValue)
        {
            sorgu = sorgu.Where(r => r.Hizmet.KlinikId == klinikId.Value);
        }

        return sorgu;
    }

    private static RandevuDurumDagilimiDto GenelOzetHesapla(IEnumerable<RandevuDurumDagilimiDto> satirlar)
    {
        var liste = satirlar.ToList();
        return new RandevuDurumDagilimiDto
        {
            ToplamRandevuSayisi = liste.Sum(x => x.ToplamRandevuSayisi),
            BekleyenSayisi = liste.Sum(x => x.BekleyenSayisi),
            OnaylananSayisi = liste.Sum(x => x.OnaylananSayisi),
            ReddedilenSayisi = liste.Sum(x => x.ReddedilenSayisi),
            IptalEdilenSayisi = liste.Sum(x => x.IptalEdilenSayisi),
            TamamlananSayisi = liste.Sum(x => x.TamamlananSayisi),
            GerceklesenCiro = liste.Sum(x => x.GerceklesenCiro),
            BeklenenCiro = liste.Sum(x => x.BeklenenCiro)
        };
    }

    private static bool TarihAraligiAyristir(
        string? baslangic,
        string? bitis,
        out DateOnly? baslangicTarihi,
        out DateOnly? bitisTarihi,
        out string? hataMesaji)
    {
        baslangicTarihi = null;
        bitisTarihi = null;
        hataMesaji = null;

        if (!string.IsNullOrWhiteSpace(baslangic))
        {
            if (!DateOnly.TryParseExact(baslangic.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedBaslangic))
            {
                hataMesaji = "Geçerli bir baslangic tarihi giriniz (YYYY-AA-GG).";
                return false;
            }
            baslangicTarihi = parsedBaslangic;
        }

        if (!string.IsNullOrWhiteSpace(bitis))
        {
            if (!DateOnly.TryParseExact(bitis.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedBitis))
            {
                hataMesaji = "Geçerli bir bitis tarihi giriniz (YYYY-AA-GG).";
                return false;
            }
            bitisTarihi = parsedBitis;
        }

        if (baslangicTarihi.HasValue && bitisTarihi.HasValue && baslangicTarihi.Value > bitisTarihi.Value)
        {
            hataMesaji = "Başlangıç tarihi bitiş tarihinden büyük olamaz.";
            return false;
        }

        return true;
    }
}
