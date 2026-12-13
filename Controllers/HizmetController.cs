using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiRandevuSistemi.Data;
using VeterinerKlinigiRandevuSistemi.Models.Entities;
using VeterinerKlinigiRandevuSistemi.Models.ViewModels.Yonetim;
using VeterinerKlinigiRandevuSistemi.Security;

namespace VeterinerKlinigiRandevuSistemi.Controllers;

[Authorize(Policy = YetkiPolitikalari.SadeceAdmin)]
public class HizmetController : Controller
{
    private readonly ApplicationDbContext _dbContext;

    public HizmetController(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int? klinikId = null)
    {
        var query = _dbContext.Hizmetler.AsNoTracking();
        if (klinikId.HasValue)
        {
            query = query.Where(h => h.KlinikId == klinikId.Value);
        }

        var hizmetler = await query
            .OrderBy(h => h.Klinik.Ad)
            .ThenBy(h => h.Ad)
            .Select(h => new HizmetListeItemViewModel
            {
                Id = h.Id,
                KlinikId = h.KlinikId,
                KlinikAdi = h.Klinik.Ad,
                Ad = h.Ad,
                SureDakika = h.SureDakika,
                Ucret = h.Ucret,
                AktifMi = h.AktifMi,
                VeterinerSayisi = h.VeterinerHizmetler.Count,
                RandevuSayisi = h.Randevular.Count
            })
            .ToListAsync();

        return View(new HizmetListeViewModel
        {
            SeciliKlinikId = klinikId,
            KlinikSecenekleri = await GetKlinikSelectListAsync(klinikId),
            Hizmetler = hizmetler
        });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var hizmet = await _dbContext.Hizmetler
            .AsNoTracking()
            .Include(h => h.Klinik)
            .FirstOrDefaultAsync(h => h.Id == id);

        if (hizmet is null)
        {
            return NotFound();
        }

        var atanmisVetIds = await _dbContext.VeterinerHizmetler
            .AsNoTracking()
            .Where(vh => vh.HizmetId == hizmet.Id)
            .Select(vh => vh.VeterinerId)
            .ToListAsync();

        var atanmisVeterinerler = await _dbContext.VeterinerHizmetler
            .AsNoTracking()
            .Where(vh => vh.HizmetId == hizmet.Id)
            .OrderBy(vh => vh.Veteriner.Ad)
            .ThenBy(vh => vh.Veteriner.Soyad)
            .Select(vh => new VeterinerOzetItem
            {
                Id = vh.VeterinerId,
                AdSoyad = string.IsNullOrWhiteSpace(vh.Veteriner.Unvan)
                    ? vh.Veteriner.Ad + " " + vh.Veteriner.Soyad
                    : vh.Veteriner.Unvan + " " + vh.Veteriner.Ad + " " + vh.Veteriner.Soyad,
                Eposta = vh.Veteriner.Eposta,
                AktifMi = vh.Veteriner.AktifMi,
                KullaniciBagliMi = vh.Veteriner.KullaniciId != null
            })
            .ToListAsync();

        var eklenebilirVeterinerler = await _dbContext.Veterinerler
            .AsNoTracking()
            .Where(v => v.KlinikId == hizmet.KlinikId && !atanmisVetIds.Contains(v.Id))
            .OrderBy(v => v.Ad)
            .ThenBy(v => v.Soyad)
            .Select(v => new SelectListItem
            {
                Value = v.Id.ToString(),
                Text = string.IsNullOrWhiteSpace(v.Unvan)
                    ? v.Ad + " " + v.Soyad
                    : v.Unvan + " " + v.Ad + " " + v.Soyad
            })
            .ToListAsync();

        var randevuSayisi = await _dbContext.Randevular.CountAsync(r => r.HizmetId == hizmet.Id);

        return View(new HizmetDetayViewModel
        {
            Id = hizmet.Id,
            KlinikId = hizmet.KlinikId,
            KlinikAdi = hizmet.Klinik.Ad,
            Ad = hizmet.Ad,
            Aciklama = hizmet.Aciklama,
            SureDakika = hizmet.SureDakika,
            Ucret = hizmet.Ucret,
            AktifMi = hizmet.AktifMi,
            RandevuSayisi = randevuSayisi,
            AtanmisVeterinerler = atanmisVeterinerler,
            EklenebilirVeterinerler = eklenebilirVeterinerler
        });
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? klinikId = null)
    {
        return View(new HizmetFormViewModel
        {
            KlinikId = klinikId ?? 0,
            SureDakika = 30,
            AktifMi = true,
            KlinikSecenekleri = await GetKlinikSelectListAsync(klinikId)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("KlinikId,Ad,Aciklama,SureDakika,Ucret,AktifMi")] HizmetFormViewModel model)
    {
        await ValidateHizmetAsync(model, haricId: null);
        if (!ModelState.IsValid)
        {
            model.KlinikSecenekleri = await GetKlinikSelectListAsync(model.KlinikId);
            return View(model);
        }

        var entity = new Hizmet
        {
            KlinikId = model.KlinikId,
            Ad = model.Ad.Trim(),
            Aciklama = string.IsNullOrWhiteSpace(model.Aciklama) ? null : model.Aciklama.Trim(),
            SureDakika = model.SureDakika,
            Ucret = model.Ucret,
            AktifMi = model.AktifMi
        };

        _dbContext.Hizmetler.Add(entity);
        await _dbContext.SaveChangesAsync();

        TempData["BasariMesaji"] = $"'{entity.Ad}' hizmeti başarıyla oluşturuldu.";
        return RedirectToAction(nameof(Details), new { id = entity.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var hizmet = await _dbContext.Hizmetler
            .AsNoTracking()
            .FirstOrDefaultAsync(h => h.Id == id);

        if (hizmet is null)
        {
            return NotFound();
        }

        return View(new HizmetFormViewModel
        {
            Id = hizmet.Id,
            KlinikId = hizmet.KlinikId,
            Ad = hizmet.Ad,
            Aciklama = hizmet.Aciklama,
            SureDakika = hizmet.SureDakika,
            Ucret = hizmet.Ucret,
            AktifMi = hizmet.AktifMi,
            KlinikSecenekleri = await GetKlinikSelectListAsync(hizmet.KlinikId)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        [Bind("KlinikId,Ad,Aciklama,SureDakika,Ucret,AktifMi")] HizmetFormViewModel model)
    {
        var hizmet = await _dbContext.Hizmetler.FirstOrDefaultAsync(h => h.Id == id);
        if (hizmet is null)
        {
            return NotFound();
        }

        model.Id = hizmet.Id;

        if (hizmet.KlinikId != model.KlinikId)
        {
            var farkliKlinikVetVar = await _dbContext.VeterinerHizmetler
                .AsNoTracking()
                .AnyAsync(vh => vh.HizmetId == hizmet.Id && vh.Veteriner.KlinikId != model.KlinikId);

            if (farkliKlinikVetVar)
            {
                ModelState.AddModelError(
                    nameof(model.KlinikId),
                    "Bu hizmete önceki kliniğe bağlı veterinerler atanmış durumda. Kliniği değiştirmeden önce veteriner atamalarını kaldırınız.");
            }
        }

        await ValidateHizmetAsync(model, haricId: hizmet.Id);
        if (!ModelState.IsValid)
        {
            model.KlinikSecenekleri = await GetKlinikSelectListAsync(model.KlinikId);
            return View(model);
        }

        hizmet.KlinikId = model.KlinikId;
        hizmet.Ad = model.Ad.Trim();
        hizmet.Aciklama = string.IsNullOrWhiteSpace(model.Aciklama) ? null : model.Aciklama.Trim();
        hizmet.SureDakika = model.SureDakika;
        hizmet.Ucret = model.Ucret;
        hizmet.AktifMi = model.AktifMi;

        await _dbContext.SaveChangesAsync();

        TempData["BasariMesaji"] = $"'{hizmet.Ad}' hizmeti başarıyla güncellendi.";
        return RedirectToAction(nameof(Details), new { id = hizmet.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var hizmet = await _dbContext.Hizmetler
            .AsNoTracking()
            .Include(h => h.Klinik)
            .FirstOrDefaultAsync(h => h.Id == id);

        if (hizmet is null)
        {
            return NotFound();
        }

        var vetSayisi = await _dbContext.VeterinerHizmetler.CountAsync(vh => vh.HizmetId == hizmet.Id);
        var randevuSayisi = await _dbContext.Randevular.CountAsync(r => r.HizmetId == hizmet.Id);

        return View(new HizmetListeItemViewModel
        {
            Id = hizmet.Id,
            KlinikId = hizmet.KlinikId,
            KlinikAdi = hizmet.Klinik.Ad,
            Ad = hizmet.Ad,
            SureDakika = hizmet.SureDakika,
            Ucret = hizmet.Ucret,
            AktifMi = hizmet.AktifMi,
            VeterinerSayisi = vetSayisi,
            RandevuSayisi = randevuSayisi
        });
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var hizmet = await _dbContext.Hizmetler.FirstOrDefaultAsync(h => h.Id == id);
        if (hizmet is null)
        {
            return NotFound();
        }

        var hasVet = await _dbContext.VeterinerHizmetler.AnyAsync(vh => vh.HizmetId == hizmet.Id);
        var hasRandevu = await _dbContext.Randevular.AnyAsync(r => r.HizmetId == hizmet.Id);
        if (hasVet || hasRandevu)
        {
            TempData["HataMesaji"] =
                "Bu hizmete bağlı veteriner atamaları veya randevular bulunduğu için silinemez. " +
                "Önce veteriner atamalarını kaldırabilir veya hizmeti pasif duruma alabilirsiniz.";
            return RedirectToAction(nameof(Delete), new { id = hizmet.Id });
        }

        var ad = hizmet.Ad;
        try
        {
            _dbContext.Hizmetler.Remove(hizmet);
            await _dbContext.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            TempData["HataMesaji"] = "Bu hizmete bağlı kayıtlar bulunduğu için silme işlemi gerçekleştirilemedi.";
            return RedirectToAction(nameof(Delete), new { id = hizmet.Id });
        }

        TempData["BasariMesaji"] = $"'{ad}' hizmeti başarıyla silindi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> VeterinerEkle(int hizmetId, int veterinerId)
    {
        var hizmet = await _dbContext.Hizmetler
            .AsNoTracking()
            .FirstOrDefaultAsync(h => h.Id == hizmetId);

        if (hizmet is null)
        {
            return NotFound();
        }

        var veteriner = await _dbContext.Veterinerler
            .AsNoTracking()
            .FirstOrDefaultAsync(v => v.Id == veterinerId);

        if (veteriner is null)
        {
            TempData["HataMesaji"] = "Seçilen veteriner hekim bulunamadı.";
            return RedirectToAction(nameof(Details), new { id = hizmetId });
        }

        if (veteriner.KlinikId != hizmet.KlinikId)
        {
            TempData["HataMesaji"] = "Veteriner hekim yalnızca görev yaptığı kliniğin hizmetlerine atanabilir.";
            return RedirectToAction(nameof(Details), new { id = hizmetId });
        }

        var mevcutMu = await _dbContext.VeterinerHizmetler
            .AsNoTracking()
            .AnyAsync(vh => vh.VeterinerId == veterinerId && vh.HizmetId == hizmetId);

        if (mevcutMu)
        {
            TempData["HataMesaji"] = "Bu veteriner–hizmet ilişkisi zaten tanımlı.";
            return RedirectToAction(nameof(Details), new { id = hizmetId });
        }

        try
        {
            _dbContext.VeterinerHizmetler.Add(new VeterinerHizmet
            {
                VeterinerId = veterinerId,
                HizmetId = hizmetId
            });
            await _dbContext.SaveChangesAsync();
            TempData["BasariMesaji"] = $"'{veteriner.AdSoyad}' bu hizmete başarıyla atandı.";
        }
        catch (DbUpdateException)
        {
            TempData["HataMesaji"] = "Bu veteriner–hizmet ilişkisi zaten tanımlı veya eklenemedi.";
        }

        return RedirectToAction(nameof(Details), new { id = hizmetId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> VeterinerKaldir(int hizmetId, int veterinerId)
    {
        var iliski = await _dbContext.VeterinerHizmetler
            .FirstOrDefaultAsync(vh => vh.HizmetId == hizmetId && vh.VeterinerId == veterinerId);

        if (iliski is null)
        {
            TempData["HataMesaji"] = "Kaldırılacak veteriner–hizmet ilişkisi bulunamadı.";
            return RedirectToAction(nameof(Details), new { id = hizmetId });
        }

        _dbContext.VeterinerHizmetler.Remove(iliski);
        await _dbContext.SaveChangesAsync();

        TempData["BasariMesaji"] = "Veteriner–hizmet ilişkisi kaldırıldı.";
        return RedirectToAction(nameof(Details), new { id = hizmetId });
    }

    private async Task ValidateHizmetAsync(HizmetFormViewModel model, int? haricId)
    {
        var klinikVar = await _dbContext.Klinikler
            .AsNoTracking()
            .AnyAsync(k => k.Id == model.KlinikId);

        if (!klinikVar)
        {
            ModelState.AddModelError(nameof(model.KlinikId), "Geçerli bir klinik seçiniz.");
            return;
        }

        var ad = model.Ad?.Trim();
        if (!string.IsNullOrWhiteSpace(ad))
        {
            var adLower = ad.ToLowerInvariant();
            var ayniAdVar = await _dbContext.Hizmetler
                .AsNoTracking()
                .AnyAsync(h =>
                    h.KlinikId == model.KlinikId &&
                    h.Ad.ToLower() == adLower &&
                    (!haricId.HasValue || h.Id != haricId.Value));

            if (ayniAdVar)
            {
                ModelState.AddModelError(nameof(model.Ad), "Seçilen klinikte bu isimde bir hizmet zaten mevcut.");
            }
        }
    }

    private async Task<IReadOnlyList<SelectListItem>> GetKlinikSelectListAsync(int? selectedId)
    {
        return await _dbContext.Klinikler
            .AsNoTracking()
            .OrderBy(k => k.Ad)
            .Select(k => new SelectListItem
            {
                Value = k.Id.ToString(),
                Text = k.Ad,
                Selected = selectedId.HasValue && k.Id == selectedId.Value
            })
            .ToListAsync();
    }
}
