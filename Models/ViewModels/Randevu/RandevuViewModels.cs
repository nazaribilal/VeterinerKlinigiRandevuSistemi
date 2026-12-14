using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinerKlinigiRandevuSistemi.Models.Enums;
using VeterinerKlinigiRandevuSistemi.Services;

namespace VeterinerKlinigiRandevuSistemi.Models.ViewModels.Randevu;

public static class RandevuDurumYardimcisi
{
    public static string Etiket(RandevuDurumu durum) => durum switch
    {
        RandevuDurumu.Bekliyor => "Bekliyor",
        RandevuDurumu.Onaylandi => "Onaylandı",
        RandevuDurumu.Reddedildi => "Reddedildi",
        RandevuDurumu.IptalEdildi => "İptal Edildi",
        RandevuDurumu.Tamamlandi => "Tamamlandı",
        _ => "Bilinmiyor"
    };

    public static string RozetSinifi(RandevuDurumu durum) => durum switch
    {
        RandevuDurumu.Bekliyor => "text-bg-warning",
        RandevuDurumu.Onaylandi => "text-bg-primary",
        RandevuDurumu.Reddedildi => "text-bg-danger",
        RandevuDurumu.IptalEdildi => "text-bg-secondary",
        RandevuDurumu.Tamamlandi => "text-bg-success",
        _ => "text-bg-light"
    };

    public static IReadOnlyList<SelectListItem> DurumSecenekleri(RandevuDurumu? seciliDurum) =>
    [
        new("Tüm Durumlar", string.Empty, !seciliDurum.HasValue),
        new("Bekliyor", ((int)RandevuDurumu.Bekliyor).ToString(), seciliDurum == RandevuDurumu.Bekliyor),
        new("Onaylandı", ((int)RandevuDurumu.Onaylandi).ToString(), seciliDurum == RandevuDurumu.Onaylandi),
        new("Reddedildi", ((int)RandevuDurumu.Reddedildi).ToString(), seciliDurum == RandevuDurumu.Reddedildi),
        new("İptal Edildi", ((int)RandevuDurumu.IptalEdildi).ToString(), seciliDurum == RandevuDurumu.IptalEdildi),
        new("Tamamlandı", ((int)RandevuDurumu.Tamamlandi).ToString(), seciliDurum == RandevuDurumu.Tamamlandi)
    ];
}

public class RandevuListeViewModel
{
    public RandevuErisimKapsami Kapsam { get; set; }
    public bool VeterinerProfiliBagliMi { get; set; } = true;
    public RandevuDurumu? SeciliDurum { get; set; }
    public int? SeciliVeterinerId { get; set; }
    public IReadOnlyList<RandevuOzetDto> Randevular { get; set; } = [];
    public IReadOnlyList<SelectListItem> DurumSecenekleri { get; set; } = [];
    public IReadOnlyList<SelectListItem> VeterinerSecenekleri { get; set; } = [];
}

public class RandevuDetayViewModel
{
    public RandevuOzetDto Randevu { get; set; } = null!;
    public RandevuErisimKapsami Kapsam { get; set; }
    public bool IptalEdebilirMi { get; set; }
    public bool OnaylayabilirMi { get; set; }
    public bool ReddedebilirMi { get; set; }
    public bool TamamlayabilirMi { get; set; }
}

public class RandevuOlusturViewModel
{
    [Required(ErrorMessage = "Evcil hayvan seçimi zorunludur.")]
    [Display(Name = "Evcil Hayvan")]
    public int? EvcilHayvanId { get; set; }

    [Required(ErrorMessage = "Klinik seçimi zorunludur.")]
    [Display(Name = "Klinik")]
    public int? KlinikId { get; set; }

    [Required(ErrorMessage = "Hizmet seçimi zorunludur.")]
    [Display(Name = "Hizmet")]
    public int? HizmetId { get; set; }

    [Required(ErrorMessage = "Veteriner hekim seçimi zorunludur.")]
    [Display(Name = "Veteriner Hekim")]
    public int? VeterinerId { get; set; }

    [Required(ErrorMessage = "Randevu tarihi zorunludur.")]
    [Display(Name = "Tarih")]
    public string? Tarih { get; set; }

    [Required(ErrorMessage = "Uygun bir randevu saati seçmelisiniz.")]
    [Display(Name = "Saat")]
    public string? Saat { get; set; }

    [StringLength(500, ErrorMessage = "Randevu açıklaması en fazla 500 karakter olabilir.")]
    [Display(Name = "Randevu Notu / Şikayet")]
    public string? Aciklama { get; set; }

    // Sunucu tarafından doldurulan görünüm alanları (POST sırasında bind edilmez)
    public string? SeciliKlinikSaatBilgisi { get; set; }
    public int? SeciliHizmetSureDakika { get; set; }
    public decimal? SeciliHizmetUcret { get; set; }
    public string? UygunSaatBilgiMesaji { get; set; }
    public string EnErkenTarih { get; set; } = DateTime.Today.ToString("yyyy-MM-dd");

    public IReadOnlyList<SelectListItem> EvcilHayvanSecenekleri { get; set; } = [];
    public IReadOnlyList<SelectListItem> KlinikSecenekleri { get; set; } = [];
    public IReadOnlyList<SelectListItem> HizmetSecenekleri { get; set; } = [];
    public IReadOnlyList<SelectListItem> VeterinerSecenekleri { get; set; } = [];
    public IReadOnlyList<UygunSaatDilimiDto> UygunSaatler { get; set; } = [];
}
