using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigiRandevuSistemi.Models.ViewModels.EvcilHayvan;

public class EvcilHayvanListeItemViewModel
{
    public int Id { get; set; }
    public string Ad { get; set; } = string.Empty;
    public string Tur { get; set; } = string.Empty;
    public string Irk { get; set; } = string.Empty;
    public DateTime DogumTarihi { get; set; }
    public decimal KiloKg { get; set; }
    public string? FotografYolu { get; set; }
    public bool AktifMi { get; set; }
    public int AsiSayisi { get; set; }
    public int MuayeneNotuSayisi { get; set; }
}

public class EvcilHayvanFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Evcil hayvan adı zorunludur.")]
    [StringLength(80, ErrorMessage = "Evcil hayvan adı en fazla 80 karakter olabilir.")]
    [Display(Name = "Ad")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tür bilgisi zorunludur.")]
    [StringLength(60, ErrorMessage = "Tür en fazla 60 karakter olabilir.")]
    [Display(Name = "Tür")]
    public string Tur { get; set; } = string.Empty;

    [Required(ErrorMessage = "Irk bilgisi zorunludur.")]
    [StringLength(80, ErrorMessage = "Irk en fazla 80 karakter olabilir.")]
    [Display(Name = "Irk")]
    public string Irk { get; set; } = string.Empty;

    [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Doğum Tarihi")]
    public DateTime DogumTarihi { get; set; } = DateTime.Today;

    [Required(ErrorMessage = "Kilo bilgisi zorunludur.")]
    [Range(0.05, 250, ErrorMessage = "Kilo 0,05 kg ile 250 kg arasında olmalıdır.")]
    [Display(Name = "Kilo (kg)")]
    public decimal KiloKg { get; set; }

    [StringLength(500, ErrorMessage = "Notlar en fazla 500 karakter olabilir.")]
    [Display(Name = "Notlar")]
    public string? Notlar { get; set; }

    [Display(Name = "Aktif mi?")]
    public bool AktifMi { get; set; } = true;

    [Display(Name = "Fotoğraf (İsteğe Bağlı)")]
    public IFormFile? FotografDosyasi { get; set; }

    public string? MevcutFotografYolu { get; set; }
}

public class EvcilHayvanDetayViewModel
{
    public int Id { get; set; }
    public string Ad { get; set; } = string.Empty;
    public string Tur { get; set; } = string.Empty;
    public string Irk { get; set; } = string.Empty;
    public DateTime DogumTarihi { get; set; }
    public decimal KiloKg { get; set; }
    public string? FotografYolu { get; set; }
    public string? Notlar { get; set; }
    public bool AktifMi { get; set; }
    public DateTime OlusturulmaTarihi { get; set; }

    public IReadOnlyList<AsiKaydiOzetViewModel> AsiKayitlari { get; set; } = [];
    public IReadOnlyList<MuayeneNotuOzetViewModel> MuayeneNotlari { get; set; } = [];
}

public class AsiKaydiOzetViewModel
{
    public int Id { get; set; }
    public int EvcilHayvanId { get; set; }
    public string EvcilHayvanAdi { get; set; } = string.Empty;
    public string AsiAdi { get; set; } = string.Empty;
    public DateTime YapildigiTarih { get; set; }
    public DateTime? SonrakiDozTarihi { get; set; }
    public string? Notlar { get; set; }
}

public class MuayeneNotuOzetViewModel
{
    public int Id { get; set; }
    public int RandevuId { get; set; }
    public int EvcilHayvanId { get; set; }
    public string EvcilHayvanAdi { get; set; } = string.Empty;
    public DateTime RandevuTarihi { get; set; }
    public string VeterinerAdSoyad { get; set; } = string.Empty;
    public string HizmetAdi { get; set; } = string.Empty;
    public string Tani { get; set; } = string.Empty;
    public string Tedavi { get; set; } = string.Empty;
    public string? Recete { get; set; }
    public string? HekimNotu { get; set; }
    public DateTime OlusturulmaTarihi { get; set; }
}
