using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigiRandevuSistemi.Models.Dtos.Api;
using VeterinerKlinigiRandevuSistemi.Models.Enums;
using VeterinerKlinigiRandevuSistemi.Models.Identity;
using VeterinerKlinigiRandevuSistemi.Security;
using VeterinerKlinigiRandevuSistemi.Services;

namespace VeterinerKlinigiRandevuSistemi.Controllers.Api;

[Route("api/randevular")]
[Authorize]
public class RandevuApiController : ApiControllerBase
{
    private readonly IRandevuServisi _randevuServisi;

    public RandevuApiController(IRandevuServisi randevuServisi)
    {
        _randevuServisi = randevuServisi;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<RandevuApiDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiHataYanitiDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiHataYanitiDto), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<RandevuApiDto>>> RandevulariListele(
        [FromQuery] RandevuDurumu? durum = null,
        [FromQuery] int? veterinerId = null,
        [FromQuery] string? baslangic = null,
        [FromQuery] string? bitis = null,
        CancellationToken cancellationToken = default)
    {
        var userId = KullaniciIdGetir();
        var kapsam = ErisimKapsaminiBelirle();

        if (string.IsNullOrEmpty(userId))
        {
            return HataYanitiOlustur(StatusCodes.Status401Unauthorized, nameof(ServisHataKodu.Yetkisiz), "Oturum açmanız gerekmektedir.");
        }

        if (!kapsam.HasValue)
        {
            return HataYanitiOlustur(StatusCodes.Status403Forbidden, nameof(ServisHataKodu.Yetkisiz), "Bu işlem için yetkiniz bulunmamaktadır.");
        }

        DateOnly? baslangicTarihi = null;
        DateOnly? bitisTarihi = null;

        if (!string.IsNullOrWhiteSpace(baslangic))
        {
            if (!DateOnly.TryParseExact(baslangic.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedBaslangic))
            {
                return HataYanitiOlustur(StatusCodes.Status400BadRequest, nameof(ServisHataKodu.Dogrulama), "Geçerli bir baslangic tarihi giriniz (YYYY-AA-GG).");
            }
            baslangicTarihi = parsedBaslangic;
        }

        if (!string.IsNullOrWhiteSpace(bitis))
        {
            if (!DateOnly.TryParseExact(bitis.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedBitis))
            {
                return HataYanitiOlustur(StatusCodes.Status400BadRequest, nameof(ServisHataKodu.Dogrulama), "Geçerli bir bitis tarihi giriniz (YYYY-AA-GG).");
            }
            bitisTarihi = parsedBitis;
        }

        if (baslangicTarihi.HasValue && bitisTarihi.HasValue && baslangicTarihi.Value > bitisTarihi.Value)
        {
            return HataYanitiOlustur(StatusCodes.Status400BadRequest, nameof(ServisHataKodu.Dogrulama), "Başlangıç tarihi bitiş tarihinden büyük olamaz.");
        }

        var liste = await _randevuServisi.RandevulariListeleAsync(
            userId,
            kapsam.Value,
            durum,
            kapsam.Value == RandevuErisimKapsami.Admin ? veterinerId : null,
            cancellationToken);

        IEnumerable<RandevuOzetDto> filtrelenmis = liste;
        if (baslangicTarihi.HasValue)
        {
            var altSinir = baslangicTarihi.Value.ToDateTime(TimeOnly.MinValue);
            filtrelenmis = filtrelenmis.Where(r => r.BaslangicTarihSaat >= altSinir);
        }

        if (bitisTarihi.HasValue && bitisTarihi.Value < DateOnly.MaxValue)
        {
            var ustSinir = bitisTarihi.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);
            filtrelenmis = filtrelenmis.Where(r => r.BaslangicTarihSaat < ustSinir);
        }

        return Ok(filtrelenmis.Select(RandevuDtoDonustur).ToList());
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(RandevuApiDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiHataYanitiDto), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiHataYanitiDto), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RandevuApiDto>> DetayGetir(
        int id,
        CancellationToken cancellationToken = default)
    {
        var userId = KullaniciIdGetir();
        var kapsam = ErisimKapsaminiBelirle();

        if (string.IsNullOrEmpty(userId))
        {
            return HataYanitiOlustur(StatusCodes.Status401Unauthorized, nameof(ServisHataKodu.Yetkisiz), "Oturum açmanız gerekmektedir.");
        }

        if (!kapsam.HasValue)
        {
            return HataYanitiOlustur(StatusCodes.Status403Forbidden, nameof(ServisHataKodu.Yetkisiz), "Bu işlem için yetkiniz bulunmamaktadır.");
        }

        var randevu = await _randevuServisi.RandevuDetayGetirAsync(id, userId, kapsam.Value, cancellationToken);
        if (randevu is null)
        {
            return HataYanitiOlustur(
                StatusCodes.Status404NotFound,
                nameof(ServisHataKodu.Bulunamadi),
                "Randevu kaydı bulunamadı.");
        }

        return Ok(RandevuDtoDonustur(randevu));
    }

    /// <summary>
    /// Rezervasyon slot seçimi: Seçilen hizmet ve tarih için rezerve edilebilir tam saat dilimlerini IRandevuServisi üzerinden döner.
    /// </summary>
    [HttpGet("uygun-saatler")]
    [ProducesResponseType(typeof(IReadOnlyList<UygunSaatDilimiDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiHataYanitiDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiHataYanitiDto), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<UygunSaatDilimiDto>>> UygunSaatleriGetir(
        [FromQuery] int hizmetId,
        [FromQuery] string? tarih,
        [FromQuery] int? veterinerId = null,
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

        var sonuc = await _randevuServisi.UygunSaatleriGetirAsync(
            hizmetId,
            seciliTarih,
            veterinerId,
            cancellationToken);

        if (!sonuc.BasariliMi)
        {
            return ServisHatasiniDon(sonuc);
        }

        return Ok(sonuc.Veri ?? []);
    }

    [HttpPost]
    [Authorize(Policy = YetkiPolitikalari.SadeceUye)]
    [ValidateAntiForgeryToken]
    [ProducesResponseType(typeof(RandevuApiDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiHataYanitiDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiHataYanitiDto), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiHataYanitiDto), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiHataYanitiDto), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiHataYanitiDto), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiHataYanitiDto), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<RandevuApiDto>> Olustur(
        [FromBody] RandevuOlusturApiIstegi istek,
        CancellationToken cancellationToken = default)
    {
        var userId = KullaniciIdGetir();
        if (string.IsNullOrEmpty(userId))
        {
            return HataYanitiOlustur(StatusCodes.Status401Unauthorized, nameof(ServisHataKodu.Yetkisiz), "Oturum açmanız gerekmektedir.");
        }

        var servisIstegi = new RandevuOlusturIstegi
        {
            EvcilHayvanId = istek.EvcilHayvanId,
            KlinikId = istek.KlinikId,
            HizmetId = istek.HizmetId,
            VeterinerId = istek.VeterinerId,
            BaslangicTarihSaat = istek.BaslangicTarihSaat,
            Aciklama = istek.Aciklama
        };

        var sonuc = await _randevuServisi.RandevuOlusturAsync(userId, servisIstegi, cancellationToken);
        if (!sonuc.BasariliMi)
        {
            return ServisHatasiniDon(sonuc);
        }

        var dto = RandevuDtoDonustur(sonuc.Veri!);
        return CreatedAtAction(nameof(DetayGetir), new { id = dto.Id }, dto);
    }

    [HttpPost("{id:int}/onayla")]
    [Authorize(Policy = YetkiPolitikalari.VeterinerVeyaAdmin)]
    [ValidateAntiForgeryToken]
    [ProducesResponseType(typeof(RandevuApiDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiHataYanitiDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiHataYanitiDto), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiHataYanitiDto), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiHataYanitiDto), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiHataYanitiDto), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiHataYanitiDto), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<RandevuApiDto>> Onayla(
        int id,
        [FromBody] RandevuDurumIslemApiIstegi? istek = null,
        CancellationToken cancellationToken = default)
    {
        var userId = KullaniciIdGetir();
        if (string.IsNullOrEmpty(userId))
        {
            return HataYanitiOlustur(StatusCodes.Status401Unauthorized, nameof(ServisHataKodu.Yetkisiz), "Oturum açmanız gerekmektedir.");
        }

        var adminMi = User.IsInRole(Roller.Admin);
        var sonuc = await _randevuServisi.RandevuOnaylaAsync(id, userId, adminMi, istek?.DurumNotu, cancellationToken);
        if (!sonuc.BasariliMi)
        {
            return ServisHatasiniDon(sonuc);
        }

        return Ok(RandevuDtoDonustur(sonuc.Veri!));
    }

    [HttpPost("{id:int}/reddet")]
    [Authorize(Policy = YetkiPolitikalari.VeterinerVeyaAdmin)]
    [ValidateAntiForgeryToken]
    [ProducesResponseType(typeof(RandevuApiDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiHataYanitiDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiHataYanitiDto), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiHataYanitiDto), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiHataYanitiDto), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiHataYanitiDto), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiHataYanitiDto), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<RandevuApiDto>> Reddet(
        int id,
        [FromBody] RandevuDurumIslemApiIstegi? istek = null,
        CancellationToken cancellationToken = default)
    {
        var userId = KullaniciIdGetir();
        if (string.IsNullOrEmpty(userId))
        {
            return HataYanitiOlustur(StatusCodes.Status401Unauthorized, nameof(ServisHataKodu.Yetkisiz), "Oturum açmanız gerekmektedir.");
        }

        var adminMi = User.IsInRole(Roller.Admin);
        var sonuc = await _randevuServisi.RandevuReddetAsync(id, userId, adminMi, istek?.DurumNotu, cancellationToken);
        if (!sonuc.BasariliMi)
        {
            return ServisHatasiniDon(sonuc);
        }

        return Ok(RandevuDtoDonustur(sonuc.Veri!));
    }

    [HttpPost("{id:int}/iptal")]
    [ValidateAntiForgeryToken]
    [ProducesResponseType(typeof(RandevuApiDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiHataYanitiDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiHataYanitiDto), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiHataYanitiDto), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiHataYanitiDto), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiHataYanitiDto), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiHataYanitiDto), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<RandevuApiDto>> IptalEt(
        int id,
        [FromBody] RandevuDurumIslemApiIstegi? istek = null,
        CancellationToken cancellationToken = default)
    {
        var userId = KullaniciIdGetir();
        if (string.IsNullOrEmpty(userId))
        {
            return HataYanitiOlustur(StatusCodes.Status401Unauthorized, nameof(ServisHataKodu.Yetkisiz), "Oturum açmanız gerekmektedir.");
        }

        var adminMi = User.IsInRole(Roller.Admin);
        var uyeMi = User.IsInRole(Roller.Uye);
        if (!adminMi && !uyeMi)
        {
            return HataYanitiOlustur(
                StatusCodes.Status403Forbidden,
                nameof(ServisHataKodu.Yetkisiz),
                "Veteriner kullanıcılar bu uç üzerinden randevu iptali yapamaz.");
        }

        var sonuc = await _randevuServisi.RandevuIptalEtAsync(id, userId, adminMi, istek?.DurumNotu, cancellationToken);
        if (!sonuc.BasariliMi)
        {
            return ServisHatasiniDon(sonuc);
        }

        return Ok(RandevuDtoDonustur(sonuc.Veri!));
    }

    [HttpPost("{id:int}/tamamla")]
    [Authorize(Policy = YetkiPolitikalari.VeterinerVeyaAdmin)]
    [ValidateAntiForgeryToken]
    [ProducesResponseType(typeof(RandevuApiDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiHataYanitiDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiHataYanitiDto), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiHataYanitiDto), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiHataYanitiDto), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiHataYanitiDto), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiHataYanitiDto), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<RandevuApiDto>> Tamamla(
        int id,
        [FromBody] RandevuDurumIslemApiIstegi? istek = null,
        CancellationToken cancellationToken = default)
    {
        var userId = KullaniciIdGetir();
        if (string.IsNullOrEmpty(userId))
        {
            return HataYanitiOlustur(StatusCodes.Status401Unauthorized, nameof(ServisHataKodu.Yetkisiz), "Oturum açmanız gerekmektedir.");
        }

        var adminMi = User.IsInRole(Roller.Admin);
        var sonuc = await _randevuServisi.RandevuTamamlaAsync(id, userId, adminMi, istek?.DurumNotu, cancellationToken);
        if (!sonuc.BasariliMi)
        {
            return ServisHatasiniDon(sonuc);
        }

        return Ok(RandevuDtoDonustur(sonuc.Veri!));
    }
}
