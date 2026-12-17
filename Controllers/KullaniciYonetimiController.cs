using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiRandevuSistemi.Data;
using VeterinerKlinigiRandevuSistemi.Models.Entities;
using VeterinerKlinigiRandevuSistemi.Models.Identity;
using VeterinerKlinigiRandevuSistemi.Models.ViewModels.Yonetim;
using VeterinerKlinigiRandevuSistemi.Security;
using VeterinerKlinigiRandevuSistemi.Services;

namespace VeterinerKlinigiRandevuSistemi.Controllers;

[Authorize(Policy = YetkiPolitikalari.SadeceAdmin)]
public class KullaniciYonetimiController : Controller
{
    private const string BuyukHarfler = "ABCDEFGHJKLMNPQRSTUVWXYZ";
    private const string KucukHarfler = "abcdefghijkmnopqrstuvwxyz";
    private const string Rakamlar = "23456789";

    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ApplicationDbContext _dbContext;
    private readonly IMcpTokenServisi _mcpTokenServisi;

    public KullaniciYonetimiController(
        UserManager<ApplicationUser> userManager,
        ApplicationDbContext dbContext,
        IMcpTokenServisi mcpTokenServisi)
    {
        _userManager = userManager;
        _dbContext = dbContext;
        _mcpTokenServisi = mcpTokenServisi;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? rol = null)
    {
        if (TempData.ContainsKey("YeniHesapGeciciSifre"))
        {
            Response.Headers["Cache-Control"] = "no-store";
            Response.Headers["Pragma"] = "no-cache";
        }

        var mevcutAdminId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var kullanicilar = await _dbContext.Users
            .AsNoTracking()
            .OrderByDescending(u => u.OlusturulmaTarihi)
            .Select(u => new
            {
                u.Id,
                u.Ad,
                u.Soyad,
                Email = u.Email ?? u.UserName ?? string.Empty,
                u.LockoutEnd,
                u.OlusturulmaTarihi,
                EvcilHayvanSahibiId = u.EvcilHayvanSahibi != null ? (int?)u.EvcilHayvanSahibi.Id : null,
                VeterinerId = u.Veteriner != null ? (int?)u.Veteriner.Id : null
            })
            .ToListAsync();

        var kullaniciRolleri = await (
            from ur in _dbContext.UserRoles.AsNoTracking()
            join r in _dbContext.Roles.AsNoTracking() on ur.RoleId equals r.Id
            select new { ur.UserId, Rol = r.Name ?? string.Empty }
        ).ToListAsync();

        var rolSozlugu = kullaniciRolleri
            .GroupBy(x => x.UserId)
            .ToDictionary(g => g.Key, g => g.Select(x => x.Rol).OrderBy(x => x).ToList());

        var simdiUtc = DateTimeOffset.UtcNow;
        var tumListe = kullanicilar.Select(u =>
        {
            var roller = rolSozlugu.GetValueOrDefault(u.Id) ?? [];
            var aktifMi = !(u.LockoutEnd.HasValue && u.LockoutEnd.Value > simdiUtc);
            return new KullaniciListeItemViewModel
            {
                Id = u.Id,
                AdSoyad = $"{u.Ad} {u.Soyad}".Trim(),
                Eposta = u.Email,
                Roller = roller,
                AktifMi = aktifMi,
                KendiHesabiMi = string.Equals(u.Id, mevcutAdminId, StringComparison.Ordinal),
                EvcilHayvanSahibiId = u.EvcilHayvanSahibiId,
                VeterinerId = u.VeterinerId,
                OlusturulmaTarihi = u.OlusturulmaTarihi
            };
        }).ToList();

        var seciliRol = RoluNormalizeEt(rol);
        var filtrelenmis = string.IsNullOrEmpty(seciliRol)
            ? tumListe
            : tumListe.Where(x => x.Roller.Contains(seciliRol)).ToList();

        return View(new KullaniciListeViewModel
        {
            SeciliRol = seciliRol,
            ToplamSayi = tumListe.Count,
            AdminSayisi = tumListe.Count(x => x.Roller.Contains(Roller.Admin)),
            VeterinerSayisi = tumListe.Count(x => x.Roller.Contains(Roller.Veteriner)),
            UyeSayisi = tumListe.Count(x => x.Roller.Contains(Roller.Uye)),
            Kullanicilar = filtrelenmis
        });
    }

    [HttpGet]
    public async Task<IActionResult> Details(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return NotFound();
        }

        if (TempData.ContainsKey("YeniHesapGeciciSifre"))
        {
            Response.Headers["Cache-Control"] = "no-store";
            Response.Headers["Pragma"] = "no-cache";
        }

        var user = await _userManager.FindByIdAsync(id);
        if (user is null)
        {
            return NotFound();
        }

        var mevcutAdminId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var roller = (await _userManager.GetRolesAsync(user)).OrderBy(r => r).ToList();
        var aktifMi = !await _userManager.IsLockedOutAsync(user);
        var aktifAdminSayisi = await AktifAdminSayisiniGetirAsync();
        var sonAktifAdminMi = roller.Contains(Roller.Admin) && aktifMi && aktifAdminSayisi <= 1;

        var sahipBilgi = await _dbContext.EvcilHayvanSahipleri
            .AsNoTracking()
            .Where(s => s.KullaniciId == user.Id)
            .Select(s => new { s.Id, HayvanSayisi = s.EvcilHayvanlar.Count })
            .FirstOrDefaultAsync();

        var vetBilgi = await _dbContext.Veterinerler
            .AsNoTracking()
            .Where(v => v.KullaniciId == user.Id)
            .Select(v => new { v.Id, KlinikAdi = v.Klinik.Ad, RandevuSayisi = v.Randevular.Count })
            .FirstOrDefaultAsync();

        var anaRol = roller.Contains(Roller.Admin)
            ? Roller.Admin
            : roller.Contains(Roller.Veteriner)
                ? Roller.Veteriner
                : roller.Contains(Roller.Uye)
                    ? Roller.Uye
                    : string.Empty;

        var rolSecenekleri = Roller.TumRoller
            .Select(r => new SelectListItem
            {
                Value = r,
                Text = Roller.GorunenAd(r),
                Selected = string.Equals(r, anaRol, StringComparison.Ordinal)
            })
            .ToList();

        return View(new KullaniciDetayViewModel
        {
            Id = user.Id,
            Ad = user.Ad,
            Soyad = user.Soyad,
            AdSoyad = user.AdSoyad,
            Eposta = user.Email ?? user.UserName ?? string.Empty,
            Roller = roller,
            MevcutAnaRol = anaRol,
            AktifMi = aktifMi,
            KendiHesabiMi = string.Equals(user.Id, mevcutAdminId, StringComparison.Ordinal),
            SonAktifAdminMi = sonAktifAdminMi,
            EvcilHayvanSahibiId = sahipBilgi?.Id,
            EvcilHayvanSayisi = sahipBilgi?.HayvanSayisi ?? 0,
            VeterinerId = vetBilgi?.Id,
            VeterinerKlinikAdi = vetBilgi?.KlinikAdi,
            VeterinerRandevuSayisi = vetBilgi?.RandevuSayisi ?? 0,
            OlusturulmaTarihi = user.OlusturulmaTarihi,
            RolSecenekleri = rolSecenekleri
        });
    }

    [HttpGet]
    public IActionResult UyeOlustur()
    {
        return View(new AdminUyeOlusturViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UyeOlustur(
        [Bind("Ad,Soyad,Eposta,Telefon,Adres,OtomatikSifreOlustur,Sifre")] AdminUyeOlusturViewModel model)
    {
        if (!model.OtomatikSifreOlustur && string.IsNullOrWhiteSpace(model.Sifre))
        {
            ModelState.AddModelError(nameof(model.Sifre), "Otomatik şifre seçeneği kapalıyken başlangıç şifresi girmelisiniz.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var ad = model.Ad.Trim();
        var soyad = model.Soyad.Trim();
        var eposta = model.Eposta.Trim();
        var telefon = string.IsNullOrWhiteSpace(model.Telefon) ? string.Empty : model.Telefon.Trim();
        var adres = string.IsNullOrWhiteSpace(model.Adres) ? null : model.Adres.Trim();

        if (await _userManager.FindByEmailAsync(eposta) is not null)
        {
            ModelState.AddModelError(nameof(model.Eposta), $"'{eposta}' e-posta adresiyle zaten bir kullanıcı hesabı kayıtlı.");
            return View(model);
        }

        var normalizedEmail = eposta.ToLowerInvariant();
        var mevcutSahip = await _dbContext.EvcilHayvanSahipleri
            .FirstOrDefaultAsync(s => s.Eposta.ToLower() == normalizedEmail);

        if (mevcutSahip is not null && !string.IsNullOrEmpty(mevcutSahip.KullaniciId))
        {
            ModelState.AddModelError(nameof(model.Eposta), "Bu e-posta adresi başka bir kullanıcı hesabıyla ilişkilendirilmiş.");
            return View(model);
        }

        var baslangicSifresi = model.OtomatikSifreOlustur
            ? GuvenliBaslangicSifresiOlustur()
            : model.Sifre!;

        await using var transaction = await _dbContext.Database.BeginTransactionAsync();
        try
        {
            var user = new ApplicationUser
            {
                UserName = eposta,
                Email = eposta,
                EmailConfirmed = true,
                Ad = ad,
                Soyad = soyad
            };

            var createResult = await _userManager.CreateAsync(user, baslangicSifresi);
            if (!createResult.Succeeded)
            {
                await transaction.RollbackAsync();
                foreach (var error in createResult.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }

                return View(model);
            }

            // Üye rolü sunucu tarafında sabit atanır.
            var roleResult = await _userManager.AddToRoleAsync(user, Roller.Uye);
            if (!roleResult.Succeeded)
            {
                await transaction.RollbackAsync();
                foreach (var error in roleResult.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }

                return View(model);
            }

            if (mevcutSahip is not null)
            {
                mevcutSahip.KullaniciId = user.Id;
                mevcutSahip.Ad = ad;
                mevcutSahip.Soyad = soyad;
                if (!string.IsNullOrWhiteSpace(telefon))
                {
                    mevcutSahip.Telefon = telefon;
                }
                if (!string.IsNullOrWhiteSpace(adres))
                {
                    mevcutSahip.Adres = adres;
                }
            }
            else
            {
                _dbContext.EvcilHayvanSahipleri.Add(new EvcilHayvanSahibi
                {
                    KullaniciId = user.Id,
                    Ad = ad,
                    Soyad = soyad,
                    Eposta = eposta,
                    Telefon = telefon,
                    Adres = adres
                });
            }

            await _dbContext.SaveChangesAsync();
            await transaction.CommitAsync();

            TekSeferlikBilgiAyarla(
                $"{ad} {soyad}",
                eposta,
                Roller.GorunenAd(Roller.Uye),
                baslangicSifresi,
                "Yeni Üye hesabı ve sahiplik profili oluşturuldu.");

            return RedirectToAction(nameof(Details), new { id = user.Id });
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync();
            ModelState.AddModelError(string.Empty, "Üye kaydı oluşturulurken veritabanı hatası oluştu. Lütfen bilgileri kontrol edip tekrar deneyin.");
            return View(model);
        }
    }

    [HttpGet]
    public async Task<IActionResult> VeterinerOlustur()
    {
        var model = new AdminVeterinerOlusturViewModel();
        await VeterinerSecenekleriniDoldurAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> VeterinerOlustur(
        [Bind("KlinikId,Ad,Soyad,Unvan,Eposta,Telefon,LisansNo,AktifMi,UzmanlikIdleri,OtomatikSifreOlustur,Sifre")] AdminVeterinerOlusturViewModel model)
    {
        if (!model.OtomatikSifreOlustur && string.IsNullOrWhiteSpace(model.Sifre))
        {
            ModelState.AddModelError(nameof(model.Sifre), "Otomatik şifre seçeneği kapalıyken başlangıç şifresi girmelisiniz.");
        }

        var eposta = model.Eposta?.Trim() ?? string.Empty;
        var lisansNo = string.IsNullOrWhiteSpace(model.LisansNo) ? null : model.LisansNo.Trim();
        var seciliUzmanliklar = (model.UzmanlikIdleri ?? []).Where(x => x > 0).Distinct().ToList();

        if (!await _dbContext.Klinikler.AsNoTracking().AnyAsync(k => k.Id == model.KlinikId && k.AktifMi))
        {
            ModelState.AddModelError(nameof(model.KlinikId), "Seçilen klinik bulunamadı veya aktif değil.");
        }

        if (!string.IsNullOrEmpty(eposta))
        {
            if (await _userManager.FindByEmailAsync(eposta) is not null)
            {
                ModelState.AddModelError(nameof(model.Eposta), $"'{eposta}' e-posta adresiyle zaten bir kullanıcı hesabı kayıtlı.");
            }

            var normalizedEmail = eposta.ToLowerInvariant();
            if (await _dbContext.Veterinerler.AsNoTracking().AnyAsync(v => v.Eposta.ToLower() == normalizedEmail))
            {
                ModelState.AddModelError(nameof(model.Eposta), $"'{eposta}' e-posta adresiyle zaten bir veteriner kaydı mevcut.");
            }
        }

        if (!string.IsNullOrEmpty(lisansNo))
        {
            var normalizedLisans = lisansNo.ToLowerInvariant();
            if (await _dbContext.Veterinerler.AsNoTracking().AnyAsync(v => v.LisansNo != null && v.LisansNo.ToLower() == normalizedLisans))
            {
                ModelState.AddModelError(nameof(model.LisansNo), "Bu lisans numarası başka bir veteriner hekimde kayıtlı.");
            }
        }

        if (seciliUzmanliklar.Count > 0)
        {
            var gecerliSayi = await _dbContext.Uzmanliklar
                .AsNoTracking()
                .CountAsync(u => seciliUzmanliklar.Contains(u.Id));
            if (gecerliSayi != seciliUzmanliklar.Count)
            {
                ModelState.AddModelError(nameof(model.UzmanlikIdleri), "Seçilen uzmanlık alanlarından biri geçersiz.");
            }
        }

        if (!ModelState.IsValid)
        {
            await VeterinerSecenekleriniDoldurAsync(model);
            return View(model);
        }

        var ad = model.Ad.Trim();
        var soyad = model.Soyad.Trim();
        var unvan = string.IsNullOrWhiteSpace(model.Unvan) ? null : model.Unvan.Trim();
        var telefon = model.Telefon.Trim();
        var baslangicSifresi = model.OtomatikSifreOlustur
            ? GuvenliBaslangicSifresiOlustur()
            : model.Sifre!;

        await using var transaction = await _dbContext.Database.BeginTransactionAsync();
        try
        {
            var user = new ApplicationUser
            {
                UserName = eposta,
                Email = eposta,
                EmailConfirmed = true,
                Ad = ad,
                Soyad = soyad
            };

            var createResult = await _userManager.CreateAsync(user, baslangicSifresi);
            if (!createResult.Succeeded)
            {
                await transaction.RollbackAsync();
                foreach (var error in createResult.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }

                await VeterinerSecenekleriniDoldurAsync(model);
                return View(model);
            }

            // Veteriner rolü sunucu tarafında sabit atanır.
            var roleResult = await _userManager.AddToRoleAsync(user, Roller.Veteriner);
            if (!roleResult.Succeeded)
            {
                await transaction.RollbackAsync();
                foreach (var error in roleResult.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }

                await VeterinerSecenekleriniDoldurAsync(model);
                return View(model);
            }

            // Veteriner tablosuyla Identity kullanıcısı arasında KullaniciId ilişkisi atomik kurulur.
            var veteriner = new Veteriner
            {
                KlinikId = model.KlinikId,
                KullaniciId = user.Id,
                Ad = ad,
                Soyad = soyad,
                Unvan = unvan,
                Telefon = telefon,
                Eposta = eposta,
                LisansNo = lisansNo,
                AktifMi = model.AktifMi
            };

            _dbContext.Veterinerler.Add(veteriner);
            await _dbContext.SaveChangesAsync();

            foreach (var uzmanlikId in seciliUzmanliklar)
            {
                _dbContext.VeterinerUzmanliklar.Add(new VeterinerUzmanlik
                {
                    VeterinerId = veteriner.Id,
                    UzmanlikId = uzmanlikId
                });
            }

            if (seciliUzmanliklar.Count > 0)
            {
                await _dbContext.SaveChangesAsync();
            }

            await transaction.CommitAsync();

            TekSeferlikBilgiAyarla(
                veteriner.AdSoyad,
                eposta,
                Roller.GorunenAd(Roller.Veteriner),
                baslangicSifresi,
                "Yeni Veteriner hesabı ve hekim profili başarıyla oluşturuldu.");

            return RedirectToAction(nameof(Details), new { id = user.Id });
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync();
            ModelState.AddModelError(string.Empty, "Veteriner hesabı oluşturulurken veritabanı hatası oluştu. Hiçbir yarım kayıt bırakılmadı; lütfen bilgileri kontrol edip tekrar deneyin.");
            await VeterinerSecenekleriniDoldurAsync(model);
            return View(model);
        }
    }

    [HttpGet]
    public IActionResult AdminOlustur()
    {
        return View(new AdminHesapOlusturViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AdminOlustur(
        [Bind("Ad,Soyad,Eposta,OtomatikSifreOlustur,Sifre")] AdminHesapOlusturViewModel model)
    {
        if (!model.OtomatikSifreOlustur && string.IsNullOrWhiteSpace(model.Sifre))
        {
            ModelState.AddModelError(nameof(model.Sifre), "Otomatik şifre seçeneği kapalıyken başlangıç şifresi girmelisiniz.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var ad = model.Ad.Trim();
        var soyad = model.Soyad.Trim();
        var eposta = model.Eposta.Trim();

        if (await _userManager.FindByEmailAsync(eposta) is not null)
        {
            ModelState.AddModelError(nameof(model.Eposta), $"'{eposta}' e-posta adresiyle zaten bir kullanıcı hesabı kayıtlı.");
            return View(model);
        }

        var baslangicSifresi = model.OtomatikSifreOlustur
            ? GuvenliBaslangicSifresiOlustur()
            : model.Sifre!;

        await using var transaction = await _dbContext.Database.BeginTransactionAsync();
        try
        {
            var user = new ApplicationUser
            {
                UserName = eposta,
                Email = eposta,
                EmailConfirmed = true,
                Ad = ad,
                Soyad = soyad
            };

            var createResult = await _userManager.CreateAsync(user, baslangicSifresi);
            if (!createResult.Succeeded)
            {
                await transaction.RollbackAsync();
                foreach (var error in createResult.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }

                return View(model);
            }

            var roleResult = await _userManager.AddToRoleAsync(user, Roller.Admin);
            if (!roleResult.Succeeded)
            {
                await transaction.RollbackAsync();
                foreach (var error in roleResult.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }

                return View(model);
            }

            await transaction.CommitAsync();

            TekSeferlikBilgiAyarla(
                $"{ad} {soyad}",
                eposta,
                Roller.GorunenAd(Roller.Admin),
                baslangicSifresi,
                "Yeni Admin hesabı oluşturuldu.");

            return RedirectToAction(nameof(Details), new { id = user.Id });
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync();
            ModelState.AddModelError(string.Empty, "Admin hesabı oluşturulurken veritabanı hatası oluştu.");
            return View(model);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RolDegistir(string id, string yeniRol)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return NotFound();
        }

        var hedefRol = RoluNormalizeEt(yeniRol);
        if (string.IsNullOrEmpty(hedefRol))
        {
            TempData["HataMesaji"] = "Geçersiz rol seçimi.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var user = await _userManager.FindByIdAsync(id);
        if (user is null)
        {
            return NotFound();
        }

        var mevcutAdminId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var mevcutRoller = await _userManager.GetRolesAsync(user);
        var adminRolunde = mevcutRoller.Contains(Roller.Admin);

        if (adminRolunde && !string.Equals(hedefRol, Roller.Admin, StringComparison.Ordinal))
        {
            if (string.Equals(user.Id, mevcutAdminId, StringComparison.Ordinal))
            {
                TempData["HataMesaji"] = "Kendi Admin yetkinizi kaldıramazsınız.";
                return RedirectToAction(nameof(Details), new { id });
            }

            var toplamAdminSayisi = (await _userManager.GetUsersInRoleAsync(Roller.Admin)).Count;
            var aktifMi = !await _userManager.IsLockedOutAsync(user);
            var aktifAdminSayisi = await AktifAdminSayisiniGetirAsync();
            if (toplamAdminSayisi <= 1 || (aktifMi && aktifAdminSayisi <= 1))
            {
                TempData["HataMesaji"] = "Sistemdeki son aktif Admin hesabının Admin rolü kaldırılamaz.";
                return RedirectToAction(nameof(Details), new { id });
            }
        }

        if (mevcutRoller.Count == 1 && string.Equals(mevcutRoller[0], hedefRol, StringComparison.Ordinal))
        {
            TempData["BilgiMesaji"] = "Kullanıcı zaten seçilen rolde.";
            return RedirectToAction(nameof(Details), new { id });
        }

        await using var transaction = await _dbContext.Database.BeginTransactionAsync();
        try
        {
            if (mevcutRoller.Count > 0)
            {
                var removeResult = await _userManager.RemoveFromRolesAsync(user, mevcutRoller);
                if (!removeResult.Succeeded)
                {
                    await transaction.RollbackAsync();
                    TempData["HataMesaji"] = string.Join(" ", removeResult.Errors.Select(e => e.Description));
                    return RedirectToAction(nameof(Details), new { id });
                }
            }

            var addResult = await _userManager.AddToRoleAsync(user, hedefRol);
            if (!addResult.Succeeded)
            {
                await transaction.RollbackAsync();
                TempData["HataMesaji"] = string.Join(" ", addResult.Errors.Select(e => e.Description));
                return RedirectToAction(nameof(Details), new { id });
            }

            // Üye rolüne geçildiyse sahiplik profili bağlantısını garanti et.
            if (string.Equals(hedefRol, Roller.Uye, StringComparison.Ordinal))
            {
                var sahipVarMi = await _dbContext.EvcilHayvanSahipleri.AnyAsync(s => s.KullaniciId == user.Id);
                if (!sahipVarMi)
                {
                    var normalizedEmail = (user.Email ?? string.Empty).ToLowerInvariant();
                    var eslesenSahip = await _dbContext.EvcilHayvanSahipleri
                        .FirstOrDefaultAsync(s => s.Eposta.ToLower() == normalizedEmail && s.KullaniciId == null);

                    if (eslesenSahip is not null)
                    {
                        eslesenSahip.KullaniciId = user.Id;
                    }
                    else
                    {
                        _dbContext.EvcilHayvanSahipleri.Add(new EvcilHayvanSahibi
                        {
                            KullaniciId = user.Id,
                            Ad = user.Ad,
                            Soyad = user.Soyad,
                            Eposta = user.Email ?? user.UserName ?? string.Empty,
                            Telefon = string.Empty
                        });
                    }

                    await _dbContext.SaveChangesAsync();
                }
            }
            else if (string.Equals(hedefRol, Roller.Veteriner, StringComparison.Ordinal))
            {
                var vetVarMi = await _dbContext.Veterinerler.AnyAsync(v => v.KullaniciId == user.Id);
                if (!vetVarMi && !string.IsNullOrWhiteSpace(user.Email))
                {
                    var normalizedEmail = user.Email.ToLowerInvariant();
                    var eslesenVet = await _dbContext.Veterinerler
                        .FirstOrDefaultAsync(v => v.Eposta.ToLower() == normalizedEmail && v.KullaniciId == null);
                    if (eslesenVet is not null)
                    {
                        eslesenVet.KullaniciId = user.Id;
                        await _dbContext.SaveChangesAsync();
                    }
                }
            }

            await _userManager.UpdateSecurityStampAsync(user);
            await transaction.CommitAsync();

            TempData["BasariMesaji"] = $"Kullanıcının rolü '{Roller.GorunenAd(hedefRol)}' olarak güncellendi.";
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync();
            TempData["HataMesaji"] = "Rol güncellenirken veritabanı hatası oluştu.";
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DurumDegistir(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return NotFound();
        }

        var user = await _userManager.FindByIdAsync(id);
        if (user is null)
        {
            return NotFound();
        }

        var mevcutAdminId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var kilitliMi = await _userManager.IsLockedOutAsync(user);

        if (!kilitliMi)
        {
            // Pasifleştirme / kilitleme güvenlik kontrolleri
            if (string.Equals(user.Id, mevcutAdminId, StringComparison.Ordinal))
            {
                TempData["HataMesaji"] = "Kendi Admin hesabınızı pasifleştiremezsiniz.";
                return RedirectToAction(nameof(Details), new { id });
            }

            if (await _userManager.IsInRoleAsync(user, Roller.Admin))
            {
                var toplamAdminSayisi = (await _userManager.GetUsersInRoleAsync(Roller.Admin)).Count;
                var aktifAdminSayisi = await AktifAdminSayisiniGetirAsync();
                if (toplamAdminSayisi <= 1 || aktifAdminSayisi <= 1)
                {
                    TempData["HataMesaji"] = "Sistemdeki son aktif Admin hesabı pasifleştirilemez.";
                    return RedirectToAction(nameof(Details), new { id });
                }
            }

            await _userManager.SetLockoutEnabledAsync(user, true);
            await _userManager.SetLockoutEndDateAsync(user, DateTimeOffset.MaxValue);
            await _userManager.UpdateSecurityStampAsync(user);
            await _mcpTokenServisi.TokenIptalEtAsync(user.Id);

            TempData["BasariMesaji"] = "Kullanıcı hesabı pasifleştirildi ve aktif MCP erişim anahtarı iptal edildi.";
        }
        else
        {
            await _userManager.SetLockoutEndDateAsync(user, null);
            await _userManager.ResetAccessFailedCountAsync(user);
            TempData["BasariMesaji"] = "Kullanıcı hesabı yeniden aktifleştirildi.";
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> GeciciSifreOlustur(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return NotFound();
        }

        var user = await _userManager.FindByIdAsync(id);
        if (user is null)
        {
            return NotFound();
        }

        var mevcutAdminId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.Equals(user.Id, mevcutAdminId, StringComparison.Ordinal))
        {
            TempData["BilgiMesaji"] = "Kendi şifrenizi 'Şifre Değiştir' ekranından güncelleyebilirsiniz.";
            return RedirectToAction("ChangePassword", "Account");
        }

        var yeniGeciciSifre = GuvenliBaslangicSifresiOlustur();
        var resetToken = await _userManager.GeneratePasswordResetTokenAsync(user);
        var resetResult = await _userManager.ResetPasswordAsync(user, resetToken, yeniGeciciSifre);
        if (!resetResult.Succeeded)
        {
            TempData["HataMesaji"] = string.Join(" ", resetResult.Errors.Select(e => e.Description));
            return RedirectToAction(nameof(Details), new { id });
        }

        await _userManager.UpdateSecurityStampAsync(user);
        await _mcpTokenServisi.TokenIptalEtAsync(user.Id);

        var roller = await _userManager.GetRolesAsync(user);
        var rolMetni = roller.Count > 0 ? string.Join(", ", roller.Select(Roller.GorunenAd)) : "Rol Yok";

        TekSeferlikBilgiAyarla(
            user.AdSoyad,
            user.Email ?? user.UserName ?? string.Empty,
            rolMetni,
            yeniGeciciSifre,
            "Kullanıcı için yeni geçici şifre oluşturuldu.");

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return NotFound();
        }

        var user = await _userManager.FindByIdAsync(id);
        if (user is null)
        {
            return NotFound();
        }

        var mevcutAdminId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.Equals(user.Id, mevcutAdminId, StringComparison.Ordinal))
        {
            TempData["HataMesaji"] = "Kendi Admin hesabınızı silemezsiniz.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var adminMi = await _userManager.IsInRoleAsync(user, Roller.Admin);
        if (adminMi)
        {
            var toplamAdminSayisi = (await _userManager.GetUsersInRoleAsync(Roller.Admin)).Count;
            var aktifMi = !await _userManager.IsLockedOutAsync(user);
            var aktifAdminSayisi = await AktifAdminSayisiniGetirAsync();

            if (toplamAdminSayisi <= 1 || (aktifMi && aktifAdminSayisi <= 1))
            {
                TempData["HataMesaji"] = "Sistemdeki son Admin hesabı silinemez.";
                return RedirectToAction(nameof(Details), new { id });
            }
        }

        var bagliVeterinerVarMi = await _dbContext.Veterinerler.AnyAsync(v => v.KullaniciId == user.Id);
        if (bagliVeterinerVarMi)
        {
            TempData["HataMesaji"] = "Bu kullanıcı bir veteriner hekim kaydına bağlı olduğu için silinemez. Klinik geçmişini korumak için hesabı pasifleştirebilirsiniz.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var bagliSahip = await _dbContext.EvcilHayvanSahipleri
            .Include(s => s.EvcilHayvanlar)
            .FirstOrDefaultAsync(s => s.KullaniciId == user.Id);

        if (bagliSahip is not null && bagliSahip.EvcilHayvanlar.Count > 0)
        {
            TempData["HataMesaji"] = "Bu üyeye ait kayıtlı evcil hayvanlar bulunduğu için hesap silinemez. Hasta geçmişini korumak için hesabı pasifleştirebilirsiniz.";
            return RedirectToAction(nameof(Details), new { id });
        }

        await using var transaction = await _dbContext.Database.BeginTransactionAsync();
        try
        {
            if (bagliSahip is not null)
            {
                _dbContext.EvcilHayvanSahipleri.Remove(bagliSahip);
                await _dbContext.SaveChangesAsync();
            }

            var kullaniciTokenlari = await _dbContext.UserTokens
                .Where(t => t.UserId == user.Id)
                .ToListAsync();
            if (kullaniciTokenlari.Count > 0)
            {
                _dbContext.UserTokens.RemoveRange(kullaniciTokenlari);
                await _dbContext.SaveChangesAsync();
            }

            var deleteResult = await _userManager.DeleteAsync(user);
            if (!deleteResult.Succeeded)
            {
                await transaction.RollbackAsync();
                TempData["HataMesaji"] = string.Join(" ", deleteResult.Errors.Select(e => e.Description));
                return RedirectToAction(nameof(Details), new { id });
            }

            await transaction.CommitAsync();
            TempData["BasariMesaji"] = "Kullanıcı hesabı güvenli şekilde silindi.";
            return RedirectToAction(nameof(Index));
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync();
            TempData["HataMesaji"] = "İlişkili kayıtlar nedeniyle kullanıcı silinemedi. Hesabı pasifleştirme seçeneğini kullanabilirsiniz.";
            return RedirectToAction(nameof(Details), new { id });
        }
    }

    private async Task<int> AktifAdminSayisiniGetirAsync()
    {
        var adminler = await _userManager.GetUsersInRoleAsync(Roller.Admin);
        var simdiUtc = DateTimeOffset.UtcNow;
        return adminler.Count(u => !(u.LockoutEnd.HasValue && u.LockoutEnd.Value > simdiUtc));
    }

    private async Task VeterinerSecenekleriniDoldurAsync(AdminVeterinerOlusturViewModel model)
    {
        model.KlinikSecenekleri = await _dbContext.Klinikler
            .AsNoTracking()
            .Where(k => k.AktifMi)
            .OrderBy(k => k.Ad)
            .Select(k => new SelectListItem
            {
                Value = k.Id.ToString(),
                Text = k.Ad,
                Selected = k.Id == model.KlinikId
            })
            .ToListAsync();

        var seciliSet = (model.UzmanlikIdleri ?? []).ToHashSet();
        model.UzmanlikSecenekleri = await _dbContext.Uzmanliklar
            .AsNoTracking()
            .OrderBy(u => u.Ad)
            .Select(u => new SelectListItem
            {
                Value = u.Id.ToString(),
                Text = u.Ad,
                Selected = seciliSet.Contains(u.Id)
            })
            .ToListAsync();
    }

    private void TekSeferlikBilgiAyarla(
        string adSoyad,
        string eposta,
        string rol,
        string geciciSifre,
        string basariMesaji)
    {
        TempData["BasariMesaji"] = basariMesaji;
        TempData["YeniHesapAdSoyad"] = adSoyad;
        TempData["YeniHesapEposta"] = eposta;
        TempData["YeniHesapRol"] = rol;
        TempData["YeniHesapGeciciSifre"] = geciciSifre;
    }

    private static string? RoluNormalizeEt(string? rol)
    {
        if (string.IsNullOrWhiteSpace(rol))
        {
            return null;
        }

        var temiz = rol.Trim();
        return Roller.TumRoller.FirstOrDefault(r => string.Equals(r, temiz, StringComparison.OrdinalIgnoreCase));
    }

    private static string GuvenliBaslangicSifresiOlustur()
    {
        const string tumKarakterler = BuyukHarfler + KucukHarfler + Rakamlar;
        var karakterler = new char[12];

        karakterler[0] = BuyukHarfler[RandomNumberGenerator.GetInt32(BuyukHarfler.Length)];
        karakterler[1] = BuyukHarfler[RandomNumberGenerator.GetInt32(BuyukHarfler.Length)];
        karakterler[2] = KucukHarfler[RandomNumberGenerator.GetInt32(KucukHarfler.Length)];
        karakterler[3] = KucukHarfler[RandomNumberGenerator.GetInt32(KucukHarfler.Length)];
        karakterler[4] = Rakamlar[RandomNumberGenerator.GetInt32(Rakamlar.Length)];
        karakterler[5] = Rakamlar[RandomNumberGenerator.GetInt32(Rakamlar.Length)];

        for (var i = 6; i < karakterler.Length; i++)
        {
            karakterler[i] = tumKarakterler[RandomNumberGenerator.GetInt32(tumKarakterler.Length)];
        }

        // Fisher-Yates karıştırma (kriptografik rastgele)
        for (var i = karakterler.Length - 1; i > 0; i--)
        {
            var j = RandomNumberGenerator.GetInt32(i + 1);
            (karakterler[i], karakterler[j]) = (karakterler[j], karakterler[i]);
        }

        return new string(karakterler);
    }
}
