using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigiRandevuSistemi.Models.ViewModels.Yonetim;

public class KlinikListeItemViewModel
{
    public int Id { get; set; }
    public string Ad { get; set; } = string.Empty;
    public string Telefon { get; set; } = string.Empty;
    public TimeSpan AcilisSaati { get; set; }
    public TimeSpan KapanisSaati { get; set; }
    public string? CalismaGunleri { get; set; }
    public bool AktifMi { get; set; }
    public int HizmetSayisi { get; set; }
    public int VeterinerSayisi { get; set; }
}

public class KlinikFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik adı zorunludur.")]
    [StringLength(150, ErrorMessage = "Klinik adı en fazla 150 karakter olabilir.")]
    [Display(Name = "Klinik Adı")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Adres bilgisi zorunludur.")]
    [StringLength(300, ErrorMessage = "Adres en fazla 300 karakter olabilir.")]
    [Display(Name = "Adres")]
    public string Adres { get; set; } = string.Empty;

    [Required(ErrorMessage = "Telefon numarası zorunludur.")]
    [StringLength(20, ErrorMessage = "Telefon numarası en fazla 20 karakter olabilir.")]
    [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
    [Display(Name = "Telefon")]
    public string Telefon { get; set; } = string.Empty;

    [StringLength(150, ErrorMessage = "E-posta adresi en fazla 150 karakter olabilir.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [Display(Name = "E-posta")]
    public string? Eposta { get; set; }

    [Required(ErrorMessage = "Açılış saati zorunludur.")]
    [Display(Name = "Açılış Saati")]
    public TimeSpan AcilisSaati { get; set; } = new TimeSpan(9, 0, 0);

    [Required(ErrorMessage = "Kapanış saati zorunludur.")]
    [Display(Name = "Kapanış Saati")]
    public TimeSpan KapanisSaati { get; set; } = new TimeSpan(18, 0, 0);

    [StringLength(100, ErrorMessage = "Çalışma günleri en fazla 100 karakter olabilir.")]
    [Display(Name = "Çalışma Günleri")]
    public string? CalismaGunleri { get; set; }

    [StringLength(500, ErrorMessage = "Açıklama en fazla 500 karakter olabilir.")]
    [Display(Name = "Açıklama")]
    public string? Aciklama { get; set; }

    [Display(Name = "Aktif mi?")]
    public bool AktifMi { get; set; } = true;
}

public class KlinikDetayViewModel
{
    public int Id { get; set; }
    public string Ad { get; set; } = string.Empty;
    public string Adres { get; set; } = string.Empty;
    public string Telefon { get; set; } = string.Empty;
    public string? Eposta { get; set; }
    public TimeSpan AcilisSaati { get; set; }
    public TimeSpan KapanisSaati { get; set; }
    public string? CalismaGunleri { get; set; }
    public string? Aciklama { get; set; }
    public bool AktifMi { get; set; }
    public DateTime OlusturulmaTarihi { get; set; }

    public IReadOnlyList<HizmetOzetItem> Hizmetler { get; set; } = [];
    public IReadOnlyList<VeterinerOzetItem> Veterinerler { get; set; } = [];
}

public class HizmetOzetItem
{
    public int Id { get; set; }
    public string Ad { get; set; } = string.Empty;
    public int SureDakika { get; set; }
    public decimal Ucret { get; set; }
    public bool AktifMi { get; set; }
}

public class VeterinerOzetItem
{
    public int Id { get; set; }
    public string AdSoyad { get; set; } = string.Empty;
    public string Eposta { get; set; } = string.Empty;
    public bool AktifMi { get; set; }
    public bool KullaniciBagliMi { get; set; }
}

public class UzmanlikListeItemViewModel
{
    public int Id { get; set; }
    public string Ad { get; set; } = string.Empty;
    public string? Aciklama { get; set; }
    public int VeterinerSayisi { get; set; }
}

public class UzmanlikFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Uzmanlık adı zorunludur.")]
    [StringLength(100, ErrorMessage = "Uzmanlık adı en fazla 100 karakter olabilir.")]
    [Display(Name = "Uzmanlık Alanı")]
    public string Ad { get; set; } = string.Empty;

    [StringLength(300, ErrorMessage = "Açıklama en fazla 300 karakter olabilir.")]
    [Display(Name = "Açıklama")]
    public string? Aciklama { get; set; }
}

public class UzmanlikDetayViewModel
{
    public int Id { get; set; }
    public string Ad { get; set; } = string.Empty;
    public string? Aciklama { get; set; }
    public IReadOnlyList<VeterinerOzetItem> Veterinerler { get; set; } = [];
}
