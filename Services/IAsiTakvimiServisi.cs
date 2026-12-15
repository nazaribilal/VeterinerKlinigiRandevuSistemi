using VeterinerKlinigiRandevuSistemi.Models.Dtos.Api;

namespace VeterinerKlinigiRandevuSistemi.Services;

public interface IAsiTakvimiServisi
{
    Task<IReadOnlyList<EvcilHayvanApiDto>> YetkiliEvcilHayvanlariListeleAsync(
        string kullaniciId,
        RandevuErisimKapsami kapsam,
        string? tur = null,
        string? arama = null,
        CancellationToken cancellationToken = default);

    Task<EvcilHayvanApiDto?> YetkiliEvcilHayvanDetayGetirAsync(
        int evcilHayvanId,
        string kullaniciId,
        RandevuErisimKapsami kapsam,
        CancellationToken cancellationToken = default);

    Task<AsiTakvimiApiDto?> AsiTakvimiGetirAsync(
        int evcilHayvanId,
        string kullaniciId,
        RandevuErisimKapsami kapsam,
        int yaklasanGun = 30,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AsiTakvimiApiDto>> HayvanAdinaGoreAsiTakvimiGetirAsync(
        string hayvanAdi,
        string kullaniciId,
        RandevuErisimKapsami kapsam,
        int yaklasanGun = 30,
        CancellationToken cancellationToken = default);
}
