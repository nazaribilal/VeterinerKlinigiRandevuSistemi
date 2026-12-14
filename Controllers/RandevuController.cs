using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiRandevuSistemi.Data;
using VeterinerKlinigiRandevuSistemi.Models.Enums;
using VeterinerKlinigiRandevuSistemi.Models.Identity;
using VeterinerKlinigiRandevuSistemi.Models.ViewModels.Randevu;
using VeterinerKlinigiRandevuSistemi.Security;
using VeterinerKlinigiRandevuSistemi.Services;

namespace VeterinerKlinigiRandevuSistemi.Controllers;

[Authorize]
public class RandevuController : Controller
{
    private readonly ApplicationDbContext _dbContext;
    private readonly IRandevuServisi _randevuServisi;

    public RandevuController(ApplicationDbContext dbContext, IRandevuServisi randevuServisi)
    {
        _dbContext = dbContext;
        _randevuServisi = randevuServisi;
    }

    [HttpGet]
    public async Task<IActionResult> Index(RandevuDurumu? durum = null, int? veterinerId = null, CancellationToken cancellationToken = default)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        var kapsam = ErisimKapsaminiBelirle();
        if (!kapsam.HasValue)
        {
            return Forbid();
        }

        var randevular = await _randevuServisi.RandevulariListeleAsync(
            userId,
            kapsam.Value,
            durum,
            kapsam.Value == RandevuErisimKapsami.Admin ? veterinerId : null,
            cancellationToken);

        var veterinerProfiliBagliMi = true;
        if (kapsam.Value == RandevuErisimKapsami.Veteriner)
        {
            veterinerProfiliBagliMi = await _dbContext.Veterinerler
                .AsNoTracking()
                .AnyAsync(v => v.KullaniciId == userId, cancellationToken);
        }

        IReadOnlyList<SelectListItem> veterinerSecenekleri = [];
        if (kapsam.Value == RandevuErisimKapsami.Admin)
        {
            var veterinerler = await _dbContext.Veterinerler
                .AsNoTracking()
                .Include(v => v.Klinik)
                .OrderBy(v => v.Ad)
                .ThenBy(v => v.Soyad)
                .ToListAsync(cancellationToken);

            var secenekler = new List<SelectListItem>
            {
                new("Tüm Veterinerler", string.Empty, !veterinerId.HasValue)
            };
            secenekler.AddRange(veterinerler.Select(v => new SelectListItem(
                $"{v.AdSoyad} ({v.Klinik.Ad})",
                v.Id.ToString(),
                veterinerId == v.Id)));
            veterinerSecenekleri = secenekler;
        }

        var model = new RandevuListeViewModel
        {
            Kapsam = kapsam.Value,
            VeterinerProfiliBagliMi = veterinerProfiliBagliMi,
            SeciliDurum = durum,
            SeciliVeterinerId = kapsam.Value == RandevuErisimKapsami.Admin ? veterinerId : null,
            Randevular = randevular,
            DurumSecenekleri = RandevuDurumYardimcisi.DurumSecenekleri(durum),
            VeterinerSecenekleri = veterinerSecenekleri
        };

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken = default)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        var kapsam = ErisimKapsaminiBelirle();
        if (!kapsam.HasValue)
        {
            return Forbid();
        }

        var randevu = await _randevuServisi.RandevuDetayGetirAsync(id, userId, kapsam.Value, cancellationToken);
        if (randevu is null)
        {
            return NotFound();
        }

        var model = new RandevuDetayViewModel
        {
            Randevu = randevu,
            Kapsam = kapsam.Value,
            IptalEdebilirMi = (kapsam.Value == RandevuErisimKapsami.Uye && randevu.Durum == RandevuDurumu.Bekliyor)
                              || (kapsam.Value == RandevuErisimKapsami.Admin
                                  && (randevu.Durum == RandevuDurumu.Bekliyor || randevu.Durum == RandevuDurumu.Onaylandi)),
            OnaylayabilirMi = (kapsam.Value is RandevuErisimKapsami.Veteriner or RandevuErisimKapsami.Admin)
                              && randevu.Durum == RandevuDurumu.Bekliyor,
            ReddedebilirMi = (kapsam.Value is RandevuErisimKapsami.Veteriner or RandevuErisimKapsami.Admin)
                             && randevu.Durum == RandevuDurumu.Bekliyor,
            TamamlayabilirMi = (kapsam.Value is RandevuErisimKapsami.Veteriner or RandevuErisimKapsami.Admin)
                               && randevu.Durum == RandevuDurumu.Onaylandi
        };

        return View(model);
    }

    [HttpGet]
    [Authorize(Policy = YetkiPolitikalari.SadeceUye)]
    public async Task<IActionResult> Create(
        int? klinikId = null,
        int? hizmetId = null,
        int? veterinerId = null,
        string? tarih = null,
        int? evcilHayvanId = null,
        CancellationToken cancellationToken = default)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        var model = new RandevuOlusturViewModel
        {
            EvcilHayvanId = evcilHayvanId,
            KlinikId = klinikId,
            HizmetId = hizmetId,
            VeterinerId = veterinerId,
            Tarih = string.IsNullOrWhiteSpace(tarih)
                ? DateTime.Today.AddDays(1).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                : tarih.Trim()
        };

        await RandevuOlusturSecenekleriniDoldurAsync(model, userId, cancellationToken);
        return View(model);
    }

    [HttpPost]
    [Authorize(Policy = YetkiPolitikalari.SadeceUye)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("EvcilHayvanId,KlinikId,HizmetId,VeterinerId,Tarih,Saat,Aciklama")] RandevuOlusturViewModel model,
        CancellationToken cancellationToken = default)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        DateOnly seciliTarih = default;
        TimeOnly seciliSaat = default;

        if (!string.IsNullOrWhiteSpace(model.Tarih)
            && !DateOnly.TryParseExact(model.Tarih.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out seciliTarih))
        {
            ModelState.AddModelError(nameof(model.Tarih), "Geçerli bir tarih seçiniz (YYYY-AA-GG).");
        }

        if (!string.IsNullOrWhiteSpace(model.Saat)
            && !TimeOnly.TryParseExact(model.Saat.Trim(), "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out seciliSaat))
        {
            ModelState.AddModelError(nameof(model.Saat), "Geçerli bir saat seçiniz (SS:DD).");
        }

        if (!ModelState.IsValid)
        {
            await RandevuOlusturSecenekleriniDoldurAsync(model, userId, cancellationToken);
            return View(model);
        }

        var istek = new RandevuOlusturIstegi
        {
            EvcilHayvanId = model.EvcilHayvanId!.Value,
            KlinikId = model.KlinikId,
            HizmetId = model.HizmetId!.Value,
            VeterinerId = model.VeterinerId!.Value,
            BaslangicTarihSaat = seciliTarih.ToDateTime(seciliSaat),
            Aciklama = model.Aciklama
        };

        var sonuc = await _randevuServisi.RandevuOlusturAsync(userId, istek, cancellationToken);
        if (!sonuc.BasariliMi)
        {
            ModelState.AddModelError(string.Empty, sonuc.Mesaj);
            await RandevuOlusturSecenekleriniDoldurAsync(model, userId, cancellationToken);
            return View(model);
        }

        TempData["BasariMesaji"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Details), new { id = sonuc.Veri!.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> IptalEt(int id, string? durumNotu = null, CancellationToken cancellationToken = default)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        var adminMi = User.IsInRole(Roller.Admin);
        var uyeMi = User.IsInRole(Roller.Uye);
        if (!adminMi && !uyeMi)
        {
            return Forbid();
        }

        var sonuc = await _randevuServisi.RandevuIptalEtAsync(id, userId, adminMi, durumNotu, cancellationToken);
        return DurumGecisiSonucuIsle(id, sonuc);
    }

    [HttpPost]
    [Authorize(Policy = YetkiPolitikalari.VeterinerVeyaAdmin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Onayla(int id, string? durumNotu = null, CancellationToken cancellationToken = default)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        var adminMi = User.IsInRole(Roller.Admin);
        var sonuc = await _randevuServisi.RandevuOnaylaAsync(id, userId, adminMi, durumNotu, cancellationToken);
        return DurumGecisiSonucuIsle(id, sonuc);
    }

    [HttpPost]
    [Authorize(Policy = YetkiPolitikalari.VeterinerVeyaAdmin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reddet(int id, string? durumNotu = null, CancellationToken cancellationToken = default)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        var adminMi = User.IsInRole(Roller.Admin);
        var sonuc = await _randevuServisi.RandevuReddetAsync(id, userId, adminMi, durumNotu, cancellationToken);
        return DurumGecisiSonucuIsle(id, sonuc);
    }

    [HttpPost]
    [Authorize(Policy = YetkiPolitikalari.VeterinerVeyaAdmin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Tamamla(int id, string? durumNotu = null, CancellationToken cancellationToken = default)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        var adminMi = User.IsInRole(Roller.Admin);
        var sonuc = await _randevuServisi.RandevuTamamlaAsync(id, userId, adminMi, durumNotu, cancellationToken);
        return DurumGecisiSonucuIsle(id, sonuc);
    }

    private IActionResult DurumGecisiSonucuIsle(int randevuId, ServisSonucu<RandevuOzetDto> sonuc)
    {
        if (sonuc.BasariliMi)
        {
            TempData["BasariMesaji"] = sonuc.Mesaj;
            return RedirectToAction(nameof(Details), new { id = randevuId });
        }

        if (sonuc.HataKodu == ServisHataKodu.Bulunamadi)
        {
            return NotFound();
        }

        if (sonuc.HataKodu == ServisHataKodu.Yetkisiz)
        {
            return Forbid();
        }

        TempData["HataMesaji"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Details), new { id = randevuId });
    }

    private RandevuErisimKapsami? ErisimKapsaminiBelirle()
    {
        if (User.IsInRole(Roller.Admin))
        {
            return RandevuErisimKapsami.Admin;
        }

        if (User.IsInRole(Roller.Veteriner))
        {
            return RandevuErisimKapsami.Veteriner;
        }

        if (User.IsInRole(Roller.Uye))
        {
            return RandevuErisimKapsami.Uye;
        }

        return null;
    }

    private async Task RandevuOlusturSecenekleriniDoldurAsync(
        RandevuOlusturViewModel model,
        string kullaniciId,
        CancellationToken cancellationToken)
    {
        model.EnErkenTarih = DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        var hayvanlar = await _dbContext.EvcilHayvanlar
            .AsNoTracking()
            .Where(e => e.AktifMi && e.EvcilHayvanSahibi.KullaniciId == kullaniciId)
            .OrderBy(e => e.Ad)
            .Select(e => new { e.Id, e.Ad, e.Tur, e.Irk })
            .ToListAsync(cancellationToken);

        model.EvcilHayvanSecenekleri = hayvanlar
            .Select(e => new SelectListItem($"{e.Ad} ({e.Tur} / {e.Irk})", e.Id.ToString(), model.EvcilHayvanId == e.Id))
            .ToList();

        var klinikler = await _dbContext.Klinikler
            .AsNoTracking()
            .Where(k => k.AktifMi)
            .OrderBy(k => k.Ad)
            .ToListAsync(cancellationToken);

        model.KlinikSecenekleri = klinikler
            .Select(k => new SelectListItem(
                $"{k.Ad} ({k.AcilisSaati:hh\\:mm} - {k.KapanisSaati:hh\\:mm})",
                k.Id.ToString(),
                model.KlinikId == k.Id))
            .ToList();

        var seciliKlinik = model.KlinikId.HasValue
            ? klinikler.FirstOrDefault(k => k.Id == model.KlinikId.Value)
            : null;

        if (seciliKlinik is null)
        {
            model.KlinikId = null;
            model.HizmetId = null;
            model.VeterinerId = null;
            return;
        }

        model.SeciliKlinikSaatBilgisi = $"{seciliKlinik.AcilisSaati:hh\\:mm} - {seciliKlinik.KapanisSaati:hh\\:mm}";

        var hizmetler = await _dbContext.Hizmetler
            .AsNoTracking()
            .Where(h => h.AktifMi && h.KlinikId == seciliKlinik.Id)
            .OrderBy(h => h.Ad)
            .ToListAsync(cancellationToken);

        model.HizmetSecenekleri = hizmetler
            .Select(h => new SelectListItem(
                $"{h.Ad} ({h.SureDakika} dk - {h.Ucret:N2} TL)",
                h.Id.ToString(),
                model.HizmetId == h.Id))
            .ToList();

        var seciliHizmet = model.HizmetId.HasValue
            ? hizmetler.FirstOrDefault(h => h.Id == model.HizmetId.Value)
            : null;

        if (seciliHizmet is null)
        {
            model.HizmetId = null;
            model.VeterinerId = null;
            return;
        }

        model.SeciliHizmetSureDakika = seciliHizmet.SureDakika;
        model.SeciliHizmetUcret = seciliHizmet.Ucret;

        var veterinerler = await _dbContext.VeterinerHizmetler
            .AsNoTracking()
            .Where(vh => vh.HizmetId == seciliHizmet.Id
                         && vh.Veteriner.AktifMi
                         && vh.Veteriner.KlinikId == seciliKlinik.Id)
            .Select(vh => new
            {
                vh.Veteriner.Id,
                vh.Veteriner.Unvan,
                vh.Veteriner.Ad,
                vh.Veteriner.Soyad
            })
            .OrderBy(v => v.Ad)
            .ThenBy(v => v.Soyad)
            .ToListAsync(cancellationToken);

        model.VeterinerSecenekleri = veterinerler
            .Select(v => new SelectListItem(
                string.IsNullOrWhiteSpace(v.Unvan) ? $"{v.Ad} {v.Soyad}" : $"{v.Unvan} {v.Ad} {v.Soyad}",
                v.Id.ToString(),
                model.VeterinerId == v.Id))
            .ToList();

        if (!model.VeterinerId.HasValue || !veterinerler.Any(v => v.Id == model.VeterinerId.Value))
        {
            model.VeterinerId = null;
            return;
        }

        if (string.IsNullOrWhiteSpace(model.Tarih)
            || !DateOnly.TryParseExact(model.Tarih.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var seciliTarih))
        {
            return;
        }

        var uygunSaatSonucu = await _randevuServisi.UygunSaatleriGetirAsync(
            seciliHizmet.Id,
            seciliTarih,
            model.VeterinerId.Value,
            cancellationToken);

        if (!uygunSaatSonucu.BasariliMi)
        {
            model.UygunSaatBilgiMesaji = uygunSaatSonucu.Mesaj;
            model.UygunSaatler = [];
            return;
        }

        model.UygunSaatler = uygunSaatSonucu.Veri ?? [];
        if (model.UygunSaatler.Count == 0)
        {
            model.UygunSaatBilgiMesaji = string.IsNullOrWhiteSpace(uygunSaatSonucu.Mesaj)
                ? "Seçilen tarih için uygun randevu saati bulunmamaktadır."
                : uygunSaatSonucu.Mesaj;
        }
    }
}
