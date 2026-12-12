using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiRandevuSistemi.Data;
using VeterinerKlinigiRandevuSistemi.Models.Entities;
using VeterinerKlinigiRandevuSistemi.Models.Identity;
using VeterinerKlinigiRandevuSistemi.Models.ViewModels.Sahip;
using VeterinerKlinigiRandevuSistemi.Security;

namespace VeterinerKlinigiRandevuSistemi.Controllers;

[Authorize(Policy = YetkiPolitikalari.SadeceUye)]
public class SahipProfilController : Controller
{
    private readonly ApplicationDbContext _dbContext;
    private readonly UserManager<ApplicationUser> _userManager;

    public SahipProfilController(ApplicationDbContext dbContext, UserManager<ApplicationUser> userManager)
    {
        _dbContext = dbContext;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int? id = null)
    {
        var owner = await GetCurrentOwnerAsync();
        if (owner is null)
        {
            return Forbid();
        }

        // URL üzerinden başka bir sahiplik ID'sine erişim denemesini açıkça engelle
        if (id.HasValue && id.Value != owner.Id)
        {
            return Forbid();
        }

        var evcilHayvanSayisi = await _dbContext.EvcilHayvanlar
            .AsNoTracking()
            .CountAsync(e => e.EvcilHayvanSahibiId == owner.Id);

        var asiKaydiSayisi = await _dbContext.AsiKayitlari
            .AsNoTracking()
            .CountAsync(a => a.EvcilHayvan.EvcilHayvanSahibiId == owner.Id);

        var muayeneNotuSayisi = await _dbContext.MuayeneNotlari
            .AsNoTracking()
            .CountAsync(m => m.Randevu.EvcilHayvan.EvcilHayvanSahibiId == owner.Id);

        var model = new SahipProfilViewModel
        {
            Ad = owner.Ad,
            Soyad = owner.Soyad,
            Eposta = owner.Eposta,
            Telefon = owner.Telefon,
            Adres = owner.Adres,
            OlusturulmaTarihi = owner.OlusturulmaTarihi,
            EvcilHayvanSayisi = evcilHayvanSayisi,
            AsiKaydiSayisi = asiKaydiSayisi,
            MuayeneNotuSayisi = muayeneNotuSayisi
        };

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int? id = null)
    {
        var owner = await GetCurrentOwnerAsync();
        if (owner is null)
        {
            return Forbid();
        }

        if (id.HasValue && id.Value != owner.Id)
        {
            return Forbid();
        }

        var model = new SahipProfilEditViewModel
        {
            Ad = owner.Ad,
            Soyad = owner.Soyad,
            Telefon = owner.Telefon,
            Adres = owner.Adres,
            EpostaGosterim = owner.Eposta
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int? id,
        [Bind("Ad,Soyad,Telefon,Adres")] SahipProfilEditViewModel model)
    {
        var owner = await GetCurrentOwnerAsync();
        if (owner is null)
        {
            return Forbid();
        }

        if (id.HasValue && id.Value != owner.Id)
        {
            return Forbid();
        }

        model.EpostaGosterim = owner.Eposta;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var ad = model.Ad.Trim();
        var soyad = model.Soyad.Trim();
        var telefon = model.Telefon.Trim();
        var adres = string.IsNullOrWhiteSpace(model.Adres) ? null : model.Adres.Trim();

        await using var transaction = await _dbContext.Database.BeginTransactionAsync();

        owner.Ad = ad;
        owner.Soyad = soyad;
        owner.Telefon = telefon;
        owner.Adres = adres;

        // Identity kullanıcı ad/soyad bilgilerini aynı transaction içinde senkronize et; KullaniciId ve Eposta değiştirilmez.
        var user = await _userManager.FindByIdAsync(owner.KullaniciId!);
        if (user is not null && (user.Ad != ad || user.Soyad != soyad))
        {
            user.Ad = ad;
            user.Soyad = soyad;
            var updateResult = await _userManager.UpdateAsync(user);
            if (!updateResult.Succeeded)
            {
                await transaction.RollbackAsync();
                foreach (var error in updateResult.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }

                return View(model);
            }
        }

        await _dbContext.SaveChangesAsync();
        await transaction.CommitAsync();

        TempData["BasariMesaji"] = "Sahiplik profil bilgileriniz başarıyla güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<EvcilHayvanSahibi?> GetCurrentOwnerAsync()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return null;
        }

        return await _dbContext.EvcilHayvanSahipleri
            .FirstOrDefaultAsync(s => s.KullaniciId == userId);
    }
}
