using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiRandevuSistemi.Data;
using VeterinerKlinigiRandevuSistemi.Models.Entities;
using VeterinerKlinigiRandevuSistemi.Models.ViewModels.Yonetim;
using VeterinerKlinigiRandevuSistemi.Security;

namespace VeterinerKlinigiRandevuSistemi.Controllers;

[Authorize(Policy = YetkiPolitikalari.SadeceAdmin)]
public class KlinikController : Controller
{
    private readonly ApplicationDbContext _dbContext;

    public KlinikController(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var klinikler = await _dbContext.Klinikler
            .AsNoTracking()
            .OrderBy(k => k.Ad)
            .Select(k => new KlinikListeItemViewModel
            {
                Id = k.Id,
                Ad = k.Ad,
                Telefon = k.Telefon,
                AcilisSaati = k.AcilisSaati,
                KapanisSaati = k.KapanisSaati,
                CalismaGunleri = k.CalismaGunleri,
                AktifMi = k.AktifMi,
                HizmetSayisi = k.Hizmetler.Count,
                VeterinerSayisi = k.Veterinerler.Count
            })
            .ToListAsync();

        return View(klinikler);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var klinik = await _dbContext.Klinikler
            .AsNoTracking()
            .FirstOrDefaultAsync(k => k.Id == id);

        if (klinik is null)
        {
            return NotFound();
        }

        var hizmetler = await _dbContext.Hizmetler
            .AsNoTracking()
            .Where(h => h.KlinikId == klinik.Id)
            .OrderBy(h => h.Ad)
            .Select(h => new HizmetOzetItem
            {
                Id = h.Id,
                Ad = h.Ad,
                SureDakika = h.SureDakika,
                Ucret = h.Ucret,
                AktifMi = h.AktifMi
            })
            .ToListAsync();

        var veterinerler = await _dbContext.Veterinerler
            .AsNoTracking()
            .Where(v => v.KlinikId == klinik.Id)
            .OrderBy(v => v.Ad)
            .ThenBy(v => v.Soyad)
            .Select(v => new VeterinerOzetItem
            {
                Id = v.Id,
                AdSoyad = string.IsNullOrWhiteSpace(v.Unvan) ? v.Ad + " " + v.Soyad : v.Unvan + " " + v.Ad + " " + v.Soyad,
                Eposta = v.Eposta,
                AktifMi = v.AktifMi,
                KullaniciBagliMi = v.KullaniciId != null
            })
            .ToListAsync();

        return View(new KlinikDetayViewModel
        {
            Id = klinik.Id,
            Ad = klinik.Ad,
            Adres = klinik.Adres,
            Telefon = klinik.Telefon,
            Eposta = klinik.Eposta,
            AcilisSaati = klinik.AcilisSaati,
            KapanisSaati = klinik.KapanisSaati,
            CalismaGunleri = klinik.CalismaGunleri,
            Aciklama = klinik.Aciklama,
            AktifMi = klinik.AktifMi,
            OlusturulmaTarihi = klinik.OlusturulmaTarihi,
            Hizmetler = hizmetler,
            Veterinerler = veterinerler
        });
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new KlinikFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("Ad,Adres,Telefon,Eposta,AcilisSaati,KapanisSaati,CalismaGunleri,Aciklama,AktifMi")] KlinikFormViewModel model)
    {
        await ValidateKlinikAsync(model, haricId: null);
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var entity = new Klinik
        {
            Ad = model.Ad.Trim(),
            Adres = model.Adres.Trim(),
            Telefon = model.Telefon.Trim(),
            Eposta = string.IsNullOrWhiteSpace(model.Eposta) ? null : model.Eposta.Trim(),
            AcilisSaati = model.AcilisSaati,
            KapanisSaati = model.KapanisSaati,
            CalismaGunleri = string.IsNullOrWhiteSpace(model.CalismaGunleri) ? null : model.CalismaGunleri.Trim(),
            Aciklama = string.IsNullOrWhiteSpace(model.Aciklama) ? null : model.Aciklama.Trim(),
            AktifMi = model.AktifMi
        };

        _dbContext.Klinikler.Add(entity);
        await _dbContext.SaveChangesAsync();

        TempData["BasariMesaji"] = $"'{entity.Ad}' kliniği başarıyla oluşturuldu.";
        return RedirectToAction(nameof(Details), new { id = entity.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var klinik = await _dbContext.Klinikler
            .AsNoTracking()
            .FirstOrDefaultAsync(k => k.Id == id);

        if (klinik is null)
        {
            return NotFound();
        }

        return View(new KlinikFormViewModel
        {
            Id = klinik.Id,
            Ad = klinik.Ad,
            Adres = klinik.Adres,
            Telefon = klinik.Telefon,
            Eposta = klinik.Eposta,
            AcilisSaati = klinik.AcilisSaati,
            KapanisSaati = klinik.KapanisSaati,
            CalismaGunleri = klinik.CalismaGunleri,
            Aciklama = klinik.Aciklama,
            AktifMi = klinik.AktifMi
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        [Bind("Ad,Adres,Telefon,Eposta,AcilisSaati,KapanisSaati,CalismaGunleri,Aciklama,AktifMi")] KlinikFormViewModel model)
    {
        var klinik = await _dbContext.Klinikler.FirstOrDefaultAsync(k => k.Id == id);
        if (klinik is null)
        {
            return NotFound();
        }

        model.Id = klinik.Id;
        await ValidateKlinikAsync(model, haricId: klinik.Id);
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        klinik.Ad = model.Ad.Trim();
        klinik.Adres = model.Adres.Trim();
        klinik.Telefon = model.Telefon.Trim();
        klinik.Eposta = string.IsNullOrWhiteSpace(model.Eposta) ? null : model.Eposta.Trim();
        klinik.AcilisSaati = model.AcilisSaati;
        klinik.KapanisSaati = model.KapanisSaati;
        klinik.CalismaGunleri = string.IsNullOrWhiteSpace(model.CalismaGunleri) ? null : model.CalismaGunleri.Trim();
        klinik.Aciklama = string.IsNullOrWhiteSpace(model.Aciklama) ? null : model.Aciklama.Trim();
        klinik.AktifMi = model.AktifMi;

        await _dbContext.SaveChangesAsync();

        TempData["BasariMesaji"] = $"'{klinik.Ad}' kliniği başarıyla güncellendi.";
        return RedirectToAction(nameof(Details), new { id = klinik.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var klinik = await _dbContext.Klinikler
            .AsNoTracking()
            .FirstOrDefaultAsync(k => k.Id == id);

        if (klinik is null)
        {
            return NotFound();
        }

        var hizmetSayisi = await _dbContext.Hizmetler.CountAsync(h => h.KlinikId == klinik.Id);
        var veterinerSayisi = await _dbContext.Veterinerler.CountAsync(v => v.KlinikId == klinik.Id);

        return View(new KlinikListeItemViewModel
        {
            Id = klinik.Id,
            Ad = klinik.Ad,
            Telefon = klinik.Telefon,
            AcilisSaati = klinik.AcilisSaati,
            KapanisSaati = klinik.KapanisSaati,
            CalismaGunleri = klinik.CalismaGunleri,
            AktifMi = klinik.AktifMi,
            HizmetSayisi = hizmetSayisi,
            VeterinerSayisi = veterinerSayisi
        });
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var klinik = await _dbContext.Klinikler.FirstOrDefaultAsync(k => k.Id == id);
        if (klinik is null)
        {
            return NotFound();
        }

        var hasHizmet = await _dbContext.Hizmetler.AnyAsync(h => h.KlinikId == klinik.Id);
        var hasVeteriner = await _dbContext.Veterinerler.AnyAsync(v => v.KlinikId == klinik.Id);
        if (hasHizmet || hasVeteriner)
        {
            TempData["HataMesaji"] =
                "Bu kliniğe bağlı hizmet veya veteriner kayıtları bulunduğu için silinemez. " +
                "Önce bağlı kayıtları kaldırabilir veya kliniği pasif duruma alabilirsiniz.";
            return RedirectToAction(nameof(Delete), new { id = klinik.Id });
        }

        var ad = klinik.Ad;
        try
        {
            _dbContext.Klinikler.Remove(klinik);
            await _dbContext.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            TempData["HataMesaji"] =
                "Bu kliniğe bağlı kayıtlar bulunduğu için silme işlemi gerçekleştirilemedi.";
            return RedirectToAction(nameof(Delete), new { id = klinik.Id });
        }

        TempData["BasariMesaji"] = $"'{ad}' kliniği başarıyla silindi.";
        return RedirectToAction(nameof(Index));
    }

    private async Task ValidateKlinikAsync(KlinikFormViewModel model, int? haricId)
    {
        if (model.KapanisSaati <= model.AcilisSaati)
        {
            ModelState.AddModelError(nameof(model.KapanisSaati), "Kapanış saati, açılış saatinden sonra olmalıdır.");
        }

        var ad = model.Ad?.Trim();
        if (!string.IsNullOrWhiteSpace(ad))
        {
            var adLower = ad.ToLowerInvariant();
            var ayniAdVar = await _dbContext.Klinikler
                .AsNoTracking()
                .AnyAsync(k => k.Ad.ToLower() == adLower && (!haricId.HasValue || k.Id != haricId.Value));

            if (ayniAdVar)
            {
                ModelState.AddModelError(nameof(model.Ad), "Bu isimde bir klinik zaten kayıtlı.");
            }
        }
    }
}
