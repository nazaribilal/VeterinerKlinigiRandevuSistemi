namespace VeterinerKlinigiRandevuSistemi.Models.Entities;

public class VeterinerHizmet
{
    public int VeterinerId { get; set; }
    public int HizmetId { get; set; }

    public Veteriner Veteriner { get; set; } = null!;
    public Hizmet Hizmet { get; set; } = null!;
}
