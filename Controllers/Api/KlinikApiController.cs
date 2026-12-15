using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiRandevuSistemi.Data;
using VeterinerKlinigiRandevuSistemi.Models.Dtos.Api;
using VeterinerKlinigiRandevuSistemi.Services;

namespace VeterinerKlinigiRandevuSistemi.Controllers.Api;

[Route("api/klinikler")]
[AllowAnonymous]
public class KlinikApiController : ApiControllerBase
{
    private readonly ApplicationDbContext _dbContext;

    public KlinikApiController(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<KlinikApiDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<KlinikApiDto>>> KlinikleriListele(
        [FromQuery] string? arama = null,
        CancellationToken cancellationToken = default)
    {
        var sorgu = _dbContext.Klinikler
            .AsNoTracking()
            .Where(k => k.AktifMi);

        if (!string.IsNullOrWhiteSpace(arama))
        {
            var temizArama = arama.Trim();
            sorgu = sorgu.Where(k => k.Ad.Contains(temizArama) || k.Adres.Contains(temizArama));
        }

        var klinikler = await sorgu
            .OrderBy(k => k.Ad)
            .Select(k => new
            {
                k.Id,
                k.Ad,
                k.Adres,
                k.Telefon,
                k.Eposta,
                k.AcilisSaati,
                k.KapanisSaati,
                k.CalismaGunleri,
                k.Aciklama,
                AktifHizmetSayisi = k.Hizmetler.Count(h => h.AktifMi),
                AktifVeterinerSayisi = k.Veterinerler.Count(v => v.AktifMi)
            })
            .ToListAsync(cancellationToken);

        var sonuc = klinikler.Select(k => new KlinikApiDto
        {
            Id = k.Id,
            Ad = k.Ad,
            Adres = k.Adres,
            Telefon = k.Telefon,
            Eposta = k.Eposta,
            AcilisSaati = k.AcilisSaati.ToString(@"hh\:mm"),
            KapanisSaati = k.KapanisSaati.ToString(@"hh\:mm"),
            CalismaGunleri = k.CalismaGunleri,
            Aciklama = k.Aciklama,
            AktifHizmetSayisi = k.AktifHizmetSayisi,
            AktifVeterinerSayisi = k.AktifVeterinerSayisi
        }).ToList();

        return Ok(sonuc);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(KlinikApiDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiHataYanitiDto), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<KlinikApiDto>> KlinikDetayGetir(
        int id,
        CancellationToken cancellationToken = default)
    {
        var k = await _dbContext.Klinikler
            .AsNoTracking()
            .Where(x => x.Id == id && x.AktifMi)
            .Select(x => new
            {
                x.Id,
                x.Ad,
                x.Adres,
                x.Telefon,
                x.Eposta,
                x.AcilisSaati,
                x.KapanisSaati,
                x.CalismaGunleri,
                x.Aciklama,
                AktifHizmetSayisi = x.Hizmetler.Count(h => h.AktifMi),
                AktifVeterinerSayisi = x.Veterinerler.Count(v => v.AktifMi)
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (k is null)
        {
            return HataYanitiOlustur(
                StatusCodes.Status404NotFound,
                nameof(ServisHataKodu.Bulunamadi),
                "Klinik kaydı bulunamadı.");
        }

        return Ok(new KlinikApiDto
        {
            Id = k.Id,
            Ad = k.Ad,
            Adres = k.Adres,
            Telefon = k.Telefon,
            Eposta = k.Eposta,
            AcilisSaati = k.AcilisSaati.ToString(@"hh\:mm"),
            KapanisSaati = k.KapanisSaati.ToString(@"hh\:mm"),
            CalismaGunleri = k.CalismaGunleri,
            Aciklama = k.Aciklama,
            AktifHizmetSayisi = k.AktifHizmetSayisi,
            AktifVeterinerSayisi = k.AktifVeterinerSayisi
        });
    }

    [HttpGet("{id:int}/hizmetler")]
    [ProducesResponseType(typeof(IReadOnlyList<HizmetApiDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiHataYanitiDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiHataYanitiDto), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<HizmetApiDto>>> KlinikHizmetleriniListele(
        int id,
        [FromQuery] decimal? minUcret = null,
        [FromQuery] decimal? maxUcret = null,
        [FromQuery] int? maxSureDakika = null,
        CancellationToken cancellationToken = default)
    {
        if (minUcret.HasValue && maxUcret.HasValue && minUcret.Value > maxUcret.Value)
        {
            return HataYanitiOlustur(
                StatusCodes.Status400BadRequest,
                nameof(ServisHataKodu.Dogrulama),
                "Minimum ücret maksimum ücretten büyük olamaz.");
        }

        var klinikVarMi = await _dbContext.Klinikler
            .AsNoTracking()
            .AnyAsync(k => k.Id == id && k.AktifMi, cancellationToken);

        if (!klinikVarMi)
        {
            return HataYanitiOlustur(
                StatusCodes.Status404NotFound,
                nameof(ServisHataKodu.Bulunamadi),
                "Klinik kaydı bulunamadı.");
        }

        var sorgu = _dbContext.Hizmetler
            .AsNoTracking()
            .Where(h => h.KlinikId == id && h.AktifMi);

        if (minUcret.HasValue)
        {
            sorgu = sorgu.Where(h => h.Ucret >= minUcret.Value);
        }

        if (maxUcret.HasValue)
        {
            sorgu = sorgu.Where(h => h.Ucret <= maxUcret.Value);
        }

        if (maxSureDakika.HasValue)
        {
            sorgu = sorgu.Where(h => h.SureDakika <= maxSureDakika.Value);
        }

        var hizmetler = await sorgu
            .OrderBy(h => h.Ad)
            .Select(h => new HizmetApiDto
            {
                Id = h.Id,
                KlinikId = h.KlinikId,
                KlinikAd = h.Klinik.Ad,
                Ad = h.Ad,
                Aciklama = h.Aciklama,
                SureDakika = h.SureDakika,
                Ucret = h.Ucret
            })
            .ToListAsync(cancellationToken);

        return Ok(hizmetler);
    }
}
