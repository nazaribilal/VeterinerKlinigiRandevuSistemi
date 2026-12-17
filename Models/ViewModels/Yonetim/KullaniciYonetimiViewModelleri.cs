using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace VeterinerKlinigiRandevuSistemi.Models.ViewModels.Yonetim;

public class KullaniciListeItemViewModel
{
    public string Id { get; set; } = string.Empty;
    public string AdSoyad { get; set; } = string.Empty;
    public string Eposta { get; set; } = string.Empty;
    public IReadOnlyList<string> Roller { get; set; } = [];
    public bool AktifMi { get; set; }
    public bool KendiHesabiMi { get; set; }
    public int? EvcilHayvanSahibiId { get; set; }
    public int? VeterinerId { get; set; }
    public DateTime OlusturulmaTarihi { get; set; }
}

public class KullaniciListeViewModel
{
    public string? SeciliRol { get; set; }
    public int ToplamSayi { get; set; }
    public int AdminSayisi { get; set; }
    public int VeterinerSayisi { get; set; }
    public int UyeSayisi { get; set; }
    public IReadOnlyList<KullaniciListeItemViewModel> Kullanicilar { get; set; } = [];
}

public class KullaniciDetayViewModel
{
    public string Id { get; set; } = string.Empty;
    public string Ad { get; set; } = string.Empty;
    public string Soyad { get; set; } = string.Empty;
    public string AdSoyad { get; set; } = string.Empty;
    public string Eposta { get; set; } = string.Empty;
    public IReadOnlyList<string> Roller { get; set; } = [];
    public string MevcutAnaRol { get; set; } = string.Empty;
    public bool AktifMi { get; set; }
    public bool KendiHesabiMi { get; set; }
    public bool SonAktifAdminMi { get; set; }
    public int? EvcilHayvanSahibiId { get; set; }
    public int EvcilHayvanSayisi { get; set; }
    public int? VeterinerId { get; set; }
    public string? VeterinerKlinikAdi { get; set; }
    public int VeterinerRandevuSayisi { get; set; }
    public DateTime OlusturulmaTarihi { get; set; }
    public IReadOnlyList<SelectListItem> RolSecenekleri { get; set; } = [];
}

public class AdminUyeOlusturViewModel
{
    [Required(ErrorMessage = "Ad alanı zorunludur.")]
    [StringLength(80, ErrorMessage = "Ad en fazla 80 karakter olabilir.")]
    [Display(Name = "Ad")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Soyad alanı zorunludur.")]
    [StringLength(80, ErrorMessage = "Soyad en fazla 80 karakter olabilir.")]
    [Display(Name = "Soyad")]
    public string Soyad { get; set; } = string.Empty;

    [Required(ErrorMessage = "E-posta adresi zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [StringLength(150, ErrorMessage = "E-posta adresi en fazla 150 karakter olabilir.")]
    [Display(Name = "E-posta")]
    public string Eposta { get; set; } = string.Empty;

    [StringLength(20, ErrorMessage = "Telefon numarası en fazla 20 karakter olabilir.")]
    [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
    [Display(Name = "Telefon (İsteğe bağlı)")]
    public string? Telefon { get; set; }

    [StringLength(300, ErrorMessage = "Adres en fazla 300 karakter olabilir.")]
    [Display(Name = "Adres (İsteğe bağlı)")]
    public string? Adres { get; set; }

    [Display(Name = "Güvenli başlangıç şifresini sistem otomatik oluştursun")]
    public bool OtomatikSifreOlustur { get; set; } = true;

    [DataType(DataType.Password)]
    [Display(Name = "Başlangıç Şifresi")]
    public string? Sifre { get; set; }
}

public class AdminVeterinerOlusturViewModel
{
    [Required(ErrorMessage = "Klinik seçimi zorunludur.")]
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir klinik seçiniz.")]
    [Display(Name = "Klinik")]
    public int KlinikId { get; set; }

    [Required(ErrorMessage = "Ad alanı zorunludur.")]
    [StringLength(80, ErrorMessage = "Ad en fazla 80 karakter olabilir.")]
    [Display(Name = "Ad")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Soyad alanı zorunludur.")]
    [StringLength(80, ErrorMessage = "Soyad en fazla 80 karakter olabilir.")]
    [Display(Name = "Soyad")]
    public string Soyad { get; set; } = string.Empty;

    [StringLength(60, ErrorMessage = "Ünvan en fazla 60 karakter olabilir.")]
    [Display(Name = "Ünvan")]
    public string? Unvan { get; set; }

    [Required(ErrorMessage = "E-posta adresi zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [StringLength(150, ErrorMessage = "E-posta adresi en fazla 150 karakter olabilir.")]
    [Display(Name = "E-posta")]
    public string Eposta { get; set; } = string.Empty;

    [Required(ErrorMessage = "Telefon numarası zorunludur.")]
    [StringLength(20, ErrorMessage = "Telefon numarası en fazla 20 karakter olabilir.")]
    [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
    [Display(Name = "Telefon")]
    public string Telefon { get; set; } = string.Empty;

    [StringLength(50, ErrorMessage = "Lisans numarası en fazla 50 karakter olabilir.")]
    [Display(Name = "Lisans / Diploma No")]
    public string? LisansNo { get; set; }

    [Display(Name = "Veteriner Kaydı Aktif")]
    public bool AktifMi { get; set; } = true;

    [Display(Name = "Uzmanlık Alanları")]
    public List<int> UzmanlikIdleri { get; set; } = [];

    [Display(Name = "Güvenli başlangıç şifresini sistem otomatik oluştursun")]
    public bool OtomatikSifreOlustur { get; set; } = true;

    [DataType(DataType.Password)]
    [Display(Name = "Başlangıç Şifresi")]
    public string? Sifre { get; set; }

    public IReadOnlyList<SelectListItem> KlinikSecenekleri { get; set; } = [];
    public IReadOnlyList<SelectListItem> UzmanlikSecenekleri { get; set; } = [];
}

public class AdminHesapOlusturViewModel
{
    [Required(ErrorMessage = "Ad alanı zorunludur.")]
    [StringLength(80, ErrorMessage = "Ad en fazla 80 karakter olabilir.")]
    [Display(Name = "Ad")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Soyad alanı zorunludur.")]
    [StringLength(80, ErrorMessage = "Soyad en fazla 80 karakter olabilir.")]
    [Display(Name = "Soyad")]
    public string Soyad { get; set; } = string.Empty;

    [Required(ErrorMessage = "E-posta adresi zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [StringLength(150, ErrorMessage = "E-posta adresi en fazla 150 karakter olabilir.")]
    [Display(Name = "E-posta")]
    public string Eposta { get; set; } = string.Empty;

    [Display(Name = "Güvenli başlangıç şifresini sistem otomatik oluştursun")]
    public bool OtomatikSifreOlustur { get; set; } = true;

    [DataType(DataType.Password)]
    [Display(Name = "Başlangıç Şifresi")]
    public string? Sifre { get; set; }
}
