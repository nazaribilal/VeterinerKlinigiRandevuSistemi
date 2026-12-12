using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiRandevuSistemi.Data;
using VeterinerKlinigiRandevuSistemi.Models.ViewModels.EvcilHayvan;
using VeterinerKlinigiRandevuSistemi.Models.ViewModels.MuayeneNotu;
using VeterinerKlinigiRandevuSistemi.Security;

namespace VeterinerKlinigiRandevuSistemi.Controllers;

[Authorize]
public class MuayeneNotuController : Controller
{
    private readonly ApplicationDbContext _dbContext;

    public MuayeneNotuController(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    [Authorize(Policy = YetkiPolitikalari.SadeceUye)]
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
            // Sahiplik filtresi doğrudan veritabanı sorgusunda; olmayan ve başkasına ait ID aynı 404 yanıtını verir.
            var seciliHayvan = await _dbContext.EvcilHayvanlar
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.Id == evcilHayvanId.Value && e.EvcilHayvanSahibiId == ownerId.Value);

            if (seciliHayvan is null)
            {
                return NotFound();
            }

            seciliHayvanAdi = seciliHayvan.Ad;
        }

        var query = _dbContext.MuayeneNotlari
            .AsNoTracking()
            .Where(m => m.Randevu.EvcilHayvan.EvcilHayvanSahibiId == ownerId.Value);

        if (evcilHayvanId.HasValue)
        {
            query = query.Where(m => m.Randevu.EvcilHayvanId == evcilHayvanId.Value);
        }

        var notlar = await query
            .OrderByDescending(m => m.Randevu.BaslangicTarihSaat)
            .Select(m => new MuayeneNotuOzetViewModel
            {
                Id = m.Id,
                RandevuId = m.RandevuId,
                EvcilHayvanId = m.Randevu.EvcilHayvanId,
                EvcilHayvanAdi = m.Randevu.EvcilHayvan.Ad,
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

        var secenekler = await _dbContext.EvcilHayvanlar
            .AsNoTracking()
            .Where(e => e.EvcilHayvanSahibiId == ownerId.Value)
            .OrderBy(e => e.Ad)
            .Select(e => new SelectListItem
            {
                Value = e.Id.ToString(),
                Text = $"{e.Ad} ({e.Tur})",
                Selected = evcilHayvanId.HasValue && e.Id == evcilHayvanId.Value
            })
            .ToListAsync();

        var model = new MuayeneNotuListeViewModel
        {
            SeciliEvcilHayvanId = evcilHayvanId,
            SeciliEvcilHayvanAdi = seciliHayvanAdi,
            EvcilHayvanSecenekleri = secenekler,
            Notlar = notlar
        };

        return View(model);
    }

    [HttpGet]
    [Authorize(Policy = YetkiPolitikalari.SadeceUye)]
    public async Task<IActionResult> Details(int id)
    {
        var ownerId = await GetCurrentOwnerIdAsync();
        if (!ownerId.HasValue)
        {
            return Forbid();
        }

        // Sahiplik filtresi doğrudan veritabanı sorgusunda; olmayan ve başkasına ait ID aynı 404 yanıtını verir.
        var kayit = await _dbContext.MuayeneNotlari
            .AsNoTracking()
            .Include(m => m.Randevu)
                .ThenInclude(r => r.EvcilHayvan)
            .Include(m => m.Randevu)
                .ThenInclude(r => r.Veteriner)
            .Include(m => m.Randevu)
                .ThenInclude(r => r.Hizmet)
            .FirstOrDefaultAsync(m => m.Id == id && m.Randevu.EvcilHayvan.EvcilHayvanSahibiId == ownerId.Value);

        if (kayit is null)
        {
            return NotFound();
        }

        var model = new MuayeneNotuOzetViewModel
        {
            Id = kayit.Id,
            RandevuId = kayit.RandevuId,
            EvcilHayvanId = kayit.Randevu.EvcilHayvanId,
            EvcilHayvanAdi = kayit.Randevu.EvcilHayvan.Ad,
            RandevuTarihi = kayit.Randevu.BaslangicTarihSaat,
            VeterinerAdSoyad = kayit.Randevu.Veteriner.AdSoyad,
            HizmetAdi = kayit.Randevu.Hizmet.Ad,
            Tani = kayit.Tani,
            Tedavi = kayit.Tedavi,
            Recete = kayit.Recete,
            HekimNotu = kayit.HekimNotu,
            OlusturulmaTarihi = kayit.OlusturulmaTarihi
        };

        return View(model);
    }

    // Muayene notu oluşturma ve düzenleme yetkisi yalnızca Veteriner ve Admin rollerine aittir.
    // Üye kullanıcılar bu uçlara erişmeye çalıştığında HTTP 403 / AccessDenied ile engellenir.
    [HttpGet]
    [Authorize(Policy = YetkiPolitikalari.VeterinerVeyaAdmin)]
    public IActionResult Create()
    {
        TempData["BilgiMesaji"] = "Muayene notu oluşturma ekranı, randevu ve veteriner paneli aşamasında etkinleştirilecektir.";
        return RedirectToAction("Veteriner", "Panel");
    }

    [HttpPost, ActionName("Create")]
    [Authorize(Policy = YetkiPolitikalari.VeterinerVeyaAdmin)]
    [ValidateAntiForgeryToken]
    public IActionResult CreatePost()
    {
        TempData["BilgiMesaji"] = "Muayene notu oluşturma ekranı, randevu ve veteriner paneli aşamasında etkinleştirilecektir.";
        return RedirectToAction("Veteriner", "Panel");
    }

    [HttpGet]
    [Authorize(Policy = YetkiPolitikalari.VeterinerVeyaAdmin)]
    public IActionResult Edit(int id)
    {
        TempData["BilgiMesaji"] = "Muayene notu düzenleme ekranı, randevu ve veteriner paneli aşamasında etkinleştirilecektir.";
        return RedirectToAction("Veteriner", "Panel");
    }

    [HttpPost, ActionName("Edit")]
    [Authorize(Policy = YetkiPolitikalari.VeterinerVeyaAdmin)]
    [ValidateAntiForgeryToken]
    public IActionResult EditPost(int id)
    {
        TempData["BilgiMesaji"] = "Muayene notu düzenleme ekranı, randevu ve veteriner paneli aşamasında etkinleştirilecektir.";
        return RedirectToAction("Veteriner", "Panel");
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
