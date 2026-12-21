using Soenneker.SemanticKernel.Cache.Abstract;
using System.Threading.Tasks;
using System.Threading;
using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel;
using Soenneker.Extensions.ValueTask;
using Soenneker.SemanticKernel.Dtos.Options;
using Soenneker.Dictionaries.Singletons;
using System.Collections.Generic;

namespace Soenneker.SemanticKernel.Cache;

/// <inheritdoc cref="ISemanticKernelCache" />
public sealed class SemanticKernelCache : ISemanticKernelCache
{
    private readonly ILogger<SemanticKernelCache> _logger;
    private readonly SingletonDictionary<Kernel, SemanticKernelOptions> _kernels;

    public SemanticKernelCache(ILogger<SemanticKernelCache> logger)
    {
        _logger = logger;
        _kernels = new SingletonDictionary<Kernel, SemanticKernelOptions>(CreateKernel);
    }

    private async ValueTask<Kernel> CreateKernel(string id, SemanticKernelOptions options, CancellationToken token)
    {
        if (options is null)
        {
            if (_logger.IsEnabled(LogLevel.Warning))
                _logger.LogWarning("Creating a new Semantic Kernel instance with null options for id ({Id})...", id);

            return Kernel.CreateBuilder().Build();
        }

        if (_logger.IsEnabled(LogLevel.Information))
            _logger.LogInformation("Creating a new Semantic Kernel instance for model ({ModelId})...", options.ModelId);

        IKernelBuilder builder = options.KernelFactory is { } factory
            ? await factory(options, token).NoSync()
            : Kernel.CreateBuilder();

        options.ConfigureBuilder?.Invoke(builder);
        Kernel kernel = builder.Build();

        if (options.ConfigureKernel is { } configure)
            await configure(kernel, token).NoSync();

        if (_logger.IsEnabled(LogLevel.Debug))
            _logger.LogDebug("Semantic Kernel instance ({ModelId}) has been initialized", options.ModelId);

        return kernel;
    }

    public ValueTask<Kernel> Init(string id, SemanticKernelOptions options, CancellationToken cancellationToken = default)
    {
        return _kernels.Get(id, options, cancellationToken);
    }

    public ValueTask<Kernel> Get(string id, SemanticKernelOptions options, CancellationToken cancellationToken = default)
    {
        return _kernels.Get(id, options, cancellationToken);
    }

    public Kernel GetSync(string id, SemanticKernelOptions options, CancellationToken cancellationToken = default)
    {
        return _kernels.GetSync(id, options, cancellationToken);
    }

    public ValueTask<bool> Remove(string id, CancellationToken cancellationToken = default)
    {
        if (_logger.IsEnabled(LogLevel.Information))
            _logger.LogInformation("Removing Semantic Kernel instance ({id})...", id);
        return _kernels.Remove(id, cancellationToken);
    }

    public ValueTask Clear(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Clearing Semantic Kernel instances...");
        return _kernels.Clear(cancellationToken);
    }

    public ValueTask<Dictionary<string, Kernel>> GetAll(CancellationToken cancellationToken = default)
    {
        return _kernels.GetAll(cancellationToken);
    }

    public void RemoveSync(string id, CancellationToken cancellationToken = default)
    {
        if (_logger.IsEnabled(LogLevel.Information))
            _logger.LogInformation("Removing Semantic Kernel instance ({id}) synchronously...", id);
        _kernels.RemoveSync(id, cancellationToken);
    }

    /// <summary>
    /// Asynchronously releases resources used by the current instance.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public ValueTask DisposeAsync()
    {
        return _kernels.DisposeAsync();
    }

    /// <summary>
    /// Releases resources used by the current instance.
    /// </summary>
    public void Dispose()
    {
        _kernels.Dispose();
    }
}
