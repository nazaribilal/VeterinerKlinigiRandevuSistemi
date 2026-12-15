using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiRandevuSistemi.Data;
using VeterinerKlinigiRandevuSistemi.Models.Dtos.Api;
using VeterinerKlinigiRandevuSistemi.Services;

namespace VeterinerKlinigiRandevuSistemi.Controllers.Api;

[Route("api/veterinerler")]
[AllowAnonymous]
public class VeterinerApiController : ApiControllerBase
{
    private readonly ApplicationDbContext _dbContext;
    private readonly IRandevuServisi _randevuServisi;

    public VeterinerApiController(ApplicationDbContext dbContext, IRandevuServisi randevuServisi)
    {
        _dbContext = dbContext;
        _randevuServisi = randevuServisi;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<VeterinerApiDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<VeterinerApiDto>>> VeterinerleriListele(
        [FromQuery] int? klinikId = null,
        [FromQuery] int? uzmanlikId = null,
        [FromQuery] int? hizmetId = null,
        CancellationToken cancellationToken = default)
    {
        var sorgu = _dbContext.Veterinerler
            .AsNoTracking()
            .Where(v => v.AktifMi && v.Klinik.AktifMi);

        if (klinikId.HasValue)
        {
            sorgu = sorgu.Where(v => v.KlinikId == klinikId.Value);
        }

        if (uzmanlikId.HasValue)
        {
            sorgu = sorgu.Where(v => v.VeterinerUzmanliklar.Any(vu => vu.UzmanlikId == uzmanlikId.Value));
        }

        if (hizmetId.HasValue)
        {
            sorgu = sorgu.Where(v => v.VeterinerHizmetler.Any(vh => vh.HizmetId == hizmetId.Value));
        }

        var veterinerler = await sorgu
            .OrderBy(v => v.Ad)
            .ThenBy(v => v.Soyad)
            .Select(v => new
            {
                v.Id,
                v.KlinikId,
                KlinikAd = v.Klinik.Ad,
                v.Ad,
                v.Soyad,
                v.Unvan,
                v.Telefon,
                v.Eposta,
                Uzmanliklar = v.VeterinerUzmanliklar
                    .OrderBy(vu => vu.Uzmanlik.Ad)
                    .Select(vu => vu.Uzmanlik.Ad)
                    .ToList(),
                Hizmetler = v.VeterinerHizmetler
                    .Where(vh => vh.Hizmet.AktifMi)
                    .OrderBy(vh => vh.Hizmet.Ad)
                    .Select(vh => new HizmetApiDto
                    {
                        Id = vh.Hizmet.Id,
                        KlinikId = vh.Hizmet.KlinikId,
                        KlinikAd = v.Klinik.Ad,
                        Ad = vh.Hizmet.Ad,
                        Aciklama = vh.Hizmet.Aciklama,
                        SureDakika = vh.Hizmet.SureDakika,
                        Ucret = vh.Hizmet.Ucret
                    })
                    .ToList(),
                CalismaSaatleri = v.CalismaSaatleri
                    .Where(c => c.AktifMi)
                    .OrderBy(c => c.Gun)
                    .ThenBy(c => c.BaslangicSaati)
                    .Select(c => new
                    {
                        c.Id,
                        c.Gun,
                        c.BaslangicSaati,
                        c.BitisSaati
                    })
                    .ToList()
            })
            .ToListAsync(cancellationToken);

        var sonuc = veterinerler.Select(v => new VeterinerApiDto
        {
            Id = v.Id,
            KlinikId = v.KlinikId,
            KlinikAd = v.KlinikAd,
            AdSoyad = string.IsNullOrWhiteSpace(v.Unvan) ? $"{v.Ad} {v.Soyad}" : $"{v.Unvan} {v.Ad} {v.Soyad}",
            Unvan = v.Unvan,
            Telefon = v.Telefon,
            Eposta = v.Eposta,
            Uzmanliklar = v.Uzmanliklar,
            Hizmetler = v.Hizmetler,
            CalismaSaatleri = v.CalismaSaatleri.Select(c => new CalismaSaatiApiDto
            {
                Id = c.Id,
                Gun = c.Gun,
                GunAdi = GunAdiGetir(c.Gun),
                BaslangicSaati = c.BaslangicSaati.ToString(@"hh\:mm"),
                BitisSaati = c.BitisSaati.ToString(@"hh\:mm")
            }).ToList()
        }).ToList();

        return Ok(sonuc);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(VeterinerApiDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiHataYanitiDto), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<VeterinerApiDto>> VeterinerDetayGetir(
        int id,
        CancellationToken cancellationToken = default)
    {
        var v = await _dbContext.Veterinerler
            .AsNoTracking()
            .Where(x => x.Id == id && x.AktifMi && x.Klinik.AktifMi)
            .Select(x => new
            {
                x.Id,
                x.KlinikId,
                KlinikAd = x.Klinik.Ad,
                x.Ad,
                x.Soyad,
                x.Unvan,
                x.Telefon,
                x.Eposta,
                Uzmanliklar = x.VeterinerUzmanliklar
                    .OrderBy(vu => vu.Uzmanlik.Ad)
                    .Select(vu => vu.Uzmanlik.Ad)
                    .ToList(),
                Hizmetler = x.VeterinerHizmetler
                    .Where(vh => vh.Hizmet.AktifMi)
                    .OrderBy(vh => vh.Hizmet.Ad)
                    .Select(vh => new HizmetApiDto
                    {
                        Id = vh.Hizmet.Id,
                        KlinikId = vh.Hizmet.KlinikId,
                        KlinikAd = x.Klinik.Ad,
                        Ad = vh.Hizmet.Ad,
                        Aciklama = vh.Hizmet.Aciklama,
                        SureDakika = vh.Hizmet.SureDakika,
                        Ucret = vh.Hizmet.Ucret
                    })
                    .ToList(),
                CalismaSaatleri = x.CalismaSaatleri
                    .Where(c => c.AktifMi)
                    .OrderBy(c => c.Gun)
                    .ThenBy(c => c.BaslangicSaati)
                    .Select(c => new
                    {
                        c.Id,
                        c.Gun,
                        c.BaslangicSaati,
                        c.BitisSaati
                    })
                    .ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (v is null)
        {
            return HataYanitiOlustur(
                StatusCodes.Status404NotFound,
                nameof(ServisHataKodu.Bulunamadi),
                "Veteriner hekim kaydı bulunamadı.");
        }

        return Ok(new VeterinerApiDto
        {
            Id = v.Id,
            KlinikId = v.KlinikId,
            KlinikAd = v.KlinikAd,
            AdSoyad = string.IsNullOrWhiteSpace(v.Unvan) ? $"{v.Ad} {v.Soyad}" : $"{v.Unvan} {v.Ad} {v.Soyad}",
            Unvan = v.Unvan,
            Telefon = v.Telefon,
            Eposta = v.Eposta,
            Uzmanliklar = v.Uzmanliklar,
            Hizmetler = v.Hizmetler,
            CalismaSaatleri = v.CalismaSaatleri.Select(c => new CalismaSaatiApiDto
            {
                Id = c.Id,
                Gun = c.Gun,
                GunAdi = GunAdiGetir(c.Gun),
                BaslangicSaati = c.BaslangicSaati.ToString(@"hh\:mm"),
                BitisSaati = c.BitisSaati.ToString(@"hh\:mm")
            }).ToList()
        });
    }

    /// <summary>
    /// Hekim keşfi: Belirli tarihte seçilen hizmet için uygun hekimleri ortak IRandevuServisi üzerinden gruplayarak listeler.
    /// </summary>
    [HttpGet("uygun")]
    [ProducesResponseType(typeof(IReadOnlyList<UygunVeterinerApiDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiHataYanitiDto), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<UygunVeterinerApiDto>>> UygunVeterinerleriGetir(
        [FromQuery] int hizmetId,
        [FromQuery] string? tarih,
        CancellationToken cancellationToken = default)
    {
        if (hizmetId <= 0)
        {
            return HataYanitiOlustur(
                StatusCodes.Status400BadRequest,
                nameof(ServisHataKodu.Dogrulama),
                "Geçerli bir hizmetId parametresi gereklidir.");
        }

        if (string.IsNullOrWhiteSpace(tarih)
            || !DateOnly.TryParseExact(tarih.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var seciliTarih))
        {
            return HataYanitiOlustur(
                StatusCodes.Status400BadRequest,
                nameof(ServisHataKodu.Dogrulama),
                "Geçerli bir tarih parametresi gereklidir (YYYY-AA-GG).");
        }

        var slotSonucu = await _randevuServisi.UygunSaatleriGetirAsync(
            hizmetId,
            seciliTarih,
            veterinerId: null,
            cancellationToken);

        if (!slotSonucu.BasariliMi)
        {
            return ServisHatasiniDon(slotSonucu);
        }

        var slotlar = slotSonucu.Veri ?? [];
        if (slotlar.Count == 0)
        {
            return Ok(Array.Empty<UygunVeterinerApiDto>());
        }

        var gruplar = slotlar
            .GroupBy(s => s.VeterinerId)
            .ToList();

        var uygunVetIdleri = gruplar.Select(g => g.Key).ToList();

        var vetMetaveri = await _dbContext.Veterinerler
            .AsNoTracking()
            .Where(v => uygunVetIdleri.Contains(v.Id))
            .Select(v => new
            {
                v.Id,
                v.KlinikId,
                KlinikAd = v.Klinik.Ad,
                Uzmanliklar = v.VeterinerUzmanliklar
                    .OrderBy(vu => vu.Uzmanlik.Ad)
                    .Select(vu => vu.Uzmanlik.Ad)
                    .ToList()
            })
            .ToDictionaryAsync(v => v.Id, cancellationToken);

        var sonuc = gruplar
            .Select(g =>
            {
                var siraliSlotlar = g.OrderBy(s => s.BaslangicTarihSaat).ToList();
                var meta = vetMetaveri.GetValueOrDefault(g.Key);

                return new UygunVeterinerApiDto
                {
                    VeterinerId = g.Key,
                    VeterinerAdSoyad = siraliSlotlar[0].VeterinerAdSoyad,
                    KlinikId = meta?.KlinikId ?? 0,
                    KlinikAd = meta?.KlinikAd ?? string.Empty,
                    Uzmanliklar = meta?.Uzmanliklar ?? [],
                    UygunSlotSayisi = siraliSlotlar.Count,
                    IlkUygunSaat = siraliSlotlar[0].SaatDegeri,
                    SonUygunSaat = siraliSlotlar[^1].SaatDegeri
                };
            })
            .OrderBy(v => v.VeterinerAdSoyad)
            .ToList();

        return Ok(sonuc);
    }
}
