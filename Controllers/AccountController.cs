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
    public async Task<IActionResult> Login(string? returnUrl = null, string? girisTuru = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return LocalRedirect(returnUrl);
            }

            return await RedirectToRoleHomeAsync();
        }

        var seciliGirisTuru = GirisTurunuNormalizeEt(girisTuru) ?? ReturnUrldenGirisTuruTahminEt(returnUrl);
        return View(new LoginViewModel
        {
            ReturnUrl = returnUrl,
            GirisTuru = seciliGirisTuru
        });
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(
        [Bind("Eposta,Sifre,BeniHatirla,GirisTuru,ReturnUrl")] LoginViewModel model)
    {
        string? secilenRol = null;
        if (!string.IsNullOrWhiteSpace(model.GirisTuru))
        {
            secilenRol = GirisTurunuNormalizeEt(model.GirisTuru);
            if (secilenRol is null)
            {
                ModelState.AddModelError(string.Empty, "Geçersiz giriş türü seçildi. Lütfen geçerli bir giriş seçeneği kullanın.");
                model.GirisTuru = Roller.Uye;
                return View(model);
            }

            model.GirisTuru = secilenRol;
        }
        else
        {
            model.GirisTuru = Roller.Uye;
        }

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

        // Parola ve kilit (lockout) kontrolünü oturum çerezi oluşturmadan önce yap.
        var checkResult = await _signInManager.CheckPasswordSignInAsync(
            user,
            model.Sifre,
            lockoutOnFailure: true);

        if (checkResult.IsLockedOut)
        {
            ModelState.AddModelError(
                string.Empty,
                "Hesabınız geçici olarak kilitli veya pasif durumdadır. Lütfen daha sonra tekrar deneyin veya yöneticiyle iletişime geçin.");
            return View(model);
        }

        if (!checkResult.Succeeded)
        {
            ModelState.AddModelError(string.Empty, "E-posta veya şifre hatalı.");
            return View(model);
        }

        // Giriş ekranında seçilen hesap türü sunucu tarafında kullanıcının gerçek rolüyle doğrulanır.
        if (secilenRol is not null && !await _userManager.IsInRoleAsync(user, secilenRol))
        {
            ModelState.AddModelError(
                string.Empty,
                "Seçilen giriş türü hesabınızın yetkisiyle uyuşmuyor. Lütfen hesabınıza uygun giriş seçeneğini kullanın.");
            return View(model);
        }

        await _signInManager.SignInAsync(user, isPersistent: model.BeniHatirla);

        if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
        {
            return LocalRedirect(model.ReturnUrl);
        }

        return await RedirectToRoleHomeAsync(user);
    }

    [HttpGet]
    [Authorize]
    public IActionResult ChangePassword()
    {
        return View(new ChangePasswordViewModel());
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(
        [Bind("MevcutSifre,YeniSifre,YeniSifreTekrar")] ChangePasswordViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // Her kullanıcı yalnızca kendi Identity hesabının şifresini değiştirebilir.
        var user = await _userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }

        var result = await _userManager.ChangePasswordAsync(user, model.MevcutSifre, model.YeniSifre);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return View(model);
        }

        await _signInManager.RefreshSignInAsync(user);
        TempData["BasariMesaji"] = "Şifreniz başarıyla güncellendi.";

        if (await _userManager.IsInRoleAsync(user, Roller.Admin)
            || await _userManager.IsInRoleAsync(user, Roller.Veteriner))
        {
            return RedirectToAction("Profil", "Panel");
        }

        return RedirectToAction("Index", "SahipProfil");
    }

    private static string? GirisTurunuNormalizeEt(string? girisTuru)
    {
        if (string.IsNullOrWhiteSpace(girisTuru))
        {
            return null;
        }

        var deger = girisTuru.Trim();
        if (string.Equals(deger, Roller.Uye, StringComparison.OrdinalIgnoreCase))
        {
            return Roller.Uye;
        }

        if (string.Equals(deger, Roller.Veteriner, StringComparison.OrdinalIgnoreCase))
        {
            return Roller.Veteriner;
        }

        if (string.Equals(deger, Roller.Admin, StringComparison.OrdinalIgnoreCase))
        {
            return Roller.Admin;
        }

        return null;
    }

    private static string ReturnUrldenGirisTuruTahminEt(string? returnUrl)
    {
        if (string.IsNullOrWhiteSpace(returnUrl))
        {
            return Roller.Uye;
        }

        if (returnUrl.StartsWith("/Panel/Admin", StringComparison.OrdinalIgnoreCase)
            || returnUrl.StartsWith("/KullaniciYonetimi", StringComparison.OrdinalIgnoreCase)
            || returnUrl.StartsWith("/Klinik", StringComparison.OrdinalIgnoreCase)
            || returnUrl.StartsWith("/Hizmet", StringComparison.OrdinalIgnoreCase)
            || returnUrl.StartsWith("/Veteriner", StringComparison.OrdinalIgnoreCase)
            || returnUrl.StartsWith("/Uzmanlik", StringComparison.OrdinalIgnoreCase))
        {
            return Roller.Admin;
        }

        if (returnUrl.StartsWith("/Panel/Veteriner", StringComparison.OrdinalIgnoreCase)
            || returnUrl.StartsWith("/CalismaSaati", StringComparison.OrdinalIgnoreCase))
        {
            return Roller.Veteriner;
        }

        return Roller.Uye;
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
