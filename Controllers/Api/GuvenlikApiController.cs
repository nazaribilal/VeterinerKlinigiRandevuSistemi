using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigiRandevuSistemi.Models.Dtos.Api;
using VeterinerKlinigiRandevuSistemi.Services;

namespace VeterinerKlinigiRandevuSistemi.Controllers.Api;

[Route("api/guvenlik")]
[Authorize]
public class GuvenlikApiController : ApiControllerBase
{
    private readonly IAntiforgery _antiforgery;
    private readonly IMcpTokenServisi _mcpTokenServisi;

    public GuvenlikApiController(IAntiforgery antiforgery, IMcpTokenServisi mcpTokenServisi)
    {
        _antiforgery = antiforgery;
        _mcpTokenServisi = mcpTokenServisi;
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

    /// <summary>
    /// Oturum açmış kullanıcı için 7 gün geçerli kişisel MCP Bearer erişim anahtarı üretir (önceki anahtarı atomik olarak geçersiz kılar).
    /// </summary>
    [HttpPost("mcp-token")]
    [ValidateAntiForgeryToken]
    [ProducesResponseType(typeof(McpTokenYanitiDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiHataYanitiDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiHataYanitiDto), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiHataYanitiDto), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<McpTokenYanitiDto>> McpTokenOlustur(CancellationToken cancellationToken = default)
    {
        var userId = KullaniciIdGetir();
        if (string.IsNullOrEmpty(userId))
        {
            return HataYanitiOlustur(
                StatusCodes.Status401Unauthorized,
                nameof(ServisHataKodu.Yetkisiz),
                "Oturum açmanız gerekmektedir.");
        }

        var sonuc = await _mcpTokenServisi.TokenOlusturAsync(userId, cancellationToken);
        if (!sonuc.BasariliMi)
        {
            return ServisHatasiniDon(sonuc);
        }

        Response.Headers["Cache-Control"] = "no-store";
        Response.Headers["Pragma"] = "no-cache";

        return Ok(new McpTokenYanitiDto
        {
            Token = sonuc.Veri!.Token,
            SonGecerlilikTarihiUtc = sonuc.Veri.SonGecerlilikTarihiUtc
        });
    }

    /// <summary>
    /// Oturum açmış kullanıcının mevcut MCP Bearer erişim anahtarını anında iptal eder.
    /// </summary>
    [HttpDelete("mcp-token")]
    [ValidateAntiForgeryToken]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiHataYanitiDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiHataYanitiDto), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiHataYanitiDto), StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> McpTokenIptalEt(CancellationToken cancellationToken = default)
    {
        var userId = KullaniciIdGetir();
        if (string.IsNullOrEmpty(userId))
        {
            return HataYanitiOlustur(
                StatusCodes.Status401Unauthorized,
                nameof(ServisHataKodu.Yetkisiz),
                "Oturum açmanız gerekmektedir.");
        }

        var sonuc = await _mcpTokenServisi.TokenIptalEtAsync(userId, cancellationToken);
        if (!sonuc.BasariliMi)
        {
            return ServisHatasiniDon(sonuc);
        }

        return NoContent();
    }
}
