using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinerKlinigiRandevuSistemi.Models.ViewModels.EvcilHayvan;

namespace VeterinerKlinigiRandevuSistemi.Models.ViewModels.AsiKaydi;

public class AsiKaydiListeViewModel
{
    public int? SeciliEvcilHayvanId { get; set; }
    public string? SeciliEvcilHayvanAdi { get; set; }
    public IReadOnlyList<SelectListItem> EvcilHayvanSecenekleri { get; set; } = [];
    public IReadOnlyList<AsiKaydiOzetViewModel> Kayitlar { get; set; } = [];
}

public class AsiKaydiFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Evcil hayvan seçimi zorunludur.")]
    [Display(Name = "Evcil Hayvan")]
    public int EvcilHayvanId { get; set; }

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(120, ErrorMessage = "Aşı adı en fazla 120 karakter olabilir.")]
    [Display(Name = "Aşı Adı")]
    public string AsiAdi { get; set; } = string.Empty;

    [Required(ErrorMessage = "Yapıldığı tarih zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Yapıldığı Tarih")]
    public DateTime YapildigiTarih { get; set; } = DateTime.Today;

    [DataType(DataType.Date)]
    [Display(Name = "Sonraki Doz Tarihi")]
    public DateTime? SonrakiDozTarihi { get; set; }

    [StringLength(500, ErrorMessage = "Notlar en fazla 500 karakter olabilir.")]
    [Display(Name = "Notlar")]
    public string? Notlar { get; set; }

    public IReadOnlyList<SelectListItem> EvcilHayvanSecenekleri { get; set; } = [];
}

public class AsiKaydiDetayViewModel
{
    public int Id { get; set; }
    public int EvcilHayvanId { get; set; }
    public string EvcilHayvanAdi { get; set; } = string.Empty;
    public string EvcilHayvanTuru { get; set; } = string.Empty;
    public string AsiAdi { get; set; } = string.Empty;
    public DateTime YapildigiTarih { get; set; }
    public DateTime? SonrakiDozTarihi { get; set; }
    public string? Notlar { get; set; }
    public DateTime OlusturulmaTarihi { get; set; }
}
