using VeterinerKlinigiRandevuSistemi.Models.Enums;

namespace VeterinerKlinigiRandevuSistemi.Services;

public enum ServisHataKodu
{
    Yok = 0,
    Dogrulama = 1,
    Cakisma = 2,
    Bulunamadi = 3,
    Yetkisiz = 4,
    GecersizDurumGecisi = 5,
    GeciciHata = 6,
    VeritabaniHatasi = 7
}

public enum RandevuErisimKapsami
{
    Uye = 1,
    Veteriner = 2,
    Admin = 3
}

public class ServisSonucu
{
    public bool BasariliMi { get; init; }
    public ServisHataKodu HataKodu { get; init; } = ServisHataKodu.Yok;
    public string Mesaj { get; init; } = string.Empty;

    public static ServisSonucu Basari(string mesaj = "") =>
        new() { BasariliMi = true, HataKodu = ServisHataKodu.Yok, Mesaj = mesaj };

    public static ServisSonucu Hata(ServisHataKodu hataKodu, string mesaj) =>
        new() { BasariliMi = false, HataKodu = hataKodu, Mesaj = mesaj };
}

public class ServisSonucu<T> : ServisSonucu
{
    public T? Veri { get; init; }

    public static ServisSonucu<T> Basari(T veri, string mesaj = "") =>
        new() { BasariliMi = true, HataKodu = ServisHataKodu.Yok, Mesaj = mesaj, Veri = veri };

    public new static ServisSonucu<T> Hata(ServisHataKodu hataKodu, string mesaj) =>
        new() { BasariliMi = false, HataKodu = hataKodu, Mesaj = mesaj };
}

public class UygunSaatDilimiDto
{
    public int VeterinerId { get; init; }
    public string VeterinerAdSoyad { get; init; } = string.Empty;
    public DateTime BaslangicTarihSaat { get; init; }
    public DateTime BitisTarihSaat { get; init; }
    public string SaatDegeri => BaslangicTarihSaat.ToString("HH:mm");
    public string SaatAraligiMetni => $"{BaslangicTarihSaat:HH:mm} - {BitisTarihSaat:HH:mm}";
}

public class RandevuOlusturIstegi
{
    public int EvcilHayvanId { get; init; }
    public int? KlinikId { get; init; }
    public int HizmetId { get; init; }
    public int VeterinerId { get; init; }
    public DateTime BaslangicTarihSaat { get; init; }
    public string? Aciklama { get; init; }
}

public class RandevuOzetDto
{
    public int Id { get; init; }
    public int EvcilHayvanId { get; init; }
    public string EvcilHayvanAd { get; init; } = string.Empty;
    public string EvcilHayvanTur { get; init; } = string.Empty;
    public string SahipAdSoyad { get; init; } = string.Empty;
    public string SahipTelefon { get; init; } = string.Empty;
    public int KlinikId { get; init; }
    public string KlinikAd { get; init; } = string.Empty;
    public int HizmetId { get; init; }
    public string HizmetAd { get; init; } = string.Empty;
    public int VeterinerId { get; init; }
    public string VeterinerAdSoyad { get; init; } = string.Empty;
    public DateTime BaslangicTarihSaat { get; init; }
    public DateTime BitisTarihSaat { get; init; }
    public int SureDakika { get; init; }
    public decimal Ucret { get; init; }
    public RandevuDurumu Durum { get; init; }
    public string? Aciklama { get; init; }
    public string? DurumNotu { get; init; }
    public DateTime OlusturulmaTarihi { get; init; }
    public DateTime? GuncellenmeTarihi { get; init; }
    public int? MuayeneNotuId { get; init; }
}
