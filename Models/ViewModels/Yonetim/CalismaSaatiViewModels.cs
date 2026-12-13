using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace VeterinerKlinigiRandevuSistemi.Models.ViewModels.Yonetim;

public static class GunYardimcisi
{
    public static readonly DayOfWeek[] HaftaSirasi =
    [
        DayOfWeek.Monday,
        DayOfWeek.Tuesday,
        DayOfWeek.Wednesday,
        DayOfWeek.Thursday,
        DayOfWeek.Friday,
        DayOfWeek.Saturday,
        DayOfWeek.Sunday
    ];

    public static string TurkceAd(DayOfWeek gun) => gun switch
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

    public static int SiraNo(DayOfWeek gun) => gun == DayOfWeek.Sunday ? 7 : (int)gun;

    public static IReadOnlyList<SelectListItem> GunSecenekleri(DayOfWeek? secili = null)
        => HaftaSirasi.Select(g => new SelectListItem
        {
            Value = ((int)g).ToString(),
            Text = TurkceAd(g),
            Selected = secili.HasValue && secili.Value == g
        }).ToList();
}

public class CalismaSaatiListeViewModel
{
    public bool AdminMi { get; set; }
    public int? SeciliVeterinerId { get; set; }
    public string? SeciliVeterinerAdi { get; set; }
    public IReadOnlyList<SelectListItem> VeterinerSecenekleri { get; set; } = [];
    public IReadOnlyList<CalismaSaatiListeItemViewModel> Kayitlar { get; set; } = [];
}

public class CalismaSaatiListeItemViewModel
{
    public int Id { get; set; }
    public int VeterinerId { get; set; }
    public string VeterinerAdSoyad { get; set; } = string.Empty;
    public string KlinikAdi { get; set; } = string.Empty;
    public DayOfWeek Gun { get; set; }
    public string GunAdi => GunYardimcisi.TurkceAd(Gun);
    public TimeSpan BaslangicSaati { get; set; }
    public TimeSpan BitisSaati { get; set; }
    public bool AktifMi { get; set; }
}

public class CalismaSaatiFormViewModel
{
    public int Id { get; set; }
    public bool AdminMi { get; set; }

    [Display(Name = "Veteriner Hekim")]
    public int VeterinerId { get; set; }

    public string? VeterinerAdSoyad { get; set; }
    public string? KlinikSaatBilgisi { get; set; }

    [Required(ErrorMessage = "Çalışma günü zorunludur.")]
    [Display(Name = "Gün")]
    public DayOfWeek Gun { get; set; } = DayOfWeek.Monday;

    [Required(ErrorMessage = "Başlangıç saati zorunludur.")]
    [Display(Name = "Başlangıç Saati")]
    public TimeSpan BaslangicSaati { get; set; } = new TimeSpan(9, 0, 0);

    [Required(ErrorMessage = "Bitiş saati zorunludur.")]
    [Display(Name = "Bitiş Saati")]
    public TimeSpan BitisSaati { get; set; } = new TimeSpan(17, 0, 0);

    [Display(Name = "Aktif mi?")]
    public bool AktifMi { get; set; } = true;

    public IReadOnlyList<SelectListItem> VeterinerSecenekleri { get; set; } = [];
    public IReadOnlyList<SelectListItem> GunSecenekleri { get; set; } = [];
}
