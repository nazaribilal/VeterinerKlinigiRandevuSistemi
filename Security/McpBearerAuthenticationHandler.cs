using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using VeterinerKlinigiRandevuSistemi.Models.Dtos.Api;
using VeterinerKlinigiRandevuSistemi.Models.Identity;
using VeterinerKlinigiRandevuSistemi.Services;

namespace VeterinerKlinigiRandevuSistemi.Security;

public class McpBearerAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string SemaAdi = "McpBearer";
    private const string BearerOnEki = "Bearer ";

    private static readonly JsonSerializerOptions JsonSecenekleri = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly IMcpTokenServisi _mcpTokenServisi;
    private readonly UserManager<ApplicationUser> _userManager;

    public McpBearerAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        IMcpTokenServisi mcpTokenServisi,
        UserManager<ApplicationUser> userManager)
        : base(options, logger, encoder)
    {
        _mcpTokenServisi = mcpTokenServisi;
        _userManager = userManager;
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue("Authorization", out var authHeaderValues))
        {
            return AuthenticateResult.NoResult();
        }

        var authHeader = authHeaderValues.ToString();
        if (string.IsNullOrWhiteSpace(authHeader)
            || !authHeader.StartsWith(BearerOnEki, StringComparison.OrdinalIgnoreCase))
        {
            return AuthenticateResult.Fail("Geçersiz veya eksik MCP erişim anahtarı.");
        }

        var hamToken = authHeader[BearerOnEki.Length..].Trim();
        if (string.IsNullOrWhiteSpace(hamToken))
        {
            return AuthenticateResult.Fail("Geçersiz veya eksik MCP erişim anahtarı.");
        }

        var kullaniciId = await _mcpTokenServisi.TokenDogrulaVeKullaniciIdGetirAsync(
            hamToken,
            Context.RequestAborted);

        if (string.IsNullOrEmpty(kullaniciId))
        {
            return AuthenticateResult.Fail("Geçersiz veya süresi dolmuş MCP erişim anahtarı.");
        }

        var user = await _userManager.FindByIdAsync(kullaniciId);
        if (user is null || await _userManager.IsLockedOutAsync(user))
        {
            return AuthenticateResult.Fail("Geçersiz veya süresi dolmuş MCP erişim anahtarı.");
        }

        // Roller her istekte veritabanından canlı okunur; rol değişiklikleri anında geçerli olur.
        var roller = await _userManager.GetRolesAsync(user);
        if (roller.Count == 0)
        {
            return AuthenticateResult.Fail("Kullanıcı hesabı için yetkili rol bulunamadı.");
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id),
            new(ClaimTypes.Name, user.UserName ?? user.Email ?? user.Id),
            new(ClaimTypes.Email, user.Email ?? string.Empty)
        };

        foreach (var rol in roller)
        {
            claims.Add(new Claim(ClaimTypes.Role, rol));
        }

        var identity = new ClaimsIdentity(claims, SemaAdi);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, SemaAdi);

        return AuthenticateResult.Success(ticket);
    }

    protected override async Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status401Unauthorized;
        Response.Headers["WWW-Authenticate"] = "Bearer realm=\"VeterinerKlinigiMcp\"";
        Response.ContentType = "application/json; charset=utf-8";

        await Response.WriteAsync(JsonSerializer.Serialize(new ApiHataYanitiDto
        {
            DurumKodu = StatusCodes.Status401Unauthorized,
            HataKodu = nameof(ServisHataKodu.Yetkisiz),
            Mesaj = "MCP sunucusuna erişmek için geçerli bir Bearer erişim anahtarı gereklidir."
        }, JsonSecenekleri));
    }

    protected override async Task HandleForbiddenAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        Response.ContentType = "application/json; charset=utf-8";

        await Response.WriteAsync(JsonSerializer.Serialize(new ApiHataYanitiDto
        {
            DurumKodu = StatusCodes.Status403Forbidden,
            HataKodu = nameof(ServisHataKodu.Yetkisiz),
            Mesaj = "Bu MCP işlemi için yetkiniz bulunmamaktadır."
        }, JsonSecenekleri));
    }
}
