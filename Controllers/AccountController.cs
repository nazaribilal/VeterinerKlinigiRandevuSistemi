using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiRandevuSistemi.Data;
using VeterinerKlinigiRandevuSistemi.Models.Entities;
using VeterinerKlinigiRandevuSistemi.Models.Identity;
using VeterinerKlinigiRandevuSistemi.Models.ViewModels.Account;

namespace VeterinerKlinigiRandevuSistemi.Controllers;

public class AccountController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly ApplicationDbContext _dbContext;

    public AccountController(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        ApplicationDbContext dbContext)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _dbContext = dbContext;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Register()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return await RedirectToRoleHomeAsync();
        }

        return View(new RegisterViewModel());
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(
        [Bind("Ad,Soyad,Eposta,Sifre,SifreTekrar")] RegisterViewModel model)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return await RedirectToRoleHomeAsync();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var ad = model.Ad.Trim();
        var soyad = model.Soyad.Trim();
        var eposta = model.Eposta.Trim();

        var existingUser = await _userManager.FindByEmailAsync(eposta);
        if (existingUser is not null)
        {
            ModelState.AddModelError(nameof(model.Eposta), $"'{eposta}' e-posta adresi zaten kayıtlı.");
            return View(model);
        }

        await using var transaction = await _dbContext.Database.BeginTransactionAsync();

        var user = new ApplicationUser
        {
            UserName = eposta,
            Email = eposta,
            Ad = ad,
            Soyad = soyad
        };

        var createResult = await _userManager.CreateAsync(user, model.Sifre);
        if (!createResult.Succeeded)
        {
            await transaction.RollbackAsync();
            foreach (var error in createResult.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return View(model);
        }

        // Normal kayıt formundan yalnızca Uye (Üye) rolü atanır; Admin/Veteriner rol seçimine izin verilmez.
        var roleResult = await _userManager.AddToRoleAsync(user, Roller.Uye);
        if (!roleResult.Succeeded)
        {
            await transaction.RollbackAsync();
            foreach (var error in roleResult.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return View(model);
        }

        // IDOR güvenliği ve sahip ilişkisi için kullanıcıyı EvcilHayvanSahibi kaydıyla bire-bir eşleştir.
        var normalizedEmail = eposta.ToLowerInvariant();
        var existingOwner = await _dbContext.EvcilHayvanSahipleri
            .FirstOrDefaultAsync(s => s.Eposta.ToLower() == normalizedEmail);

        if (existingOwner is not null)
        {
            if (!string.IsNullOrEmpty(existingOwner.KullaniciId))
            {
                await transaction.RollbackAsync();
                ModelState.AddModelError(nameof(model.Eposta), "Bu e-posta adresi başka bir hesap ile ilişkilendirilmiş.");
                return View(model);
            }

            existingOwner.KullaniciId = user.Id;
        }
        else
        {
            _dbContext.EvcilHayvanSahipleri.Add(new EvcilHayvanSahibi
            {
                KullaniciId = user.Id,
                Ad = ad,
                Soyad = soyad,
                Eposta = eposta,
                Telefon = string.Empty
            });
        }

        await _dbContext.SaveChangesAsync();
        await transaction.CommitAsync();

        await _signInManager.SignInAsync(user, isPersistent: false);
        TempData["BasariMesaji"] = "Üyelik kaydınız başarıyla oluşturuldu. Hoş geldiniz!";
        return RedirectToAction("Uye", "Panel");
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return LocalRedirect(returnUrl);
            }

            return await RedirectToRoleHomeAsync();
        }

        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(
        [Bind("Eposta,Sifre,BeniHatirla,ReturnUrl")] LoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var eposta = model.Eposta.Trim();
        var user = await _userManager.FindByEmailAsync(eposta);
        if (user is null)
        {
            ModelState.AddModelError(string.Empty, "E-posta veya şifre hatalı.");
            return View(model);
        }

        var signInResult = await _signInManager.PasswordSignInAsync(
            user,
            model.Sifre,
            model.BeniHatirla,
            lockoutOnFailure: true);

        if (signInResult.Succeeded)
        {
            if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            {
                return LocalRedirect(model.ReturnUrl);
            }

            return await RedirectToRoleHomeAsync(user);
        }

        if (signInResult.IsLockedOut)
        {
            ModelState.AddModelError(
                string.Empty,
                "Çok fazla başarısız giriş denemesi nedeniyle hesabınız geçici olarak kilitlendi. Lütfen birkaç dakika sonra tekrar deneyin.");
            return View(model);
        }

        ModelState.AddModelError(string.Empty, "E-posta veya şifre hatalı.");
        return View(model);
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        TempData["BilgiMesaji"] = "Oturumunuz güvenli şekilde kapatıldı.";
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult AccessDenied(string? returnUrl = null)
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    private async Task<IActionResult> RedirectToRoleHomeAsync(ApplicationUser? user = null)
    {
        user ??= await _userManager.GetUserAsync(User);
        if (user is null)
        {
            return RedirectToAction("Index", "Home");
        }

        if (await _userManager.IsInRoleAsync(user, Roller.Admin))
        {
            return RedirectToAction("Admin", "Panel");
        }

        if (await _userManager.IsInRoleAsync(user, Roller.Veteriner))
        {
            return RedirectToAction("Veteriner", "Panel");
        }

        if (await _userManager.IsInRoleAsync(user, Roller.Uye))
        {
            return RedirectToAction("Uye", "Panel");
        }

        return RedirectToAction("Profil", "Panel");
    }
}
