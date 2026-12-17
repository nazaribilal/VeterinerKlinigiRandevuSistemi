namespace VeterinerKlinigiRandevuSistemi.Data;

public sealed class DemoVeriSeedHostedService : IHostedService
{
    private readonly IServiceProvider _serviceProvider;

    public DemoVeriSeedHostedService(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    public Task StartAsync(CancellationToken cancellationToken)
        => DemoVeriSeed.SeedAsync(_serviceProvider, cancellationToken);

    public Task StopAsync(CancellationToken cancellationToken)
        => Task.CompletedTask;
}
