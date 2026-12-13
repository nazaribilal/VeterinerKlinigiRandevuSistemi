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
public class VeterinerController : Controller
{
    private readonly ApplicationDbContext _dbContext;

    public VeterinerController(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int? klinikId = null)
    {
        var query = _dbContext.Veterinerler.AsNoTracking();
        if (klinikId.HasValue)
        {
            query = query.Where(v => v.KlinikId == klinikId.Value);
        }

        var veterinerler = await query
            .OrderBy(v => v.Klinik.Ad)
            .ThenBy(v => v.Ad)
            .ThenBy(v => v.Soyad)
            .Select(v => new VeterinerListeItemViewModel
            {
                Id = v.Id,
                KlinikId = v.KlinikId,
                KlinikAdi = v.Klinik.Ad,
                AdSoyad = string.IsNullOrWhiteSpace(v.Unvan)
                    ? v.Ad + " " + v.Soyad
                    : v.Unvan + " " + v.Ad + " " + v.Soyad,
                Telefon = v.Telefon,
                Eposta = v.Eposta,
                LisansNo = v.LisansNo,
                AktifMi = v.AktifMi,
                KullaniciBagliMi = v.KullaniciId != null,
                UzmanlikSayisi = v.VeterinerUzmanliklar.Count,
                HizmetSayisi = v.VeterinerHizmetler.Count,
                CalismaSaatiSayisi = v.CalismaSaatleri.Count,
                RandevuSayisi = v.Randevular.Count
            })
            .ToListAsync();

        return View(new VeterinerListeViewModel
        {
            SeciliKlinikId = klinikId,
            KlinikSecenekleri = await GetKlinikSelectListAsync(klinikId),
            Veterinerler = veterinerler
        });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var vet = await _dbContext.Veterinerler
            .AsNoTracking()
            .Include(v => v.Klinik)
            .Include(v => v.Kullanici)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (vet is null)
        {
            return NotFound();
        }

        var atanmisUzmanlikIds = await _dbContext.VeterinerUzmanliklar
            .AsNoTracking()
            .Where(vu => vu.VeterinerId == vet.Id)
            .Select(vu => vu.UzmanlikId)
            .ToListAsync();

        var atanmisUzmanliklar = await _dbContext.VeterinerUzmanliklar
            .AsNoTracking()
            .Where(vu => vu.VeterinerId == vet.Id)
            .OrderBy(vu => vu.Uzmanlik.Ad)
            .Select(vu => new UzmanlikListeItemViewModel
            {
                Id = vu.UzmanlikId,
                Ad = vu.Uzmanlik.Ad,
                Aciklama = vu.Uzmanlik.Aciklama
            })
            .ToListAsync();

        var eklenebilirUzmanliklar = await _dbContext.Uzmanliklar
            .AsNoTracking()
            .Where(u => !atanmisUzmanlikIds.Contains(u.Id))
            .OrderBy(u => u.Ad)
            .Select(u => new SelectListItem
            {
                Value = u.Id.ToString(),
                Text = u.Ad
            })
            .ToListAsync();

        var atanmisHizmetIds = await _dbContext.VeterinerHizmetler
            .AsNoTracking()
            .Where(vh => vh.VeterinerId == vet.Id)
            .Select(vh => vh.HizmetId)
            .ToListAsync();

        var atanmisHizmetler = await _dbContext.VeterinerHizmetler
            .AsNoTracking()
            .Where(vh => vh.VeterinerId == vet.Id)
            .OrderBy(vh => vh.Hizmet.Ad)
            .Select(vh => new HizmetOzetItem
            {
                Id = vh.HizmetId,
                Ad = vh.Hizmet.Ad,
                SureDakika = vh.Hizmet.SureDakika,
                Ucret = vh.Hizmet.Ucret,
                AktifMi = vh.Hizmet.AktifMi
            })
            .ToListAsync();

        var eklenebilirHizmetler = await _dbContext.Hizmetler
            .AsNoTracking()
            .Where(h => h.KlinikId == vet.KlinikId && !atanmisHizmetIds.Contains(h.Id))
            .OrderBy(h => h.Ad)
            .Select(h => new SelectListItem
            {
                Value = h.Id.ToString(),
                Text = $"{h.Ad} ({h.SureDakika} dk - {h.Ucret:N2} TL)"
            })
            .ToListAsync();

        var calismaSaatiSayisi = await _dbContext.CalismaSaatleri.CountAsync(c => c.VeterinerId == vet.Id);
        var randevuSayisi = await _dbContext.Randevular.CountAsync(r => r.VeterinerId == vet.Id);

        return View(new VeterinerDetayViewModel
        {
            Id = vet.Id,
            KlinikId = vet.KlinikId,
            KlinikAdi = vet.Klinik.Ad,
            AdSoyad = vet.AdSoyad,
            Telefon = vet.Telefon,
            Eposta = vet.Eposta,
            LisansNo = vet.LisansNo,
            AktifMi = vet.AktifMi,
            KullaniciBagliMi = !string.IsNullOrEmpty(vet.KullaniciId),
            BagliKullaniciEposta = vet.Kullanici?.Email,
            OlusturulmaTarihi = vet.OlusturulmaTarihi,
            CalismaSaatiSayisi = calismaSaatiSayisi,
            RandevuSayisi = randevuSayisi,
            AtanmisUzmanliklar = atanmisUzmanliklar,
            EklenebilirUzmanliklar = eklenebilirUzmanliklar,
            AtanmisHizmetler = atanmisHizmetler,
            EklenebilirHizmetler = eklenebilirHizmetler
        });
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? klinikId = null)
    {
        return View(new VeterinerFormViewModel
        {
            KlinikId = klinikId ?? 0,
            AktifMi = true,
            KlinikSecenekleri = await GetKlinikSelectListAsync(klinikId)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("KlinikId,Ad,Soyad,Unvan,Telefon,Eposta,LisansNo,AktifMi")] VeterinerFormViewModel model)
    {
        await ValidateVeterinerAsync(model, haricId: null);
        if (!ModelState.IsValid)
        {
            model.KlinikSecenekleri = await GetKlinikSelectListAsync(model.KlinikId);
            return View(model);
        }

        // KullaniciId alanı form üzerinden kabul edilmez; mevcut Identity bağlantısı korunur.
        var entity = new Veteriner
        {
            KlinikId = model.KlinikId,
            Ad = model.Ad.Trim(),
            Soyad = model.Soyad.Trim(),
            Unvan = string.IsNullOrWhiteSpace(model.Unvan) ? null : model.Unvan.Trim(),
            Telefon = model.Telefon.Trim(),
            Eposta = model.Eposta.Trim(),
            LisansNo = string.IsNullOrWhiteSpace(model.LisansNo) ? null : model.LisansNo.Trim(),
            AktifMi = model.AktifMi
        };

        _dbContext.Veterinerler.Add(entity);
        await _dbContext.SaveChangesAsync();

        TempData["BasariMesaji"] = $"'{entity.AdSoyad}' başarıyla eklendi.";
        return RedirectToAction(nameof(Details), new { id = entity.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var vet = await _dbContext.Veterinerler
            .AsNoTracking()
            .Include(v => v.Kullanici)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (vet is null)
        {
            return NotFound();
        }

        return View(new VeterinerFormViewModel
        {
            Id = vet.Id,
            KlinikId = vet.KlinikId,
            Ad = vet.Ad,
            Soyad = vet.Soyad,
            Unvan = vet.Unvan,
            Telefon = vet.Telefon,
            Eposta = vet.Eposta,
            LisansNo = vet.LisansNo,
            AktifMi = vet.AktifMi,
            KullaniciBagliMi = !string.IsNullOrEmpty(vet.KullaniciId),
            BagliKullaniciEposta = vet.Kullanici?.Email,
            KlinikSecenekleri = await GetKlinikSelectListAsync(vet.KlinikId)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        [Bind("KlinikId,Ad,Soyad,Unvan,Telefon,Eposta,LisansNo,AktifMi")] VeterinerFormViewModel model)
    {
        var vet = await _dbContext.Veterinerler
            .Include(v => v.Kullanici)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (vet is null)
        {
            return NotFound();
        }

        model.Id = vet.Id;
        model.KullaniciBagliMi = !string.IsNullOrEmpty(vet.KullaniciId);
        model.BagliKullaniciEposta = vet.Kullanici?.Email;

        if (vet.KlinikId != model.KlinikId)
        {
            var eskiKlinikHizmetVar = await _dbContext.VeterinerHizmetler
                .AsNoTracking()
                .AnyAsync(vh => vh.VeterinerId == vet.Id && vh.Hizmet.KlinikId != model.KlinikId);

            if (eskiKlinikHizmetVar)
            {
                ModelState.AddModelError(
                    nameof(model.KlinikId),
                    "Bu veterinerin önceki kliniğe ait atanmış hizmetleri bulunuyor. Kliniği değiştirmeden önce hizmet atamalarını kaldırınız.");
            }
        }

        await ValidateVeterinerAsync(model, haricId: vet.Id);
        if (!ModelState.IsValid)
        {
            model.KlinikSecenekleri = await GetKlinikSelectListAsync(model.KlinikId);
            return View(model);
        }

        // KullaniciId kesinlikle değiştirilmez; mevcut Identity bağlantısı korunur.
        vet.KlinikId = model.KlinikId;
        vet.Ad = model.Ad.Trim();
        vet.Soyad = model.Soyad.Trim();
        vet.Unvan = string.IsNullOrWhiteSpace(model.Unvan) ? null : model.Unvan.Trim();
        vet.Telefon = model.Telefon.Trim();
        vet.Eposta = model.Eposta.Trim();
        vet.LisansNo = string.IsNullOrWhiteSpace(model.LisansNo) ? null : model.LisansNo.Trim();
        vet.AktifMi = model.AktifMi;

        await _dbContext.SaveChangesAsync();

        TempData["BasariMesaji"] = $"'{vet.AdSoyad}' bilgileri başarıyla güncellendi.";
        return RedirectToAction(nameof(Details), new { id = vet.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var vet = await _dbContext.Veterinerler
            .AsNoTracking()
            .Include(v => v.Klinik)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (vet is null)
        {
            return NotFound();
        }

        return View(new VeterinerListeItemViewModel
        {
            Id = vet.Id,
            KlinikId = vet.KlinikId,
            KlinikAdi = vet.Klinik.Ad,
            AdSoyad = vet.AdSoyad,
            Telefon = vet.Telefon,
            Eposta = vet.Eposta,
            LisansNo = vet.LisansNo,
            AktifMi = vet.AktifMi,
            KullaniciBagliMi = !string.IsNullOrEmpty(vet.KullaniciId),
            UzmanlikSayisi = await _dbContext.VeterinerUzmanliklar.CountAsync(vu => vu.VeterinerId == vet.Id),
            HizmetSayisi = await _dbContext.VeterinerHizmetler.CountAsync(vh => vh.VeterinerId == vet.Id),
            CalismaSaatiSayisi = await _dbContext.CalismaSaatleri.CountAsync(c => c.VeterinerId == vet.Id),
            RandevuSayisi = await _dbContext.Randevular.CountAsync(r => r.VeterinerId == vet.Id)
        });
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var vet = await _dbContext.Veterinerler.FirstOrDefaultAsync(v => v.Id == id);
        if (vet is null)
        {
            return NotFound();
        }

        var hasUzmanlik = await _dbContext.VeterinerUzmanliklar.AnyAsync(vu => vu.VeterinerId == vet.Id);
        var hasHizmet = await _dbContext.VeterinerHizmetler.AnyAsync(vh => vh.VeterinerId == vet.Id);
        var hasCalismaSaati = await _dbContext.CalismaSaatleri.AnyAsync(c => c.VeterinerId == vet.Id);
        var hasRandevu = await _dbContext.Randevular.AnyAsync(r => r.VeterinerId == vet.Id);

        if (hasUzmanlik || hasHizmet || hasCalismaSaati || hasRandevu)
        {
            TempData["HataMesaji"] =
                "Bu veteriner hekime bağlı uzmanlık, hizmet, çalışma saati veya randevu kayıtları bulunduğu için silinemez. " +
                "Önce ilişkili kayıtları kaldırabilir veya veterineri pasif duruma alabilirsiniz.";
            return RedirectToAction(nameof(Delete), new { id = vet.Id });
        }

        var adSoyad = vet.AdSoyad;
        try
        {
            _dbContext.Veterinerler.Remove(vet);
            await _dbContext.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            TempData["HataMesaji"] = "Bu veteriner hekime bağlı kayıtlar bulunduğu için silme işlemi gerçekleştirilemedi.";
            return RedirectToAction(nameof(Delete), new { id = vet.Id });
        }

        TempData["BasariMesaji"] = $"'{adSoyad}' kaydı başarıyla silindi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UzmanlikEkle(int veterinerId, int uzmanlikId)
    {
        var vetVar = await _dbContext.Veterinerler.AsNoTracking().AnyAsync(v => v.Id == veterinerId);
        if (!vetVar)
        {
            return NotFound();
        }

        var uzmanlik = await _dbContext.Uzmanliklar.AsNoTracking().FirstOrDefaultAsync(u => u.Id == uzmanlikId);
        if (uzmanlik is null)
        {
            TempData["HataMesaji"] = "Seçilen uzmanlık alanı bulunamadı.";
            return RedirectToAction(nameof(Details), new { id = veterinerId });
        }

        var mevcutMu = await _dbContext.VeterinerUzmanliklar
            .AsNoTracking()
            .AnyAsync(vu => vu.VeterinerId == veterinerId && vu.UzmanlikId == uzmanlikId);

        if (mevcutMu)
        {
            TempData["HataMesaji"] = "Bu uzmanlık alanı veterinere zaten atanmış.";
            return RedirectToAction(nameof(Details), new { id = veterinerId });
        }

        try
        {
            _dbContext.VeterinerUzmanliklar.Add(new VeterinerUzmanlik
            {
                VeterinerId = veterinerId,
                UzmanlikId = uzmanlikId
            });
            await _dbContext.SaveChangesAsync();
            TempData["BasariMesaji"] = $"'{uzmanlik.Ad}' uzmanlık alanı eklendi.";
        }
        catch (DbUpdateException)
        {
            TempData["HataMesaji"] = "Uzmanlık ilişkisi zaten mevcut veya eklenemedi.";
        }

        return RedirectToAction(nameof(Details), new { id = veterinerId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UzmanlikKaldir(int veterinerId, int uzmanlikId)
    {
        var iliski = await _dbContext.VeterinerUzmanliklar
            .FirstOrDefaultAsync(vu => vu.VeterinerId == veterinerId && vu.UzmanlikId == uzmanlikId);

        if (iliski is null)
        {
            TempData["HataMesaji"] = "Kaldırılacak veteriner–uzmanlık ilişkisi bulunamadı.";
            return RedirectToAction(nameof(Details), new { id = veterinerId });
        }

        _dbContext.VeterinerUzmanliklar.Remove(iliski);
        await _dbContext.SaveChangesAsync();

        TempData["BasariMesaji"] = "Uzmanlık ataması kaldırıldı.";
        return RedirectToAction(nameof(Details), new { id = veterinerId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> HizmetEkle(int veterinerId, int hizmetId)
    {
        var vet = await _dbContext.Veterinerler.AsNoTracking().FirstOrDefaultAsync(v => v.Id == veterinerId);
        if (vet is null)
        {
            return NotFound();
        }

        var hizmet = await _dbContext.Hizmetler.AsNoTracking().FirstOrDefaultAsync(h => h.Id == hizmetId);
        if (hizmet is null)
        {
            TempData["HataMesaji"] = "Seçilen hizmet bulunamadı.";
            return RedirectToAction(nameof(Details), new { id = veterinerId });
        }

        if (hizmet.KlinikId != vet.KlinikId)
        {
            TempData["HataMesaji"] = "Veterinere yalnızca görev yaptığı kliniğe ait hizmetler atanabilir.";
            return RedirectToAction(nameof(Details), new { id = veterinerId });
        }

        var mevcutMu = await _dbContext.VeterinerHizmetler
            .AsNoTracking()
            .AnyAsync(vh => vh.VeterinerId == veterinerId && vh.HizmetId == hizmetId);

        if (mevcutMu)
        {
            TempData["HataMesaji"] = "Bu hizmet veterinere zaten atanmış.";
            return RedirectToAction(nameof(Details), new { id = veterinerId });
        }

        try
        {
            _dbContext.VeterinerHizmetler.Add(new VeterinerHizmet
            {
                VeterinerId = veterinerId,
                HizmetId = hizmetId
            });
            await _dbContext.SaveChangesAsync();
            TempData["BasariMesaji"] = $"'{hizmet.Ad}' hizmeti veterinere atandı.";
        }
        catch (DbUpdateException)
        {
            TempData["HataMesaji"] = "Hizmet ilişkisi zaten mevcut veya eklenemedi.";
        }

        return RedirectToAction(nameof(Details), new { id = veterinerId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> HizmetKaldir(int veterinerId, int hizmetId)
    {
        var iliski = await _dbContext.VeterinerHizmetler
            .FirstOrDefaultAsync(vh => vh.VeterinerId == veterinerId && vh.HizmetId == hizmetId);

        if (iliski is null)
        {
            TempData["HataMesaji"] = "Kaldırılacak veteriner–hizmet ilişkisi bulunamadı.";
            return RedirectToAction(nameof(Details), new { id = veterinerId });
        }

        _dbContext.VeterinerHizmetler.Remove(iliski);
        await _dbContext.SaveChangesAsync();

        TempData["BasariMesaji"] = "Hizmet ataması kaldırıldı.";
        return RedirectToAction(nameof(Details), new { id = veterinerId });
    }

    private async Task ValidateVeterinerAsync(VeterinerFormViewModel model, int? haricId)
    {
        var klinikVar = await _dbContext.Klinikler.AsNoTracking().AnyAsync(k => k.Id == model.KlinikId);
        if (!klinikVar)
        {
            ModelState.AddModelError(nameof(model.KlinikId), "Geçerli bir klinik seçiniz.");
        }

        var eposta = model.Eposta?.Trim();
        if (!string.IsNullOrWhiteSpace(eposta))
        {
            var epostaLower = eposta.ToLowerInvariant();
            var epostaVar = await _dbContext.Veterinerler
                .AsNoTracking()
                .AnyAsync(v => v.Eposta.ToLower() == epostaLower && (!haricId.HasValue || v.Id != haricId.Value));

            if (epostaVar)
            {
                ModelState.AddModelError(nameof(model.Eposta), "Bu e-posta adresi başka bir veteriner kaydında kullanılıyor.");
            }
        }

        var lisansNo = model.LisansNo?.Trim();
        if (!string.IsNullOrWhiteSpace(lisansNo))
        {
            var lisansLower = lisansNo.ToLowerInvariant();
            var lisansVar = await _dbContext.Veterinerler
                .AsNoTracking()
                .AnyAsync(v =>
                    v.LisansNo != null &&
                    v.LisansNo.ToLower() == lisansLower &&
                    (!haricId.HasValue || v.Id != haricId.Value));

            if (lisansVar)
            {
                ModelState.AddModelError(nameof(model.LisansNo), "Bu lisans numarası başka bir veteriner kaydında kullanılıyor.");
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
