using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiRandevuSistemi.Data;
using VeterinerKlinigiRandevuSistemi.Models.Entities;
using VeterinerKlinigiRandevuSistemi.Models.ViewModels.AsiKaydi;
using VeterinerKlinigiRandevuSistemi.Models.ViewModels.EvcilHayvan;
using VeterinerKlinigiRandevuSistemi.Security;

namespace VeterinerKlinigiRandevuSistemi.Controllers;

[Authorize(Policy = YetkiPolitikalari.SadeceUye)]
public class AsiKaydiController : Controller
{
    private readonly ApplicationDbContext _dbContext;

    public AsiKaydiController(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int? evcilHayvanId = null)
    {
        var ownerId = await GetCurrentOwnerIdAsync();
        if (!ownerId.HasValue)
        {
            return Forbid();
        }

        string? seciliHayvanAdi = null;
        if (evcilHayvanId.HasValue)
        {
            // Sahiplik kontrolü doğrudan sorguda yapılır; olmayan ve başkasına ait ID aynı 404 yanıtını verir.
            var seciliHayvan = await _dbContext.EvcilHayvanlar
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.Id == evcilHayvanId.Value && e.EvcilHayvanSahibiId == ownerId.Value);

            if (seciliHayvan is null)
            {
                return NotFound();
            }

            seciliHayvanAdi = seciliHayvan.Ad;
        }

        var query = _dbContext.AsiKayitlari
            .AsNoTracking()
            .Where(a => a.EvcilHayvan.EvcilHayvanSahibiId == ownerId.Value);

        if (evcilHayvanId.HasValue)
        {
            query = query.Where(a => a.EvcilHayvanId == evcilHayvanId.Value);
        }

        var kayitlar = await query
            .OrderByDescending(a => a.YapildigiTarih)
            .Select(a => new AsiKaydiOzetViewModel
            {
                Id = a.Id,
                EvcilHayvanId = a.EvcilHayvanId,
                EvcilHayvanAdi = a.EvcilHayvan.Ad,
                AsiAdi = a.AsiAdi,
                YapildigiTarih = a.YapildigiTarih,
                SonrakiDozTarihi = a.SonrakiDozTarihi,
                Notlar = a.Notlar
            })
            .ToListAsync();

        var model = new AsiKaydiListeViewModel
        {
            SeciliEvcilHayvanId = evcilHayvanId,
            SeciliEvcilHayvanAdi = seciliHayvanAdi,
            EvcilHayvanSecenekleri = await GetOwnerPetSelectListAsync(ownerId.Value, evcilHayvanId),
            Kayitlar = kayitlar
        };

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var ownerId = await GetCurrentOwnerIdAsync();
        if (!ownerId.HasValue)
        {
            return Forbid();
        }

        var asi = await _dbContext.AsiKayitlari
            .AsNoTracking()
            .Include(a => a.EvcilHayvan)
            .FirstOrDefaultAsync(a => a.Id == id && a.EvcilHayvan.EvcilHayvanSahibiId == ownerId.Value);

        if (asi is null)
        {
            return NotFound();
        }

        var model = new AsiKaydiDetayViewModel
        {
            Id = asi.Id,
            EvcilHayvanId = asi.EvcilHayvanId,
            EvcilHayvanAdi = asi.EvcilHayvan.Ad,
            EvcilHayvanTuru = asi.EvcilHayvan.Tur,
            AsiAdi = asi.AsiAdi,
            YapildigiTarih = asi.YapildigiTarih,
            SonrakiDozTarihi = asi.SonrakiDozTarihi,
            Notlar = asi.Notlar,
            OlusturulmaTarihi = asi.OlusturulmaTarihi
        };

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? evcilHayvanId = null)
    {
        var ownerId = await GetCurrentOwnerIdAsync();
        if (!ownerId.HasValue)
        {
            return Forbid();
        }

        if (evcilHayvanId.HasValue)
        {
            var sahipMi = await _dbContext.EvcilHayvanlar
                .AsNoTracking()
                .AnyAsync(e => e.Id == evcilHayvanId.Value && e.EvcilHayvanSahibiId == ownerId.Value);

            if (!sahipMi)
            {
                return NotFound();
            }
        }

        var secenekler = await GetOwnerPetSelectListAsync(ownerId.Value, evcilHayvanId);
        var model = new AsiKaydiFormViewModel
        {
            EvcilHayvanId = evcilHayvanId ?? 0,
            YapildigiTarih = DateTime.Today,
            EvcilHayvanSecenekleri = secenekler
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("EvcilHayvanId,AsiAdi,YapildigiTarih,SonrakiDozTarihi,Notlar")] AsiKaydiFormViewModel model)
    {
        var ownerId = await GetCurrentOwnerIdAsync();
        if (!ownerId.HasValue)
        {
            return Forbid();
        }

        // Bağlı evcil hayvanın sahipliğini doğrudan sorguda doğrula; olmayan ve başkasına ait ID aynı doğrulama hatasını verir.
        var hedefHayvan = await _dbContext.EvcilHayvanlar
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == model.EvcilHayvanId && e.EvcilHayvanSahibiId == ownerId.Value);

        if (hedefHayvan is null)
        {
            ModelState.AddModelError(nameof(model.EvcilHayvanId), "Geçerli bir evcil hayvan seçiniz.");
        }

        ValidateAsiDates(model);

        if (!ModelState.IsValid)
        {
            model.EvcilHayvanSecenekleri = await GetOwnerPetSelectListAsync(ownerId.Value, model.EvcilHayvanId);
            return View(model);
        }

        var entity = new AsiKaydi
        {
            EvcilHayvanId = hedefHayvan!.Id,
            AsiAdi = model.AsiAdi.Trim(),
            YapildigiTarih = model.YapildigiTarih.Date,
            SonrakiDozTarihi = model.SonrakiDozTarihi?.Date,
            Notlar = string.IsNullOrWhiteSpace(model.Notlar) ? null : model.Notlar.Trim()
        };

        _dbContext.AsiKayitlari.Add(entity);
        await _dbContext.SaveChangesAsync();

        TempData["BasariMesaji"] = $"'{entity.AsiAdi}' aşı kaydı başarıyla oluşturuldu.";
        return RedirectToAction(nameof(Details), new { id = entity.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var ownerId = await GetCurrentOwnerIdAsync();
        if (!ownerId.HasValue)
        {
            return Forbid();
        }

        var asi = await _dbContext.AsiKayitlari
            .AsNoTracking()
            .Include(a => a.EvcilHayvan)
            .FirstOrDefaultAsync(a => a.Id == id && a.EvcilHayvan.EvcilHayvanSahibiId == ownerId.Value);

        if (asi is null)
        {
            return NotFound();
        }

        var model = new AsiKaydiFormViewModel
        {
            Id = asi.Id,
            EvcilHayvanId = asi.EvcilHayvanId,
            AsiAdi = asi.AsiAdi,
            YapildigiTarih = asi.YapildigiTarih,
            SonrakiDozTarihi = asi.SonrakiDozTarihi,
            Notlar = asi.Notlar,
            EvcilHayvanSecenekleri = await GetOwnerPetSelectListAsync(ownerId.Value, asi.EvcilHayvanId)
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        [Bind("EvcilHayvanId,AsiAdi,YapildigiTarih,SonrakiDozTarihi,Notlar")] AsiKaydiFormViewModel model)
    {
        var ownerId = await GetCurrentOwnerIdAsync();
        if (!ownerId.HasValue)
        {
            return Forbid();
        }

        var asi = await _dbContext.AsiKayitlari
            .Include(a => a.EvcilHayvan)
            .FirstOrDefaultAsync(a => a.Id == id && a.EvcilHayvan.EvcilHayvanSahibiId == ownerId.Value);

        if (asi is null)
        {
            return NotFound();
        }

        // Hedef hayvanın da giriş yapan kullanıcıya ait olduğunu doğrudan sorguda doğrula.
        var hedefHayvan = await _dbContext.EvcilHayvanlar
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == model.EvcilHayvanId && e.EvcilHayvanSahibiId == ownerId.Value);

        if (hedefHayvan is null)
        {
            ModelState.AddModelError(nameof(model.EvcilHayvanId), "Geçerli bir evcil hayvan seçiniz.");
        }

        model.Id = asi.Id;
        ValidateAsiDates(model);

        if (!ModelState.IsValid)
        {
            model.EvcilHayvanSecenekleri = await GetOwnerPetSelectListAsync(ownerId.Value, model.EvcilHayvanId);
            return View(model);
        }

        asi.EvcilHayvanId = hedefHayvan!.Id;
        asi.AsiAdi = model.AsiAdi.Trim();
        asi.YapildigiTarih = model.YapildigiTarih.Date;
        asi.SonrakiDozTarihi = model.SonrakiDozTarihi?.Date;
        asi.Notlar = string.IsNullOrWhiteSpace(model.Notlar) ? null : model.Notlar.Trim();

        await _dbContext.SaveChangesAsync();

        TempData["BasariMesaji"] = $"'{asi.AsiAdi}' aşı kaydı başarıyla güncellendi.";
        return RedirectToAction(nameof(Details), new { id = asi.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var ownerId = await GetCurrentOwnerIdAsync();
        if (!ownerId.HasValue)
        {
            return Forbid();
        }

        var asi = await _dbContext.AsiKayitlari
            .AsNoTracking()
            .Include(a => a.EvcilHayvan)
            .FirstOrDefaultAsync(a => a.Id == id && a.EvcilHayvan.EvcilHayvanSahibiId == ownerId.Value);

        if (asi is null)
        {
            return NotFound();
        }

        return View(new AsiKaydiDetayViewModel
        {
            Id = asi.Id,
            EvcilHayvanId = asi.EvcilHayvanId,
            EvcilHayvanAdi = asi.EvcilHayvan.Ad,
            EvcilHayvanTuru = asi.EvcilHayvan.Tur,
            AsiAdi = asi.AsiAdi,
            YapildigiTarih = asi.YapildigiTarih,
            SonrakiDozTarihi = asi.SonrakiDozTarihi,
            Notlar = asi.Notlar,
            OlusturulmaTarihi = asi.OlusturulmaTarihi
        });
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var ownerId = await GetCurrentOwnerIdAsync();
        if (!ownerId.HasValue)
        {
            return Forbid();
        }

        var asi = await _dbContext.AsiKayitlari
            .Include(a => a.EvcilHayvan)
            .FirstOrDefaultAsync(a => a.Id == id && a.EvcilHayvan.EvcilHayvanSahibiId == ownerId.Value);

        if (asi is null)
        {
            return NotFound();
        }

        var evcilHayvanId = asi.EvcilHayvanId;
        var asiAdi = asi.AsiAdi;

        _dbContext.AsiKayitlari.Remove(asi);
        await _dbContext.SaveChangesAsync();

        TempData["BasariMesaji"] = $"'{asiAdi}' aşı kaydı başarıyla silindi.";
        return RedirectToAction(nameof(Index), new { evcilHayvanId });
    }

    private void ValidateAsiDates(AsiKaydiFormViewModel model)
    {
        if (model.YapildigiTarih.Date > DateTime.Today)
        {
            ModelState.AddModelError(
                nameof(model.YapildigiTarih),
                "Aşının yapıldığı tarih bugünden ileri bir tarih olamaz.");
        }

        if (model.SonrakiDozTarihi.HasValue && model.SonrakiDozTarihi.Value.Date < model.YapildigiTarih.Date)
        {
            ModelState.AddModelError(
                nameof(model.SonrakiDozTarihi),
                "Sonraki doz tarihi, aşının yapıldığı tarihten önce olamaz.");
        }
    }

    private async Task<IReadOnlyList<SelectListItem>> GetOwnerPetSelectListAsync(int ownerId, int? selectedId)
    {
        return await _dbContext.EvcilHayvanlar
            .AsNoTracking()
            .Where(e => e.EvcilHayvanSahibiId == ownerId)
            .OrderBy(e => e.Ad)
            .Select(e => new SelectListItem
            {
                Value = e.Id.ToString(),
                Text = $"{e.Ad} ({e.Tur})",
                Selected = selectedId.HasValue && e.Id == selectedId.Value
            })
            .ToListAsync();
    }

    private async Task<int?> GetCurrentOwnerIdAsync()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return null;
        }

        return await _dbContext.EvcilHayvanSahipleri
            .AsNoTracking()
            .Where(s => s.KullaniciId == userId)
            .Select(s => (int?)s.Id)
            .FirstOrDefaultAsync();
    }
}
