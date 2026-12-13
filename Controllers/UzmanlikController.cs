using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiRandevuSistemi.Data;
using VeterinerKlinigiRandevuSistemi.Models.Entities;
using VeterinerKlinigiRandevuSistemi.Models.ViewModels.Yonetim;
using VeterinerKlinigiRandevuSistemi.Security;

namespace VeterinerKlinigiRandevuSistemi.Controllers;

[Authorize(Policy = YetkiPolitikalari.SadeceAdmin)]
public class UzmanlikController : Controller
{
    private readonly ApplicationDbContext _dbContext;

    public UzmanlikController(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var uzmanliklar = await _dbContext.Uzmanliklar
            .AsNoTracking()
            .OrderBy(u => u.Ad)
            .Select(u => new UzmanlikListeItemViewModel
            {
                Id = u.Id,
                Ad = u.Ad,
                Aciklama = u.Aciklama,
                VeterinerSayisi = u.VeterinerUzmanliklar.Count
            })
            .ToListAsync();

        return View(uzmanliklar);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var uzmanlik = await _dbContext.Uzmanliklar
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == id);

        if (uzmanlik is null)
        {
            return NotFound();
        }

        var veterinerler = await _dbContext.VeterinerUzmanliklar
            .AsNoTracking()
            .Where(vu => vu.UzmanlikId == uzmanlik.Id)
            .OrderBy(vu => vu.Veteriner.Ad)
            .ThenBy(vu => vu.Veteriner.Soyad)
            .Select(vu => new VeterinerOzetItem
            {
                Id = vu.VeterinerId,
                AdSoyad = string.IsNullOrWhiteSpace(vu.Veteriner.Unvan)
                    ? vu.Veteriner.Ad + " " + vu.Veteriner.Soyad
                    : vu.Veteriner.Unvan + " " + vu.Veteriner.Ad + " " + vu.Veteriner.Soyad,
                Eposta = vu.Veteriner.Eposta,
                AktifMi = vu.Veteriner.AktifMi,
                KullaniciBagliMi = vu.Veteriner.KullaniciId != null
            })
            .ToListAsync();

        return View(new UzmanlikDetayViewModel
        {
            Id = uzmanlik.Id,
            Ad = uzmanlik.Ad,
            Aciklama = uzmanlik.Aciklama,
            Veterinerler = veterinerler
        });
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new UzmanlikFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Ad,Aciklama")] UzmanlikFormViewModel model)
    {
        await ValidateUzmanlikAsync(model, haricId: null);
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var entity = new Uzmanlik
        {
            Ad = model.Ad.Trim(),
            Aciklama = string.IsNullOrWhiteSpace(model.Aciklama) ? null : model.Aciklama.Trim()
        };

        _dbContext.Uzmanliklar.Add(entity);
        await _dbContext.SaveChangesAsync();

        TempData["BasariMesaji"] = $"'{entity.Ad}' uzmanlık alanı başarıyla eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var uzmanlik = await _dbContext.Uzmanliklar
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == id);

        if (uzmanlik is null)
        {
            return NotFound();
        }

        return View(new UzmanlikFormViewModel
        {
            Id = uzmanlik.Id,
            Ad = uzmanlik.Ad,
            Aciklama = uzmanlik.Aciklama
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Ad,Aciklama")] UzmanlikFormViewModel model)
    {
        var uzmanlik = await _dbContext.Uzmanliklar.FirstOrDefaultAsync(u => u.Id == id);
        if (uzmanlik is null)
        {
            return NotFound();
        }

        model.Id = uzmanlik.Id;
        await ValidateUzmanlikAsync(model, haricId: uzmanlik.Id);
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        uzmanlik.Ad = model.Ad.Trim();
        uzmanlik.Aciklama = string.IsNullOrWhiteSpace(model.Aciklama) ? null : model.Aciklama.Trim();

        await _dbContext.SaveChangesAsync();

        TempData["BasariMesaji"] = $"'{uzmanlik.Ad}' uzmanlık alanı başarıyla güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var uzmanlik = await _dbContext.Uzmanliklar
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == id);

        if (uzmanlik is null)
        {
            return NotFound();
        }

        var veterinerSayisi = await _dbContext.VeterinerUzmanliklar.CountAsync(vu => vu.UzmanlikId == uzmanlik.Id);

        return View(new UzmanlikListeItemViewModel
        {
            Id = uzmanlik.Id,
            Ad = uzmanlik.Ad,
            Aciklama = uzmanlik.Aciklama,
            VeterinerSayisi = veterinerSayisi
        });
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var uzmanlik = await _dbContext.Uzmanliklar.FirstOrDefaultAsync(u => u.Id == id);
        if (uzmanlik is null)
        {
            return NotFound();
        }

        var hasVeteriner = await _dbContext.VeterinerUzmanliklar.AnyAsync(vu => vu.UzmanlikId == uzmanlik.Id);
        if (hasVeteriner)
        {
            TempData["HataMesaji"] =
                "Bu uzmanlık alanına atanmış veteriner hekimler bulunduğu için silinemez. " +
                "Önce ilgili veteriner atamalarını kaldırınız.";
            return RedirectToAction(nameof(Delete), new { id = uzmanlik.Id });
        }

        var ad = uzmanlik.Ad;
        try
        {
            _dbContext.Uzmanliklar.Remove(uzmanlik);
            await _dbContext.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            TempData["HataMesaji"] = "Bu uzmanlık alanına bağlı kayıtlar bulunduğu için silme işlemi tamamlanamadı.";
            return RedirectToAction(nameof(Delete), new { id = uzmanlik.Id });
        }

        TempData["BasariMesaji"] = $"'{ad}' uzmanlık alanı başarıyla silindi.";
        return RedirectToAction(nameof(Index));
    }

    private async Task ValidateUzmanlikAsync(UzmanlikFormViewModel model, int? haricId)
    {
        var ad = model.Ad?.Trim();
        if (!string.IsNullOrWhiteSpace(ad))
        {
            var adLower = ad.ToLowerInvariant();
            var varMi = await _dbContext.Uzmanliklar
                .AsNoTracking()
                .AnyAsync(u => u.Ad.ToLower() == adLower && (!haricId.HasValue || u.Id != haricId.Value));

            if (varMi)
            {
                ModelState.AddModelError(nameof(model.Ad), "Bu uzmanlık alanı zaten kayıtlı.");
            }
        }
    }
}
