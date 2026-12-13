using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace VeterinerKlinigiRandevuSistemi.Models.ViewModels.Yonetim;

public class HizmetListeViewModel
{
    public int? SeciliKlinikId { get; set; }
    public IReadOnlyList<SelectListItem> KlinikSecenekleri { get; set; } = [];
    public IReadOnlyList<HizmetListeItemViewModel> Hizmetler { get; set; } = [];
}

public class HizmetListeItemViewModel
{
    public int Id { get; set; }
    public int KlinikId { get; set; }
    public string KlinikAdi { get; set; } = string.Empty;
    public string Ad { get; set; } = string.Empty;
    public int SureDakika { get; set; }
    public decimal Ucret { get; set; }
    public bool AktifMi { get; set; }
    public int VeterinerSayisi { get; set; }
    public int RandevuSayisi { get; set; }
}

public class HizmetFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik seçimi zorunludur.")]
    [Display(Name = "Klinik")]
    public int KlinikId { get; set; }

    [Required(ErrorMessage = "Hizmet adı zorunludur.")]
    [StringLength(120, ErrorMessage = "Hizmet adı en fazla 120 karakter olabilir.")]
    [Display(Name = "Hizmet Adı")]
    public string Ad { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Açıklama en fazla 500 karakter olabilir.")]
    [Display(Name = "Açıklama")]
    public string? Aciklama { get; set; }

    [Required(ErrorMessage = "Hizmet süresi zorunludur.")]
    [Range(5, 480, ErrorMessage = "Hizmet süresi 5 ile 480 dakika arasında olmalıdır.")]
    [Display(Name = "Süre (Dakika)")]
    public int SureDakika { get; set; } = 30;

    [Required(ErrorMessage = "Hizmet ücreti zorunludur.")]
    [Range(0, 1000000, ErrorMessage = "Hizmet ücreti 0 ile 1.000.000 TL arasında olmalıdır.")]
    [Display(Name = "Ücret (TL)")]
    public decimal Ucret { get; set; }

    [Display(Name = "Aktif mi?")]
    public bool AktifMi { get; set; } = true;

    public IReadOnlyList<SelectListItem> KlinikSecenekleri { get; set; } = [];
}

public class HizmetDetayViewModel
{
    public int Id { get; set; }
    public int KlinikId { get; set; }
    public string KlinikAdi { get; set; } = string.Empty;
    public string Ad { get; set; } = string.Empty;
    public string? Aciklama { get; set; }
    public int SureDakika { get; set; }
    public decimal Ucret { get; set; }
    public bool AktifMi { get; set; }
    public int RandevuSayisi { get; set; }

    public IReadOnlyList<VeterinerOzetItem> AtanmisVeterinerler { get; set; } = [];
    public IReadOnlyList<SelectListItem> EklenebilirVeterinerler { get; set; } = [];
}

public class VeterinerListeViewModel
{
    public int? SeciliKlinikId { get; set; }
    public IReadOnlyList<SelectListItem> KlinikSecenekleri { get; set; } = [];
    public IReadOnlyList<VeterinerListeItemViewModel> Veterinerler { get; set; } = [];
}

public class VeterinerListeItemViewModel
{
    public int Id { get; set; }
    public int KlinikId { get; set; }
    public string KlinikAdi { get; set; } = string.Empty;
    public string AdSoyad { get; set; } = string.Empty;
    public string Telefon { get; set; } = string.Empty;
    public string Eposta { get; set; } = string.Empty;
    public string? LisansNo { get; set; }
    public bool AktifMi { get; set; }
    public bool KullaniciBagliMi { get; set; }
    public int UzmanlikSayisi { get; set; }
    public int HizmetSayisi { get; set; }
    public int CalismaSaatiSayisi { get; set; }
    public int RandevuSayisi { get; set; }
}

public class VeterinerFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik seçimi zorunludur.")]
    [Display(Name = "Klinik")]
    public int KlinikId { get; set; }

    [Required(ErrorMessage = "Ad zorunludur.")]
    [StringLength(80, ErrorMessage = "Ad en fazla 80 karakter olabilir.")]
    [Display(Name = "Ad")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Soyad zorunludur.")]
    [StringLength(80, ErrorMessage = "Soyad en fazla 80 karakter olabilir.")]
    [Display(Name = "Soyad")]
    public string Soyad { get; set; } = string.Empty;

    [StringLength(60, ErrorMessage = "Ünvan en fazla 60 karakter olabilir.")]
    [Display(Name = "Ünvan")]
    public string? Unvan { get; set; }

    [Required(ErrorMessage = "Telefon numarası zorunludur.")]
    [StringLength(20, ErrorMessage = "Telefon numarası en fazla 20 karakter olabilir.")]
    [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
    [Display(Name = "Telefon")]
    public string Telefon { get; set; } = string.Empty;

    [Required(ErrorMessage = "E-posta adresi zorunludur.")]
    [StringLength(150, ErrorMessage = "E-posta adresi en fazla 150 karakter olabilir.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [Display(Name = "E-posta")]
    public string Eposta { get; set; } = string.Empty;

    [StringLength(50, ErrorMessage = "Lisans numarası en fazla 50 karakter olabilir.")]
    [Display(Name = "Lisans / Diploma No")]
    public string? LisansNo { get; set; }

    [Display(Name = "Aktif mi?")]
    public bool AktifMi { get; set; } = true;

    // Yalnızca salt-okunur bilgi amaçlı; POST sırasında KullaniciId kesinlikle bağlanmaz/değiştirilmez.
    public bool KullaniciBagliMi { get; set; }
    public string? BagliKullaniciEposta { get; set; }

    public IReadOnlyList<SelectListItem> KlinikSecenekleri { get; set; } = [];
}

public class VeterinerDetayViewModel
{
    public int Id { get; set; }
    public int KlinikId { get; set; }
    public string KlinikAdi { get; set; } = string.Empty;
    public string AdSoyad { get; set; } = string.Empty;
    public string Telefon { get; set; } = string.Empty;
    public string Eposta { get; set; } = string.Empty;
    public string? LisansNo { get; set; }
    public bool AktifMi { get; set; }
    public bool KullaniciBagliMi { get; set; }
    public string? BagliKullaniciEposta { get; set; }
    public DateTime OlusturulmaTarihi { get; set; }
    public int CalismaSaatiSayisi { get; set; }
    public int RandevuSayisi { get; set; }

    public IReadOnlyList<UzmanlikListeItemViewModel> AtanmisUzmanliklar { get; set; } = [];
    public IReadOnlyList<SelectListItem> EklenebilirUzmanliklar { get; set; } = [];

    public IReadOnlyList<HizmetOzetItem> AtanmisHizmetler { get; set; } = [];
    public IReadOnlyList<SelectListItem> EklenebilirHizmetler { get; set; } = [];
}
