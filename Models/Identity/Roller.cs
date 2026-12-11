namespace VeterinerKlinigiRandevuSistemi.Models.Identity;

public static class Roller
{
    public const string Admin = "Admin";
    public const string Veteriner = "Veteriner";
    public const string Uye = "Uye";

    public static readonly string[] TumRoller = [Admin, Veteriner, Uye];

    public static string GorunenAd(string? rol) => rol switch
    {
        Admin => "Admin",
        Veteriner => "Veteriner",
        Uye => "Üye",
        _ => rol ?? string.Empty
    };
}
