using VeterinerKlinigiRandevuSistemi.Models.Dtos.Api;

namespace VeterinerKlinigiRandevuSistemi.Services;

public interface IAsistanServisi
{
    Task<ServisSonucu<AsistanMesajYanitiDto>> MesajIsleAsync(
        string kullaniciId,
        string mesaj,
        CancellationToken cancellationToken = default);

    Task<ServisSonucu<AsistanMesajYanitiDto>> RandevuOnaylaVeOlusturAsync(
        string kullaniciId,
        AsistanRandevuOnayIstegiDto istek,
        CancellationToken cancellationToken = default);
}
