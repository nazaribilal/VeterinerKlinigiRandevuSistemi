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
    public int KlinikSayisi { get; set; }
    public int HizmetSayisi { get; set; }
    public int VeterinerSayisi { get; set; }
    public int UzmanlikSayisi { get; set; }
    public int CalismaSaatiSayisi { get; set; }
    public int RandevuSayisi { get; set; }
    public int BekleyenRandevuSayisi { get; set; }
    public int KullaniciSayisi { get; set; }
}
