using VeterinerKlinigiRandevuSistemi.Models.Dtos.Api;
using VeterinerKlinigiRandevuSistemi.Models.Enums;
using VeterinerKlinigiRandevuSistemi.Services;

namespace VeterinerKlinigiRandevuSistemi.Mcp;

public class McpAracYaniti<T>
{
    public bool Basarili { get; init; }
    public string HataKodu { get; init; } = nameof(ServisHataKodu.Yok);
    public string Mesaj { get; init; } = string.Empty;
    public T? Veri { get; init; }

    public static McpAracYaniti<T> Basari(T veri, string mesaj = "İşlem başarılı.") =>
        new() { Basarili = true, HataKodu = nameof(ServisHataKodu.Yok), Mesaj = mesaj, Veri = veri };

    public static McpAracYaniti<T> Hata(ServisHataKodu hataKodu, string mesaj) =>
        new() { Basarili = false, HataKodu = hataKodu.ToString(), Mesaj = mesaj };
}

public class McpUygunSaatlerVerisi
{
    public int HizmetId { get; init; }
    public string Tarih { get; init; } = string.Empty;
    public int? VeterinerId { get; init; }
    public int ToplamUygunSlot { get; init; }
    public IReadOnlyList<UygunSaatDilimiDto> UygunSaatler { get; init; } = [];
}

public class McpRandevuBilgisi
{
    public int Id { get; init; }
    public int EvcilHayvanId { get; init; }
    public string EvcilHayvanAd { get; init; } = string.Empty;
    public string EvcilHayvanTur { get; init; } = string.Empty;
    public string SahipAdSoyad { get; init; } = string.Empty;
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
    public string DurumAdi { get; init; } = string.Empty;
    public string? Aciklama { get; init; }
    public string? DurumNotu { get; init; }
}
