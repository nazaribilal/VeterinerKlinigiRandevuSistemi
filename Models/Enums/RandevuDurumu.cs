using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigiRandevuSistemi.Models.Enums;

public enum RandevuDurumu
{
    [Display(Name = "Bekliyor")]
    Bekliyor = 1,

    [Display(Name = "Onaylandı")]
    Onaylandi = 2,

    [Display(Name = "Reddedildi")]
    Reddedildi = 3,

    [Display(Name = "İptal Edildi")]
    IptalEdildi = 4,

    [Display(Name = "Tamamlandı")]
    Tamamlandi = 5
}
