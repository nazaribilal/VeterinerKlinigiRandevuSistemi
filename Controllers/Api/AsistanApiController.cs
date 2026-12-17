using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigiRandevuSistemi.Models.Dtos.Api;
using VeterinerKlinigiRandevuSistemi.Models.Identity;
using VeterinerKlinigiRandevuSistemi.Security;
using VeterinerKlinigiRandevuSistemi.Services;

namespace VeterinerKlinigiRandevuSistemi.Controllers.Api;

[Route("api/asistan")]
[Authorize]
public class AsistanApiController : ApiControllerBase
{
    private readonly IAsistanServisi _asistanServisi;

    public AsistanApiController(IAsistanServisi asistanServisi)
    {
        _asistanServisi = asistanServisi;
    }

    /// <summary>
    /// Uygulama içi kural tabanlı MCP Demo Asistanına Türkçe sorgu gönderir (salt okunur araçları çalıştırır veya yazma işlemi için onay ön izlemesi döner).
    /// </summary>
    [HttpPost("mesaj")]
    [ValidateAntiForgeryToken]
    [ProducesResponseType(typeof(AsistanMesajYanitiDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiHataYanitiDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiHataYanitiDto), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiHataYanitiDto), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<AsistanMesajYanitiDto>> MesajGonder(
        [FromBody] AsistanMesajIstegiDto istek,
        CancellationToken cancellationToken = default)
    {
        var userId = KullaniciIdGetir();
        if (string.IsNullOrEmpty(userId))
        {
            return HataYanitiOlustur(
                StatusCodes.Status401Unauthorized,
                nameof(ServisHataKodu.Yetkisiz),
                "Asistanı kullanmak için oturum açmanız gerekmektedir.");
        }

        var sonuc = await _asistanServisi.MesajIsleAsync(userId, istek.Mesaj, cancellationToken);
        if (!sonuc.BasariliMi)
        {
            return ServisHatasiniDon(sonuc);
        }

        return Ok(sonuc.Veri);
    }

    /// <summary>
    /// Yalnızca Üye rolündeki kullanıcının açık onayıyla randevu_olustur MCP aracını çalıştırır.
    /// </summary>
    [HttpPost("randevu-onayla")]
    [Authorize(Policy = YetkiPolitikalari.SadeceUye)]
    [ValidateAntiForgeryToken]
    [ProducesResponseType(typeof(AsistanMesajYanitiDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiHataYanitiDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiHataYanitiDto), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiHataYanitiDto), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<AsistanMesajYanitiDto>> RandevuOnayla(
        [FromBody] AsistanRandevuOnayIstegiDto istek,
        CancellationToken cancellationToken = default)
    {
        var userId = KullaniciIdGetir();
        if (string.IsNullOrEmpty(userId))
        {
            return HataYanitiOlustur(
                StatusCodes.Status401Unauthorized,
                nameof(ServisHataKodu.Yetkisiz),
                "Oturum açmanız gerekmektedir.");
        }

        if (User.IsInRole(Roller.Admin) || User.IsInRole(Roller.Veteriner))
        {
            return HataYanitiOlustur(
                StatusCodes.Status403Forbidden,
                nameof(ServisHataKodu.Yetkisiz),
                "Randevu oluşturma aracı yalnızca Üye rolündeki kullanıcılar için etkindir.");
        }

        var sonuc = await _asistanServisi.RandevuOnaylaVeOlusturAsync(userId, istek, cancellationToken);
        if (!sonuc.BasariliMi)
        {
            return ServisHatasiniDon(sonuc);
        }

        return Ok(sonuc.Veri);
    }
}
