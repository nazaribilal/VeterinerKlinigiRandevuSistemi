using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiRandevuSistemi.Data;
using VeterinerKlinigiRandevuSistemi.Models.Enums;
using VeterinerKlinigiRandevuSistemi.Models.Identity;
using VeterinerKlinigiRandevuSistemi.Models.ViewModels.Panel;
using VeterinerKlinigiRandevuSistemi.Security;

namespace VeterinerKlinigiRandevuSistemi.Controllers;

[Authorize]
public class PanelController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ApplicationDbContext _dbContext;

    public PanelController(UserManager<ApplicationUser> userManager, ApplicationDbContext dbContext)
    {
        _userManager = userManager;
        _dbContext = dbContext;
    }

    [HttpGet]
    [Authorize(Policy = YetkiPolitikalari.SadeceAdmin)]
    public async Task<IActionResult> Admin()
    {
        var model = await BuildPanelOzetAsync();
        return View(model);
    }

    [HttpGet]
    [Authorize(Policy = YetkiPolitikalari.VeterinerVeyaAdmin)]
    public async Task<IActionResult> Veteriner()
    {
        var model = await BuildPanelOzetAsync();
        return View(model);
    }

    [HttpGet]
    [Authorize(Policy = YetkiPolitikalari.SadeceUye)]
    public async Task<IActionResult> Uye()
    {
        var model = await BuildPanelOzetAsync();
        return View(model);
    }

    [HttpGet]
    [Authorize(Policy = YetkiPolitikalari.GirisYapmisKullanici)]
    public async Task<IActionResult> Profil()
    {
        var model = await BuildPanelOzetAsync();
        return View(model);
    }

    private async Task<PanelOzetViewModel> BuildPanelOzetAsync()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var user = string.IsNullOrEmpty(userId) ? null : await _userManager.FindByIdAsync(userId);

        if (user is null)
        {
            return new PanelOzetViewModel();
        }

        var roller = await _userManager.GetRolesAsync(user);
        var sahipId = await _dbContext.EvcilHayvanSahipleri
            .AsNoTracking()
            .Where(s => s.KullaniciId == user.Id)
            .Select(s => (int?)s.Id)
            .FirstOrDefaultAsync();

        var veterinerId = await _dbContext.Veterinerler
            .AsNoTracking()
            .Where(v => v.KullaniciId == user.Id)
            .Select(v => (int?)v.Id)
            .FirstOrDefaultAsync();

        var evcilHayvanSayisi = 0;
        var asiKaydiSayisi = 0;
        var muayeneNotuSayisi = 0;

        if (sahipId.HasValue)
        {
            evcilHayvanSayisi = await _dbContext.EvcilHayvanlar
                .AsNoTracking()
                .CountAsync(e => e.EvcilHayvanSahibiId == sahipId.Value);

            asiKaydiSayisi = await _dbContext.AsiKayitlari
                .AsNoTracking()
                .CountAsync(a => a.EvcilHayvan.EvcilHayvanSahibiId == sahipId.Value);

            muayeneNotuSayisi = await _dbContext.MuayeneNotlari
                .AsNoTracking()
                .CountAsync(m => m.Randevu.EvcilHayvan.EvcilHayvanSahibiId == sahipId.Value);
        }

        var klinikSayisi = 0;
        var hizmetSayisi = 0;
        var veterinerSayisi = 0;
        var uzmanlikSayisi = 0;
        var calismaSaatiSayisi = 0;
        var randevuSayisi = 0;
        var bekleyenRandevuSayisi = 0;
        var kullaniciSayisi = 0;

        if (roller.Contains(Roller.Admin))
        {
            klinikSayisi = await _dbContext.Klinikler.AsNoTracking().CountAsync();
            hizmetSayisi = await _dbContext.Hizmetler.AsNoTracking().CountAsync();
            veterinerSayisi = await _dbContext.Veterinerler.AsNoTracking().CountAsync();
            uzmanlikSayisi = await _dbContext.Uzmanliklar.AsNoTracking().CountAsync();
            calismaSaatiSayisi = await _dbContext.CalismaSaatleri.AsNoTracking().CountAsync();
            randevuSayisi = await _dbContext.Randevular.AsNoTracking().CountAsync();
            bekleyenRandevuSayisi = await _dbContext.Randevular
                .AsNoTracking()
                .CountAsync(r => r.Durum == RandevuDurumu.Bekliyor);
            kullaniciSayisi = await _dbContext.Users.AsNoTracking().CountAsync();
        }
        else if (veterinerId.HasValue)
        {
            calismaSaatiSayisi = await _dbContext.CalismaSaatleri
                .AsNoTracking()
                .CountAsync(c => c.VeterinerId == veterinerId.Value);
            randevuSayisi = await _dbContext.Randevular
                .AsNoTracking()
                .CountAsync(r => r.VeterinerId == veterinerId.Value);
            bekleyenRandevuSayisi = await _dbContext.Randevular
                .AsNoTracking()
                .CountAsync(r => r.VeterinerId == veterinerId.Value && r.Durum == RandevuDurumu.Bekliyor);
        }
        else if (sahipId.HasValue)
        {
            randevuSayisi = await _dbContext.Randevular
                .AsNoTracking()
                .CountAsync(r => r.EvcilHayvan.EvcilHayvanSahibiId == sahipId.Value);
            bekleyenRandevuSayisi = await _dbContext.Randevular
                .AsNoTracking()
                .CountAsync(r => r.EvcilHayvan.EvcilHayvanSahibiId == sahipId.Value && r.Durum == RandevuDurumu.Bekliyor);
        }

        return new PanelOzetViewModel
        {
            AdSoyad = user.AdSoyad,
            Eposta = user.Email ?? string.Empty,
            Roller = roller.Select(Roller.GorunenAd).ToList(),
            EvcilHayvanSahibiId = sahipId,
            VeterinerId = veterinerId,
            EvcilHayvanSayisi = evcilHayvanSayisi,
            AsiKaydiSayisi = asiKaydiSayisi,
            MuayeneNotuSayisi = muayeneNotuSayisi,
            KlinikSayisi = klinikSayisi,
            HizmetSayisi = hizmetSayisi,
            VeterinerSayisi = veterinerSayisi,
            UzmanlikSayisi = uzmanlikSayisi,
            CalismaSaatiSayisi = calismaSaatiSayisi,
            RandevuSayisi = randevuSayisi,
            BekleyenRandevuSayisi = bekleyenRandevuSayisi,
            KullaniciSayisi = kullaniciSayisi
        };
    }
}
