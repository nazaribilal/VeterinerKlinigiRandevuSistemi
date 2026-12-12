namespace VeterinerKlinigiRandevuSistemi.Models.ViewModels.Panel;

public class PanelOzetViewModel
{
    public string AdSoyad { get; set; } = string.Empty;
    public string Eposta { get; set; } = string.Empty;
    public IReadOnlyList<string> Roller { get; set; } = [];
    public int? EvcilHayvanSahibiId { get; set; }
    public int? VeterinerId { get; set; }
    public int EvcilHayvanSayisi { get; set; }
    public int AsiKaydiSayisi { get; set; }
    public int MuayeneNotuSayisi { get; set; }
}
