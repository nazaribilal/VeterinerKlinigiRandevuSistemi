using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiRandevuSistemi.Data;
using VeterinerKlinigiRandevuSistemi.Models.Entities;
using VeterinerKlinigiRandevuSistemi.Models.ViewModels.EvcilHayvan;
using VeterinerKlinigiRandevuSistemi.Security;

namespace VeterinerKlinigiRandevuSistemi.Controllers;

[Authorize(Policy = YetkiPolitikalari.SadeceUye)]
public class EvcilHayvanController : Controller
{
    private readonly ApplicationDbContext _dbContext;
    private readonly IWebHostEnvironment _environment;

    public EvcilHayvanController(ApplicationDbContext dbContext, IWebHostEnvironment environment)
    {
        _dbContext = dbContext;
        _environment = environment;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var ownerId = await GetCurrentOwnerIdAsync();
        if (!ownerId.HasValue)
        {
            return Forbid();
        }

        var hayvanlar = await _dbContext.EvcilHayvanlar
            .AsNoTracking()
            .Where(e => e.EvcilHayvanSahibiId == ownerId.Value)
            .OrderBy(e => e.Ad)
            .Select(e => new EvcilHayvanListeItemViewModel
            {
                Id = e.Id,
                Ad = e.Ad,
                Tur = e.Tur,
                Irk = e.Irk,
                DogumTarihi = e.DogumTarihi,
                KiloKg = e.KiloKg,
                FotografYolu = e.FotografYolu,
                AktifMi = e.AktifMi,
                AsiSayisi = e.AsiKayitlari.Count,
                MuayeneNotuSayisi = e.Randevular.Count(r => r.MuayeneNotu != null)
            })
            .ToListAsync();

        return View(hayvanlar);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var ownerId = await GetCurrentOwnerIdAsync();
        if (!ownerId.HasValue)
        {
            return Forbid();
        }

        var pet = await _dbContext.EvcilHayvanlar
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == id && e.EvcilHayvanSahibiId == ownerId.Value);

        if (pet is null)
        {
            return NotFound();
        }

        var asilar = await _dbContext.AsiKayitlari
            .AsNoTracking()
            .Where(a => a.EvcilHayvanId == pet.Id && a.EvcilHayvan.EvcilHayvanSahibiId == ownerId.Value)
            .OrderByDescending(a => a.YapildigiTarih)
            .Select(a => new AsiKaydiOzetViewModel
            {
                Id = a.Id,
                EvcilHayvanId = a.EvcilHayvanId,
                EvcilHayvanAdi = pet.Ad,
                AsiAdi = a.AsiAdi,
                YapildigiTarih = a.YapildigiTarih,
                SonrakiDozTarihi = a.SonrakiDozTarihi,
                Notlar = a.Notlar
            })
            .ToListAsync();

        var muayeneNotlari = await _dbContext.MuayeneNotlari
            .AsNoTracking()
            .Where(m => m.Randevu.EvcilHayvanId == pet.Id && m.Randevu.EvcilHayvan.EvcilHayvanSahibiId == ownerId.Value)
            .OrderByDescending(m => m.Randevu.BaslangicTarihSaat)
            .Select(m => new MuayeneNotuOzetViewModel
            {
                Id = m.Id,
                RandevuId = m.RandevuId,
                EvcilHayvanId = pet.Id,
                EvcilHayvanAdi = pet.Ad,
                RandevuTarihi = m.Randevu.BaslangicTarihSaat,
                VeterinerAdSoyad = string.IsNullOrWhiteSpace(m.Randevu.Veteriner.Unvan)
                    ? m.Randevu.Veteriner.Ad + " " + m.Randevu.Veteriner.Soyad
                    : m.Randevu.Veteriner.Unvan + " " + m.Randevu.Veteriner.Ad + " " + m.Randevu.Veteriner.Soyad,
                HizmetAdi = m.Randevu.Hizmet.Ad,
                Tani = m.Tani,
                Tedavi = m.Tedavi,
                Recete = m.Recete,
                HekimNotu = m.HekimNotu,
                OlusturulmaTarihi = m.OlusturulmaTarihi
            })
            .ToListAsync();

        var model = new EvcilHayvanDetayViewModel
        {
            Id = pet.Id,
            Ad = pet.Ad,
            Tur = pet.Tur,
            Irk = pet.Irk,
            DogumTarihi = pet.DogumTarihi,
            KiloKg = pet.KiloKg,
            FotografYolu = pet.FotografYolu,
            Notlar = pet.Notlar,
            AktifMi = pet.AktifMi,
            OlusturulmaTarihi = pet.OlusturulmaTarihi,
            AsiKayitlari = asilar,
            MuayeneNotlari = muayeneNotlari
        };

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Fotograf(int id)
    {
        var ownerId = await GetCurrentOwnerIdAsync();
        if (!ownerId.HasValue)
        {
            return Forbid();
        }

        // Sahiplik kontrolü doğrudan veritabanı sorgusunda yapılır; olmayan ve başkasına ait kayıt aynı 404 yanıtını verir.
        var fotografAdi = await _dbContext.EvcilHayvanlar
            .AsNoTracking()
            .Where(e => e.Id == id && e.EvcilHayvanSahibiId == ownerId.Value)
            .Select(e => e.FotografYolu)
            .FirstOrDefaultAsync();

        if (string.IsNullOrWhiteSpace(fotografAdi))
        {
            return NotFound();
        }

        var fullPath = ResolveSafePhotoPath(fotografAdi);
        if (fullPath is null || !System.IO.File.Exists(fullPath))
        {
            return NotFound();
        }

        var mimeType = GorselDosyaYardimcisi.UzantiyaGoreMimeGetir(fotografAdi);
        if (mimeType is null)
        {
            return NotFound();
        }

        Response.Headers["X-Content-Type-Options"] = "nosniff";
        Response.Headers["Cache-Control"] = "private, max-age=300";

        return PhysicalFile(fullPath, mimeType);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var ownerId = await GetCurrentOwnerIdAsync();
        if (!ownerId.HasValue)
        {
            return Forbid();
        }

        return View(new EvcilHayvanFormViewModel
        {
            DogumTarihi = DateTime.Today,
            AktifMi = true
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(GorselDosyaYardimcisi.MaksimumIstekBoyutuBayt)]
    [RequestFormLimits(MultipartBodyLengthLimit = GorselDosyaYardimcisi.MaksimumIstekBoyutuBayt)]
    public async Task<IActionResult> Create(
        [Bind("Ad,Tur,Irk,DogumTarihi,KiloKg,Notlar,AktifMi,FotografDosyasi")] EvcilHayvanFormViewModel model)
    {
        var ownerId = await GetCurrentOwnerIdAsync();
        if (!ownerId.HasValue)
        {
            return Forbid();
        }

        var gorselSonuc = await ValidatePetFormAsync(model);
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        string? yeniFotografAdi = null;
        if (model.FotografDosyasi is not null && gorselSonuc is { GecerliMi: true, NormalizeUzanti: not null })
        {
            yeniFotografAdi = await SavePhotoOutsideWebRootAsync(model.FotografDosyasi, gorselSonuc.Value.NormalizeUzanti);
        }

        // Sahiplik sunucu tarafında yalnızca giriş yapmış Identity kullanıcısından atanır.
        var entity = new EvcilHayvan
        {
            EvcilHayvanSahibiId = ownerId.Value,
            Ad = model.Ad.Trim(),
            Tur = model.Tur.Trim(),
            Irk = model.Irk.Trim(),
            DogumTarihi = model.DogumTarihi.Date,
            KiloKg = model.KiloKg,
            FotografYolu = yeniFotografAdi,
            Notlar = string.IsNullOrWhiteSpace(model.Notlar) ? null : model.Notlar.Trim(),
            AktifMi = model.AktifMi
        };

        try
        {
            _dbContext.EvcilHayvanlar.Add(entity);
            await _dbContext.SaveChangesAsync();
        }
        catch
        {
            DeletePhotoIfExists(yeniFotografAdi);
            throw;
        }

        TempData["BasariMesaji"] = $"'{entity.Ad}' başarıyla eklendi.";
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

        var pet = await _dbContext.EvcilHayvanlar
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == id && e.EvcilHayvanSahibiId == ownerId.Value);

        if (pet is null)
        {
            return NotFound();
        }

        var model = new EvcilHayvanFormViewModel
        {
            Id = pet.Id,
            Ad = pet.Ad,
            Tur = pet.Tur,
            Irk = pet.Irk,
            DogumTarihi = pet.DogumTarihi,
            KiloKg = pet.KiloKg,
            Notlar = pet.Notlar,
            AktifMi = pet.AktifMi,
            MevcutFotografYolu = pet.FotografYolu
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(GorselDosyaYardimcisi.MaksimumIstekBoyutuBayt)]
    [RequestFormLimits(MultipartBodyLengthLimit = GorselDosyaYardimcisi.MaksimumIstekBoyutuBayt)]
    public async Task<IActionResult> Edit(
        int id,
        [Bind("Ad,Tur,Irk,DogumTarihi,KiloKg,Notlar,AktifMi,FotografDosyasi")] EvcilHayvanFormViewModel model)
    {
        var ownerId = await GetCurrentOwnerIdAsync();
        if (!ownerId.HasValue)
        {
            return Forbid();
        }

        var pet = await _dbContext.EvcilHayvanlar
            .FirstOrDefaultAsync(e => e.Id == id && e.EvcilHayvanSahibiId == ownerId.Value);

        if (pet is null)
        {
            return NotFound();
        }

        model.Id = pet.Id;
        model.MevcutFotografYolu = pet.FotografYolu;

        var gorselSonuc = await ValidatePetFormAsync(model);
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var eskiFotografAdi = pet.FotografYolu;
        string? yeniFotografAdi = null;

        if (model.FotografDosyasi is not null && gorselSonuc is { GecerliMi: true, NormalizeUzanti: not null })
        {
            yeniFotografAdi = await SavePhotoOutsideWebRootAsync(model.FotografDosyasi, gorselSonuc.Value.NormalizeUzanti);
            pet.FotografYolu = yeniFotografAdi;
        }

        pet.Ad = model.Ad.Trim();
        pet.Tur = model.Tur.Trim();
        pet.Irk = model.Irk.Trim();
        pet.DogumTarihi = model.DogumTarihi.Date;
        pet.KiloKg = model.KiloKg;
        pet.Notlar = string.IsNullOrWhiteSpace(model.Notlar) ? null : model.Notlar.Trim();
        pet.AktifMi = model.AktifMi;

        try
        {
            await _dbContext.SaveChangesAsync();
        }
        catch
        {
            // Veritabanı kaydı başarısız olursa yeni dosya temizlenir; eski fotoğraf korunur.
            DeletePhotoIfExists(yeniFotografAdi);
            throw;
        }

        // Eski fotoğraf yalnızca veritabanı güncellemesi başarıyla tamamlandıktan sonra silinir.
        if (yeniFotografAdi is not null)
        {
            DeletePhotoIfExists(eskiFotografAdi);
        }

        TempData["BasariMesaji"] = $"'{pet.Ad}' bilgileri başarıyla güncellendi.";
        return RedirectToAction(nameof(Details), new { id = pet.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var ownerId = await GetCurrentOwnerIdAsync();
        if (!ownerId.HasValue)
        {
            return Forbid();
        }

        var pet = await _dbContext.EvcilHayvanlar
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == id && e.EvcilHayvanSahibiId == ownerId.Value);

        if (pet is null)
        {
            return NotFound();
        }

        var asiSayisi = await _dbContext.AsiKayitlari.CountAsync(a => a.EvcilHayvanId == pet.Id);
        var randevuSayisi = await _dbContext.Randevular.CountAsync(r => r.EvcilHayvanId == pet.Id);

        ViewData["AsiSayisi"] = asiSayisi;
        ViewData["RandevuSayisi"] = randevuSayisi;

        return View(new EvcilHayvanListeItemViewModel
        {
            Id = pet.Id,
            Ad = pet.Ad,
            Tur = pet.Tur,
            Irk = pet.Irk,
            DogumTarihi = pet.DogumTarihi,
            KiloKg = pet.KiloKg,
            FotografYolu = pet.FotografYolu,
            AktifMi = pet.AktifMi,
            AsiSayisi = asiSayisi,
            MuayeneNotuSayisi = randevuSayisi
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

        var pet = await _dbContext.EvcilHayvanlar
            .FirstOrDefaultAsync(e => e.Id == id && e.EvcilHayvanSahibiId == ownerId.Value);

        if (pet is null)
        {
            return NotFound();
        }

        // DeleteBehavior.Restrict: Bağlı aşı veya randevu kayıtları varken silmeye izin verme.
        var hasAsi = await _dbContext.AsiKayitlari.AnyAsync(a => a.EvcilHayvanId == pet.Id);
        var hasRandevu = await _dbContext.Randevular.AnyAsync(r => r.EvcilHayvanId == pet.Id);
        if (hasAsi || hasRandevu)
        {
            TempData["HataMesaji"] =
                "Bu evcil hayvana ait aşı veya randevu kayıtları bulunduğu için silinemez. " +
                "Önce bağlı aşı kayıtlarını silebilir veya hayvanı pasif duruma alabilirsiniz.";
            return RedirectToAction(nameof(Delete), new { id = pet.Id });
        }

        var eskiFoto = pet.FotografYolu;
        var ad = pet.Ad;

        try
        {
            _dbContext.EvcilHayvanlar.Remove(pet);
            await _dbContext.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            TempData["HataMesaji"] =
                "Bu evcil hayvana ait ilişkili kayıtlar bulunduğu için silme işlemi gerçekleştirilemedi. " +
                "Lütfen bağlı kayıtları kontrol edip tekrar deneyin.";
            return RedirectToAction(nameof(Delete), new { id = pet.Id });
        }

        DeletePhotoIfExists(eskiFoto);

        TempData["BasariMesaji"] = $"'{ad}' kaydı başarıyla silindi.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<GorselDogrulamaSonucu?> ValidatePetFormAsync(EvcilHayvanFormViewModel model)
    {
        if (model.DogumTarihi.Date > DateTime.Today)
        {
            ModelState.AddModelError(nameof(model.DogumTarihi), "Doğum tarihi bugünden ileri bir tarih olamaz.");
        }

        if (model.FotografDosyasi is null)
        {
            return null;
        }

        var sonuc = await GorselDosyaYardimcisi.DogrulaAsync(model.FotografDosyasi, HttpContext.RequestAborted);
        if (!sonuc.GecerliMi)
        {
            ModelState.AddModelError(nameof(model.FotografDosyasi), sonuc.HataMesaji ?? "Geçersiz görsel dosyası.");
        }

        return sonuc;
    }

    private string GetPhotoStorageDirectory()
        => Path.GetFullPath(Path.Combine(_environment.ContentRootPath, "App_Data", "uploads", "evcil-hayvanlar"));

    private string? ResolveSafePhotoPath(string? storedFileName)
    {
        if (string.IsNullOrWhiteSpace(storedFileName))
        {
            return null;
        }

        // Yalnızca düz dosya adına izin ver (dizin ayracı / path traversal engeli).
        var safeFileName = Path.GetFileName(storedFileName);
        if (!string.Equals(safeFileName, storedFileName, StringComparison.Ordinal))
        {
            return null;
        }

        var baseDir = GetPhotoStorageDirectory();
        var fullPath = Path.GetFullPath(Path.Combine(baseDir, safeFileName));
        if (!fullPath.StartsWith(baseDir + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return fullPath;
    }

    private async Task<string> SavePhotoOutsideWebRootAsync(IFormFile file, string normalizedExtension)
    {
        var baseDir = GetPhotoStorageDirectory();
        Directory.CreateDirectory(baseDir);

        var fileName = $"{Guid.NewGuid():N}{normalizedExtension}";
        var fullPath = Path.Combine(baseDir, fileName);

        await using var stream = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        await file.CopyToAsync(stream, HttpContext.RequestAborted);

        return fileName;
    }

    private void DeletePhotoIfExists(string? storedFileName)
    {
        var fullPath = ResolveSafePhotoPath(storedFileName);
        if (fullPath is not null && System.IO.File.Exists(fullPath))
        {
            System.IO.File.Delete(fullPath);
        }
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
