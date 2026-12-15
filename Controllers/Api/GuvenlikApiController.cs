using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigiRandevuSistemi.Models.Dtos.Api;

namespace VeterinerKlinigiRandevuSistemi.Controllers.Api;

[Route("api/guvenlik")]
[Authorize]
public class GuvenlikApiController : ApiControllerBase
{
    private readonly IAntiforgery _antiforgery;

    public GuvenlikApiController(IAntiforgery antiforgery)
    {
        _antiforgery = antiforgery;
    }

    /// <summary>
    /// Cookie Authentication ile oturum açmış kullanıcılar için API POST isteklerinde kullanılacak antiforgery token'ı üretir.
    /// </summary>
    [HttpGet("antiforgery-token")]
    [ProducesResponseType(typeof(AntiforgeryTokenYanitiDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiHataYanitiDto), StatusCodes.Status401Unauthorized)]
    public ActionResult<AntiforgeryTokenYanitiDto> AntiforgeryTokenGetir()
    {
        var tokens = _antiforgery.GetAndStoreTokens(HttpContext);
        return Ok(new AntiforgeryTokenYanitiDto
        {
            HeaderName = "X-CSRF-TOKEN",
            RequestToken = tokens.RequestToken ?? string.Empty
        });
    }
}
