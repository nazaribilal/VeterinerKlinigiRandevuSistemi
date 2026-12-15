using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigiRandevuSistemi.Models.Dtos.Api;
using VeterinerKlinigiRandevuSistemi.Models.Identity;
using VeterinerKlinigiRandevuSistemi.Models.ViewModels.Randevu;
using VeterinerKlinigiRandevuSistemi.Services;

namespace VeterinerKlinigiRandevuSistemi.Controllers.Api;

[ApiController]
[Produces("application/json")]
public abstract class ApiControllerBase : ControllerBase
{
    protected string? KullaniciIdGetir() => User.FindFirstValue(ClaimTypes.NameIdentifier);

    protected RandevuErisimKapsami? ErisimKapsaminiBelirle()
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

    protected ObjectResult HataYanitiOlustur(int durumKodu, string hataKodu, string mesaj)
    {
        return StatusCode(durumKodu, new ApiHataYanitiDto
        {
            DurumKodu = durumKodu,
            HataKodu = hataKodu,
            Mesaj = mesaj
        });
    }

    protected ObjectResult ServisHatasiniDon(ServisSonucu sonuc)
    {
        var durumKodu = sonuc.HataKodu switch
        {
            ServisHataKodu.Dogrulama => StatusCodes.Status400BadRequest,
            ServisHataKodu.Yetkisiz => StatusCodes.Status403Forbidden,
            ServisHataKodu.Bulunamadi => StatusCodes.Status404NotFound,
            ServisHataKodu.Cakisma => StatusCodes.Status409Conflict,
            ServisHataKodu.GecersizDurumGecisi => StatusCodes.Status409Conflict,
            ServisHataKodu.GeciciHata => StatusCodes.Status503ServiceUnavailable,
            _ => StatusCodes.Status500InternalServerError
        };

        return HataYanitiOlustur(durumKodu, sonuc.HataKodu.ToString(), sonuc.Mesaj);
    }

    protected static RandevuApiDto RandevuDtoDonustur(RandevuOzetDto r)
    {
        return new RandevuApiDto
        {
            Id = r.Id,
            EvcilHayvanId = r.EvcilHayvanId,
            EvcilHayvanAd = r.EvcilHayvanAd,
            EvcilHayvanTur = r.EvcilHayvanTur,
            SahipAdSoyad = r.SahipAdSoyad,
            SahipTelefon = r.SahipTelefon,
            KlinikId = r.KlinikId,
            KlinikAd = r.KlinikAd,
            HizmetId = r.HizmetId,
            HizmetAd = r.HizmetAd,
            VeterinerId = r.VeterinerId,
            VeterinerAdSoyad = r.VeterinerAdSoyad,
            BaslangicTarihSaat = r.BaslangicTarihSaat,
            BitisTarihSaat = r.BitisTarihSaat,
            SureDakika = r.SureDakika,
            Ucret = r.Ucret,
            Durum = r.Durum,
            DurumAdi = RandevuDurumYardimcisi.Etiket(r.Durum),
            Aciklama = r.Aciklama,
            DurumNotu = r.DurumNotu,
            OlusturulmaTarihi = r.OlusturulmaTarihi,
            GuncellenmeTarihi = r.GuncellenmeTarihi,
            MuayeneNotuId = r.MuayeneNotuId
        };
    }

    protected static string GunAdiGetir(DayOfWeek gun) => gun switch
    {
        DayOfWeek.Monday => "Pazartesi",
        DayOfWeek.Tuesday => "Salı",
        DayOfWeek.Wednesday => "Çarşamba",
        DayOfWeek.Thursday => "Perşembe",
        DayOfWeek.Friday => "Cuma",
        DayOfWeek.Saturday => "Cumartesi",
        DayOfWeek.Sunday => "Pazar",
        _ => gun.ToString()
    };
}
