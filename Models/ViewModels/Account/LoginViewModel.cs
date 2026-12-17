using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigiRandevuSistemi.Models.ViewModels.Account;

public class LoginViewModel
{
    [Required(ErrorMessage = "E-posta adresi zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [Display(Name = "E-posta")]
    public string Eposta { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre zorunludur.")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string Sifre { get; set; } = string.Empty;

    [Display(Name = "Beni Hatırla")]
    public bool BeniHatirla { get; set; }

    [Display(Name = "Giriş Türü")]
    public string? GirisTuru { get; set; }

    public string? ReturnUrl { get; set; }
}
