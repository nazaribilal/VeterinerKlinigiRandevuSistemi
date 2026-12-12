using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinerKlinigiRandevuSistemi.Models.ViewModels.EvcilHayvan;

namespace VeterinerKlinigiRandevuSistemi.Models.ViewModels.MuayeneNotu;

public class MuayeneNotuListeViewModel
{
    public int? SeciliEvcilHayvanId { get; set; }
    public string? SeciliEvcilHayvanAdi { get; set; }
    public IReadOnlyList<SelectListItem> EvcilHayvanSecenekleri { get; set; } = [];
    public IReadOnlyList<MuayeneNotuOzetViewModel> Notlar { get; set; } = [];
}
