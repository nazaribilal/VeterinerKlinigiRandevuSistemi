using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiRandevuSistemi.Data;
using VeterinerKlinigiRandevuSistemi.Models.Entities;
using VeterinerKlinigiRandevuSistemi.Models.Identity;
using VeterinerKlinigiRandevuSistemi.Models.ViewModels.Yonetim;
using VeterinerKlinigiRandevuSistemi.Security;

namespace VeterinerKlinigiRandevuSistemi.Controllers;

[Authorize(Policy = YetkiPolitikalari.VeterinerVeyaAdmin)]
public class CalismaSaatiController : Controller
{
    private readonly ApplicationDbContext _dbContext;

    public CalismaSaatiController(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    private bool IsAdmin => User.IsInRole(Roller.Admin);

    [HttpGet]
    public async Task<IActionResult> Index(int? veterinerId = null)
    {
        int? hedefVeterinerId = veterinerId;
        string? seciliVetAdi = null;

        if (!IsAdmin)
        {
            var currentVetId = await GetCurrentVeterinerIdAsync();
            if (!currentVetId.HasValue)
            {
                return Forbid();
            }

            if (veterinerId.HasValue && veterinerId.Value != currentVetId.Value)
            {
                return NotFound();
            }

            hedefVeterinerId = currentVetId.Value;
        }

        var query = _dbContext.CalismaSaatleri.AsNoTracking();
        if (hedefVeterinerId.HasValue)
        {
            query = query.Where(c => c.VeterinerId == hedefVeterinerId.Value);

            seciliVetAdi = await _dbContext.Veterinerler
                .AsNoTracking()
                .Where(v => v.Id == hedefVeterinerId.Value)
                .Select(v => string.IsNullOrWhiteSpace(v.Unvan)
                    ? v.Ad + " " + v.Soyad
                    : v.Unvan + " " + v.Ad + " " + v.Soyad)
                .FirstOrDefaultAsync();
        }

        var rawList = await query
            .Select(c => new CalismaSaatiListeItemViewModel
            {
                Id = c.Id,
                VeterinerId = c.VeterinerId,
                VeterinerAdSoyad = string.IsNullOrWhiteSpace(c.Veteriner.Unvan)
                    ? c.Veteriner.Ad + " " + c.Veteriner.Soyad
                    : c.Veteriner.Unvan + " " + c.Veteriner.Ad + " " + c.Veteriner.Soyad,
                KlinikAdi = c.Veteriner.Klinik.Ad,
                Gun = c.Gun,
                BaslangicSaati = c.BaslangicSaati,
                BitisSaati = c.BitisSaati,
                AktifMi = c.AktifMi
            })
            .ToListAsync();

        var sirali = rawList
            .OrderBy(c => c.VeterinerAdSoyad)
            .ThenBy(c => GunYardimcisi.SiraNo(c.Gun))
            .ThenBy(c => c.BaslangicSaati)
            .ToList();

        return View(new CalismaSaatiListeViewModel
        {
            AdminMi = IsAdmin,
            SeciliVeterinerId = hedefVeterinerId,
            SeciliVeterinerAdi = seciliVetAdi,
            VeterinerSecenekleri = IsAdmin ? await GetVeterinerSelectListAsync(hedefVeterinerId) : [],
            Kayitlar = sirali
        });
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? veterinerId = null)
    {
        int seciliVetId;
        string? vetAdi = null;
        string? klinikSaatBilgisi = null;

        if (IsAdmin)
        {
            seciliVetId = veterinerId ?? 0;
        }
        else
        {
            var currentVetId = await GetCurrentVeterinerIdAsync();
            if (!currentVetId.HasValue)
            {
                return Forbid();
            }

            if (veterinerId.HasValue && veterinerId.Value != currentVetId.Value)
            {
                return NotFound();
            }

            seciliVetId = currentVetId.Value;
            var vet = await _dbContext.Veterinerler
                .AsNoTracking()
                .Include(v => v.Klinik)
                .FirstOrDefaultAsync(v => v.Id == seciliVetId);

            if (vet is null)
            {
                return Forbid();
            }

            vetAdi = vet.AdSoyad;
            klinikSaatBilgisi = $"{vet.Klinik.Ad} ({vet.Klinik.AcilisSaati:hh\\:mm} – {vet.Klinik.KapanisSaati:hh\\:mm})";
        }

        return View(new CalismaSaatiFormViewModel
        {
            AdminMi = IsAdmin,
            VeterinerId = seciliVetId,
            VeterinerAdSoyad = vetAdi,
            KlinikSaatBilgisi = klinikSaatBilgisi,
            Gun = DayOfWeek.Monday,
            BaslangicSaati = new TimeSpan(9, 0, 0),
            BitisSaati = new TimeSpan(17, 0, 0),
            AktifMi = true,
            VeterinerSecenekleri = IsAdmin ? await GetVeterinerSelectListAsync(seciliVetId) : [],
            GunSecenekleri = GunYardimcisi.GunSecenekleri(DayOfWeek.Monday)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("VeterinerId,Gun,BaslangicSaati,BitisSaati,AktifMi")] CalismaSaatiFormViewModel model)
    {
        int hedefVeterinerId;
        if (IsAdmin)
        {
            hedefVeterinerId = model.VeterinerId;
        }
        else
        {
            var currentVetId = await GetCurrentVeterinerIdAsync();
            if (!currentVetId.HasValue)
            {
                return Forbid();
            }

            // Veteriner kullanıcısı için VeterinerId her zaman sunucuda Identity üzerinden sabitlenir.
            hedefVeterinerId = currentVetId.Value;
            model.VeterinerId = hedefVeterinerId;
        }

        await ValidateCalismaSaatiAsync(model, hedefVeterinerId, haricId: null);
        if (!ModelState.IsValid)
        {
            await PopulateFormLookupsAsync(model, hedefVeterinerId);
            return View(model);
        }

        var entity = new CalismaSaati
        {
            VeterinerId = hedefVeterinerId,
            Gun = model.Gun,
            BaslangicSaati = model.BaslangicSaati,
            BitisSaati = model.BitisSaati,
            AktifMi = model.AktifMi
        };

        _dbContext.CalismaSaatleri.Add(entity);
        await _dbContext.SaveChangesAsync();

        TempData["BasariMesaji"] =
            $"{GunYardimcisi.TurkceAd(entity.Gun)} ({entity.BaslangicSaati:hh\\:mm} – {entity.BitisSaati:hh\\:mm}) çalışma saati eklendi.";

        return RedirectToAction(nameof(Index), IsAdmin ? new { veterinerId = hedefVeterinerId } : null);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var kayit = await FindAuthorizedCalismaSaatiAsync(id, asNoTracking: true);
        if (kayit is null)
        {
            return NotFound();
        }

        var model = new CalismaSaatiFormViewModel
        {
            Id = kayit.Id,
            AdminMi = IsAdmin,
            VeterinerId = kayit.VeterinerId,
            VeterinerAdSoyad = kayit.Veteriner.AdSoyad,
            KlinikSaatBilgisi = $"{kayit.Veteriner.Klinik.Ad} ({kayit.Veteriner.Klinik.AcilisSaati:hh\\:mm} – {kayit.Veteriner.Klinik.KapanisSaati:hh\\:mm})",
            Gun = kayit.Gun,
            BaslangicSaati = kayit.BaslangicSaati,
            BitisSaati = kayit.BitisSaati,
            AktifMi = kayit.AktifMi,
            VeterinerSecenekleri = IsAdmin ? await GetVeterinerSelectListAsync(kayit.VeterinerId) : [],
            GunSecenekleri = GunYardimcisi.GunSecenekleri(kayit.Gun)
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        [Bind("VeterinerId,Gun,BaslangicSaati,BitisSaati,AktifMi")] CalismaSaatiFormViewModel model)
    {
        var kayit = await FindAuthorizedCalismaSaatiAsync(id, asNoTracking: false);
        if (kayit is null)
        {
            return NotFound();
        }

        var hedefVeterinerId = IsAdmin ? model.VeterinerId : kayit.VeterinerId;
        model.Id = kayit.Id;
        model.VeterinerId = hedefVeterinerId;

        await ValidateCalismaSaatiAsync(model, hedefVeterinerId, haricId: kayit.Id);
        if (!ModelState.IsValid)
        {
            await PopulateFormLookupsAsync(model, hedefVeterinerId);
            return View(model);
        }

        kayit.VeterinerId = hedefVeterinerId;
        kayit.Gun = model.Gun;
        kayit.BaslangicSaati = model.BaslangicSaati;
        kayit.BitisSaati = model.BitisSaati;
        kayit.AktifMi = model.AktifMi;

        await _dbContext.SaveChangesAsync();

        TempData["BasariMesaji"] = "Çalışma saati başarıyla güncellendi.";
        return RedirectToAction(nameof(Index), IsAdmin ? new { veterinerId = hedefVeterinerId } : null);
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var kayit = await FindAuthorizedCalismaSaatiAsync(id, asNoTracking: true);
        if (kayit is null)
        {
            return NotFound();
        }

        return View(new CalismaSaatiListeItemViewModel
        {
            Id = kayit.Id,
            VeterinerId = kayit.VeterinerId,
            VeterinerAdSoyad = kayit.Veteriner.AdSoyad,
            KlinikAdi = kayit.Veteriner.Klinik.Ad,
            Gun = kayit.Gun,
            BaslangicSaati = kayit.BaslangicSaati,
            BitisSaati = kayit.BitisSaati,
            AktifMi = kayit.AktifMi
        });
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var kayit = await FindAuthorizedCalismaSaatiAsync(id, asNoTracking: false);
        if (kayit is null)
        {
            return NotFound();
        }

        var vetId = kayit.VeterinerId;
        _dbContext.CalismaSaatleri.Remove(kayit);
        await _dbContext.SaveChangesAsync();

        TempData["BasariMesaji"] = "Çalışma saati başarıyla silindi.";
        return RedirectToAction(nameof(Index), IsAdmin ? new { veterinerId = vetId } : null);
    }

    private async Task<CalismaSaati?> FindAuthorizedCalismaSaatiAsync(int id, bool asNoTracking)
    {
        var query = _dbContext.CalismaSaatleri
            .Include(c => c.Veteriner)
                .ThenInclude(v => v.Klinik)
            .AsQueryable();

        if (asNoTracking)
        {
            query = query.AsNoTracking();
        }

        if (IsAdmin)
        {
            return await query.FirstOrDefaultAsync(c => c.Id == id);
        }

        var currentVetId = await GetCurrentVeterinerIdAsync();
        if (!currentVetId.HasValue)
        {
            return null;
        }

        // Veteriner yalnızca kendi çalışma saatine erişebilir; olmayan ve başkasına ait ID aynı 404 yanıtını verir.
        return await query.FirstOrDefaultAsync(c => c.Id == id && c.VeterinerId == currentVetId.Value);
    }

    private async Task ValidateCalismaSaatiAsync(CalismaSaatiFormViewModel model, int hedefVeterinerId, int? haricId)
    {
        if (!Enum.IsDefined(typeof(DayOfWeek), model.Gun))
        {
            ModelState.AddModelError(nameof(model.Gun), "Geçerli bir gün seçiniz.");
        }

        if (model.BaslangicSaati >= model.BitisSaati)
        {
            ModelState.AddModelError(nameof(model.BitisSaati), "Başlangıç saati, bitiş saatinden önce olmalıdır.");
        }

        var veteriner = await _dbContext.Veterinerler
            .AsNoTracking()
            .Include(v => v.Klinik)
            .FirstOrDefaultAsync(v => v.Id == hedefVeterinerId);

        if (veteriner is null)
        {
            ModelState.AddModelError(nameof(model.VeterinerId), "Geçerli bir veteriner hekim seçiniz.");
            return;
        }

        if (model.BaslangicSaati < veteriner.Klinik.AcilisSaati || model.BitisSaati > veteriner.Klinik.KapanisSaati)
        {
            ModelState.AddModelError(
                string.Empty,
                $"Çalışma saati, '{veteriner.Klinik.Ad}' kliniğinin çalışma saatleri " +
                $"({veteriner.Klinik.AcilisSaati:hh\\:mm} – {veteriner.Klinik.KapanisSaati:hh\\:mm}) içinde olmalıdır.");
        }

        if (model.BaslangicSaati < model.BitisSaati)
        {
            var cakismaVar = await _dbContext.CalismaSaatleri
                .AsNoTracking()
                .AnyAsync(c =>
                    c.VeterinerId == hedefVeterinerId &&
                    c.Gun == model.Gun &&
                    (!haricId.HasValue || c.Id != haricId.Value) &&
                    c.BaslangicSaati < model.BitisSaati &&
                    model.BaslangicSaati < c.BitisSaati);

            if (cakismaVar)
            {
                ModelState.AddModelError(
                    string.Empty,
                    $"Bu veteriner için {GunYardimcisi.TurkceAd(model.Gun)} gününde çakışan bir çalışma saati aralığı zaten tanımlı.");
            }
        }
    }

    private async Task PopulateFormLookupsAsync(CalismaSaatiFormViewModel model, int hedefVeterinerId)
    {
        model.AdminMi = IsAdmin;
        model.GunSecenekleri = GunYardimcisi.GunSecenekleri(model.Gun);

        if (IsAdmin)
        {
            model.VeterinerSecenekleri = await GetVeterinerSelectListAsync(hedefVeterinerId);
        }
        else
        {
            var vet = await _dbContext.Veterinerler
                .AsNoTracking()
                .Include(v => v.Klinik)
                .FirstOrDefaultAsync(v => v.Id == hedefVeterinerId);

            if (vet is not null)
            {
                model.VeterinerAdSoyad = vet.AdSoyad;
                model.KlinikSaatBilgisi = $"{vet.Klinik.Ad} ({vet.Klinik.AcilisSaati:hh\\:mm} – {vet.Klinik.KapanisSaati:hh\\:mm})";
            }
        }
    }

    private async Task<IReadOnlyList<SelectListItem>> GetVeterinerSelectListAsync(int? selectedId)
    {
        return await _dbContext.Veterinerler
            .AsNoTracking()
            .Include(v => v.Klinik)
            .OrderBy(v => v.Klinik.Ad)
            .ThenBy(v => v.Ad)
            .ThenBy(v => v.Soyad)
            .Select(v => new SelectListItem
            {
                Value = v.Id.ToString(),
                Text = $"{(string.IsNullOrWhiteSpace(v.Unvan) ? v.Ad + " " + v.Soyad : v.Unvan + " " + v.Ad + " " + v.Soyad)} ({v.Klinik.Ad})",
                Selected = selectedId.HasValue && v.Id == selectedId.Value
            })
            .ToListAsync();
    }

    private async Task<int?> GetCurrentVeterinerIdAsync()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return null;
        }

        return await _dbContext.Veterinerler
            .AsNoTracking()
            .Where(v => v.KullaniciId == userId)
            .Select(v => (int?)v.Id)
            .FirstOrDefaultAsync();
    }
}
