using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiRandevuSistemi.Data;
using VeterinerKlinigiRandevuSistemi.Models;
using VeterinerKlinigiRandevuSistemi.Models.ViewModels.Yonetim;

namespace VeterinerKlinigiRandevuSistemi.Controllers;

[AllowAnonymous]
public class HomeController : Controller
{
    private readonly ApplicationDbContext _dbContext;

    public HomeController(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public IActionResult Index()
    {
        return View();
    }

    [HttpGet]
    public async Task<IActionResult> KlinikVeHizmetler()
    {
        var klinikler = await _dbContext.Klinikler
            .AsNoTracking()
            .Where(k => k.AktifMi)
            .OrderBy(k => k.Ad)
            .Select(k => new KlinikDetayViewModel
            {
                Id = k.Id,
                Ad = k.Ad,
                Adres = k.Adres,
                Telefon = k.Telefon,
                Eposta = k.Eposta,
                AcilisSaati = k.AcilisSaati,
                KapanisSaati = k.KapanisSaati,
                CalismaGunleri = k.CalismaGunleri,
                Aciklama = k.Aciklama,
                AktifMi = k.AktifMi,
                Hizmetler = k.Hizmetler
                    .Where(h => h.AktifMi)
                    .OrderBy(h => h.Ad)
                    .Select(h => new HizmetOzetItem
                    {
                        Id = h.Id,
                        Ad = h.Ad,
                        SureDakika = h.SureDakika,
                        Ucret = h.Ucret,
                        AktifMi = h.AktifMi
                    })
                    .ToList()
            })
            .ToListAsync();

        return View(klinikler);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
