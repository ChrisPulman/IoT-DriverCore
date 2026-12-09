// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Net;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using IoT.Driver.S7PlcRx.Simulator.Symbolic;

namespace IoT.Driver.S7PlcRx.Simulator;

/// <summary>Coordinates configuration replacement and management operations.</summary>
/// <param name="settings">The startup settings store.</param>
/// <param name="timeProvider">The clock for issuing the TLS certificate.</param>
/// <param name="logger">The startup diagnostic logger.</param>
/// <param name="createSource">Creates a live data source per ADS configuration.</param>
[DebuggerDisplay("{_active}")]
internal sealed class SimulatorRuntime(
    SimulatorSettings settings,
    TimeProvider timeProvider,
    ILogger<SimulatorRuntime> logger,
    Func<SimulatorDataSourceSettings, ISimulatorSymbolSource> createSource) : IAsyncDisposable
{
    /// <summary>The RSA key size for the TLS certificate.</summary>
    private const int CertificateKeyBits = 3072;

    /// <summary>The number of minutes the TLS certificate predates startup for clock skew.</summary>
    private const int ClockSkewMinutes = 5;

    /// <summary>The entropy in the temporary PFX encryption password.</summary>
    private const int PfxPasswordBytes = 32;

    /// <summary>Logs a recoverable listener startup failure.</summary>
    private static readonly Action<ILogger, string, Exception?> StartupFailed = LoggerMessage.Define<string>(
        LogLevel.Error,
        new(1, nameof(StartupFailed)),
        "PLC startup failed for {ConfigurationPath}; management remains available");

    /// <summary>Serializes operations that depend on the active simulator generation.</summary>
    private readonly SemaphoreSlim _operation = new(1, 1);

    /// <summary>The TLS certificate reused across configuration changes.</summary>
    private readonly X509Certificate2 _certificate = CreateCertificate(timeProvider.GetUtcNow());

    /// <summary>The currently active simulator.</summary>
    private SimulatorInstance? _active;

    /// <summary>The last loaded configuration, retained for repairs.</summary>
    private SimulatorConfiguration _configuration = SimulatorPlcProfiles.CreateConfiguration(SimulatorPlcType.S71500);

    /// <summary>The startup failure presented to the management client.</summary>
    private string? _startupError;

    /// <summary>Gets the certificate pin for symbolic clients.</summary>
    internal string CertificateSha256 => _certificate.GetCertHashString(HashAlgorithmName.SHA256);

    /// <summary>Stops the simulator and releases its resources.</summary>
    /// <returns>A task representing cleanup.</returns>
    public async ValueTask DisposeAsync()
    {
        try
        {
            await StopAsync(CancellationToken.None).ConfigureAwait(false);
        }
        finally
        {
            _certificate.Dispose();
            _operation.Dispose();
        }
    }

    /// <summary>Starts the listeners using the saved configuration.</summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task representing startup.</returns>
    internal async Task StartAsync(CancellationToken cancellationToken)
    {
        await _operation.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var configuration = await settings.LoadAsync(cancellationToken).ConfigureAwait(false);
            _configuration = configuration;
            var candidate = new SimulatorInstance(configuration, _certificate, createSource);
            try
            {
                await candidate.StartAsync(cancellationToken).ConfigureAwait(false);
                _active = candidate;
            }
            catch
            {
                await candidate.DisposeAsync().ConfigureAwait(false);
                throw;
            }
        }
        catch (Exception exception) when (exception is ArgumentException or FormatException or OverflowException or IOException or UnauthorizedAccessException
            or InvalidDataException or JsonException or System.Net.Sockets.SocketException)
        {
            _startupError = $"Could not start '{settings.FilePath}': {exception.Message} Repair and apply the settings to start PLC listeners.";
            StartupFailed(logger, settings.FilePath, exception);
        }
        finally
        {
            _ = _operation.Release();
        }
    }

    /// <summary>Stops and releases the active listeners.</summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task representing shutdown.</returns>
    internal async Task StopAsync(CancellationToken cancellationToken)
    {
        await _operation.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_active is not null)
            {
                try
                {
                    await _active.DisposeAsync().ConfigureAwait(false);
                }
                finally
                {
                    _active = null;
                }
            }
        }
        finally
        {
            _ = _operation.Release();
        }
    }

    /// <summary>Runs an operation against a stable active configuration.</summary>
    /// <typeparam name="T">The management result type.</typeparam>
    /// <param name="use">The operation to run.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The result of the operation.</returns>
    /// <exception cref="InvalidOperationException">The listeners are stopped.</exception>
    internal async Task<T> UseAsync<T>(Func<SimulatorInstance, ValueTask<T>> use, CancellationToken cancellationToken)
    {
        await _operation.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            return await use(_active ?? throw new InvalidOperationException("The PLC listeners are stopped.")).ConfigureAwait(false);
        }
        finally
        {
            _ = _operation.Release();
        }
    }

    /// <summary>Applies and saves a validated simulator configuration.</summary>
    /// <param name="configuration">The requested configuration.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The status after applying the configuration.</returns>
    /// <exception cref="AggregateException">The new configuration and recovery each failed.</exception>
    internal async Task<SimulatorStatus> ConfigureAsync(SimulatorConfiguration configuration, CancellationToken cancellationToken)
    {
        await _operation.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var previous = _active;
            if (previous is not null && IsSameConfiguration(previous.Configuration, configuration))
            {
                await settings.SaveAsync(configuration, cancellationToken).ConfigureAwait(false);
                _startupError = null;
                return CreateStatus();
            }

            var candidate = new SimulatorInstance(configuration, _certificate, createSource);
            try
            {
                if (previous is not null)
                {
                    await previous.StopAsync().ConfigureAwait(false);
                    candidate.CopyValuesFrom(previous);
                }

                await candidate.StartAsync(cancellationToken).ConfigureAwait(false);
                await settings.SaveAsync(configuration, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception applyFailure)
            {
                try
                {
                    await candidate.DisposeAsync().ConfigureAwait(false);
                    if (previous is not null)
                    {
                        await previous.StartAsync(CancellationToken.None).ConfigureAwait(false);
                    }
                }
                catch (Exception rollbackFailure)
                {
                    _active = null;
                    if (previous is not null)
                    {
                        await previous.DisposeAsync().ConfigureAwait(false);
                    }

                    throw new AggregateException("Applying and restoring the PLC configuration both failed.", applyFailure, rollbackFailure);
                }

                throw;
            }

            _active = candidate;
            _configuration = configuration;
            _startupError = null;
            if (previous is not null)
            {
                await previous.DisposeAsync().ConfigureAwait(false);
            }

            return CreateStatus();
        }
        finally
        {
            _ = _operation.Release();
        }
    }

    /// <summary>Reports settings even when the PLC sockets could not start.</summary>
    /// <param name="cancellationToken">The request cancellation token.</param>
    /// <returns>The running or recoverable status.</returns>
    internal async Task<SimulatorStatus> GetStatusAsync(CancellationToken cancellationToken)
    {
        await _operation.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            return CreateStatus();
        }
        finally
        {
            _ = _operation.Release();
        }
    }

    /// <summary>Validates settings without binding sockets or saving files.</summary>
    /// <param name="configuration">The requested configuration.</param>
    /// <returns>A task representing validation.</returns>
    internal async Task ValidateAsync(SimulatorConfiguration configuration)
    {
        await using var candidate = new SimulatorInstance(configuration, _certificate, createSource);
    }

    /// <summary>Checks whether saving would change the active configuration.</summary>
    /// <param name="current">The active configuration.</param>
    /// <param name="requested">The requested configuration.</param>
    /// <returns>Whether the listeners and values can be retained without restarting.</returns>
    private static bool IsSameConfiguration(SimulatorConfiguration current, SimulatorConfiguration requested) =>
        string.Equals(current.Address, requested.Address, StringComparison.Ordinal)
        && current.ClassicPort == requested.ClassicPort
        && current.SymbolicPort == requested.SymbolicPort
        && current.PduLength == requested.PduLength
        && current.Connection == requested.Connection
        && current.DataSource == requested.DataSource
        && requested.Areas is not null
        && requested.Tags is not null
        && current.Areas.AsSpan().SequenceEqual(requested.Areas)
        && current.Tags.AsSpan().SequenceEqual(requested.Tags);

    /// <summary>Creates the server identity for this host process.</summary>
    /// <param name="now">The time of issuance.</param>
    /// <returns>A self-signed certificate with its own private key.</returns>
    private static X509Certificate2 CreateCertificate(DateTimeOffset now)
    {
        using var key = RSA.Create(CertificateKeyBits);
        var request = new CertificateRequest("CN=MockS7Plc", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        var names = new SubjectAlternativeNameBuilder();
        names.AddDnsName("localhost");
        names.AddIpAddress(IPAddress.Loopback);
        names.AddIpAddress(IPAddress.IPv6Loopback);
        request.CertificateExtensions.Add(names.Build());
        request.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature, critical: true));
        var notBefore = now.AddMinutes(-ClockSkewMinutes);
        var notAfter = now.AddYears(1);
        if (!OperatingSystem.IsWindows())
        {
            return request.CreateSelfSigned(notBefore, notAfter);
        }

        // Schannel requires a key container even when the host generates its own certificate.
        using var generated = request.CreateSelfSigned(notBefore, notAfter);
        var password = Convert.ToHexString(RandomNumberGenerator.GetBytes(PfxPasswordBytes));
        var pfx = generated.Export(X509ContentType.Pkcs12, password);
        try
        {
            return X509CertificateLoader.LoadPkcs12(pfx, password, X509KeyStorageFlags.MachineKeySet);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(pfx);
        }
    }

    /// <summary>Creates status under the operation lock.</summary>
    /// <returns>The current runtime state.</returns>
    private SimulatorStatus CreateStatus() =>
        (_active?.GetStatus(CertificateSha256) ?? new SimulatorStatus(_configuration, 0, 0, 0, 0, 0, 0, 0, 0, string.Empty)) with
        {
            StartupError = _startupError,
            ConfigurationPath = settings.FilePath,
            HostMode = OperatingSystem.IsWindows() && Microsoft.Extensions.Hosting.WindowsServices.WindowsServiceHelpers.IsWindowsService() ? "Windows Service" : "Console",
        };
}
