using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigiRandevuSistemi.Models.Dtos.Api;
using VeterinerKlinigiRandevuSistemi.Services;

namespace VeterinerKlinigiRandevuSistemi.Controllers.Api;

[Route("api/evcil-hayvanlar")]
[Authorize]
public class EvcilHayvanApiController : ApiControllerBase
{
    private readonly IAsiTakvimiServisi _asiTakvimiServisi;

    public EvcilHayvanApiController(IAsiTakvimiServisi asiTakvimiServisi)
    {
        _asiTakvimiServisi = asiTakvimiServisi;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<EvcilHayvanApiDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiHataYanitiDto), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiHataYanitiDto), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<EvcilHayvanApiDto>>> EvcilHayvanlariListele(
        [FromQuery] string? tur = null,
        [FromQuery] string? arama = null,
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

        var liste = await _asiTakvimiServisi.YetkiliEvcilHayvanlariListeleAsync(
            userId,
            kapsam.Value,
            tur,
            arama,
            cancellationToken);

        return Ok(liste);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(EvcilHayvanApiDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiHataYanitiDto), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiHataYanitiDto), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiHataYanitiDto), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EvcilHayvanApiDto>> EvcilHayvanDetayGetir(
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

        var hayvan = await _asiTakvimiServisi.YetkiliEvcilHayvanDetayGetirAsync(
            id,
            userId,
            kapsam.Value,
            cancellationToken);

        if (hayvan is null)
        {
            return HataYanitiOlustur(
                StatusCodes.Status404NotFound,
                nameof(ServisHataKodu.Bulunamadi),
                "Evcil hayvan kaydı bulunamadı.");
        }

        return Ok(hayvan);
    }

    [HttpGet("{id:int}/asilar")]
    [ProducesResponseType(typeof(AsiTakvimiApiDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiHataYanitiDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiHataYanitiDto), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiHataYanitiDto), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiHataYanitiDto), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AsiTakvimiApiDto>> AsiTakvimiGetir(
        int id,
        [FromQuery] int yaklasanGun = 30,
        CancellationToken cancellationToken = default)
    {
        if (yaklasanGun is < 1 or > 365)
        {
            return HataYanitiOlustur(
                StatusCodes.Status400BadRequest,
                nameof(ServisHataKodu.Dogrulama),
                "yaklasanGun parametresi 1 ile 365 arasında olmalıdır.");
        }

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

        var takvim = await _asiTakvimiServisi.AsiTakvimiGetirAsync(
            id,
            userId,
            kapsam.Value,
            yaklasanGun,
            cancellationToken);

        if (takvim is null)
        {
            return HataYanitiOlustur(
                StatusCodes.Status404NotFound,
                nameof(ServisHataKodu.Bulunamadi),
                "Evcil hayvan kaydı bulunamadı.");
        }

        return Ok(takvim);
    }
}
