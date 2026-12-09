// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Net;
using System.Net.Sockets;
using System.Runtime.CompilerServices;
using IoT.Driver.S7PlcRx.Simulator.Symbolic;
using Microsoft.Extensions.Hosting.WindowsServices;

namespace IoT.Driver.S7PlcRx.Simulator;

/// <summary>Creates the console and Windows Service host for the PLC simulator.</summary>
public static class SimulatorApplication
{
    /// <summary>The default name for the persisted configuration.</summary>
    private const string ConfigurationFileName = "simulator.json";

    /// <summary>The maximum management request size in bytes.</summary>
    private const int MaximumRequestBytes = 1_048_576;

    /// <summary>Creates the local management API and registers both PLC listeners.</summary>
    /// <param name="args">The host command-line arguments.</param>
    /// <returns>The configured host.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static WebApplication Build(string[] args) => Build(args, static settings => new BeckhoffAdsSymbolSource(settings));

    /// <summary>Creates a host with the selected ADS source implementation.</summary>
    /// <param name="args">The host command-line arguments.</param>
    /// <param name="createSource">Creates the live data source.</param>
    /// <returns>The configured host.</returns>
    internal static WebApplication Build(string[] args, Func<SimulatorDataSourceSettings, ISimulatorSymbolSource> createSource)
    {
        var builder = WebApplication.CreateSlimBuilder(new WebApplicationOptions
        {
            ApplicationName = typeof(SimulatorApplication).Assembly.GetName().Name,
            Args = args,
            ContentRootPath = AppContext.BaseDirectory,
        });

        var port = builder.Configuration.GetValue("management-port", SimulatorManagement.DefaultPort);
        ArgumentOutOfRangeException.ThrowIfNegative(port);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(port, IPEndPoint.MaxPort);
        var asService = OperatingSystem.IsWindows() && WindowsServiceHelpers.IsWindowsService();
        var configPath = builder.Configuration["config"] ?? GetDefaultPath(asService);
        _ = builder.Logging.AddFilter("Microsoft.AspNetCore", LogLevel.Warning);
        _ = builder.Services.AddWindowsService(static options => options.ServiceName = SimulatorManagement.ServiceName);
        _ = builder.WebHost.ConfigureKestrel(options =>
        {
            options.Listen(IPAddress.Loopback, port);
            options.Limits.MaxRequestBodySize = MaximumRequestBytes;
        });

        _ = builder.Services.AddSingleton(new SimulatorSettings(Path.GetFullPath(configPath)));
        _ = builder.Services.AddSingleton(TimeProvider.System);
        _ = builder.Services.AddSingleton(services => new SimulatorRuntime(
            services.GetRequiredService<SimulatorSettings>(),
            services.GetRequiredService<TimeProvider>(),
            services.GetRequiredService<ILogger<SimulatorRuntime>>(),
            createSource));
        _ = builder.Services.AddHostedService(static services => new SimulatorLifetime(services.GetRequiredService<SimulatorRuntime>()));
        var app = builder.Build();
        _ = app.Use(ManageLocalRequestsAsync);
        MapManagementApi(app);
        return app;
    }

    /// <summary>Checks local request metadata and maps management errors.</summary>
    /// <param name="context">The HTTP request context.</param>
    /// <param name="next">The next request handler.</param>
    /// <returns>A task representing the request.</returns>
    private static async Task ManageLocalRequestsAsync(HttpContext context, RequestDelegate next)
    {
        if (!IsLocalManagementRequest(context))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }

        try
        {
            await next(context).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is ArgumentException or FormatException or OverflowException or KeyNotFoundException or SocketException or IOException
            or UnauthorizedAccessException or InvalidOperationException)
        {
            var status = GetErrorStatus(exception);
            await TypedResults.Problem(detail: exception.Message, statusCode: status).ExecuteAsync(context).ConfigureAwait(false);
        }
    }

    /// <summary>Maps expected management failures to HTTP status codes.</summary>
    /// <param name="exception">The operation failure.</param>
    /// <returns>The HTTP response status.</returns>
    private static int GetErrorStatus(Exception exception) => exception switch
    {
        KeyNotFoundException => StatusCodes.Status404NotFound,
        SocketException or IOException or UnauthorizedAccessException => StatusCodes.Status409Conflict,
        InvalidOperationException => StatusCodes.Status503ServiceUnavailable,
        _ => StatusCodes.Status400BadRequest,
    };

    /// <summary>Validates the loopback connection, request host, and management header.</summary>
    /// <param name="context">The HTTP request context.</param>
    /// <returns>Whether the request comes through the local management interface.</returns>
    private static bool IsLocalManagementRequest(HttpContext context) =>
        context.Connection.LocalIpAddress is { } local
        && IPAddress.IsLoopback(local)
        && context.Connection.RemoteIpAddress is { } remote
        && IPAddress.IsLoopback(remote)
        && (string.Equals(context.Request.Host.Host, "127.0.0.1", StringComparison.Ordinal)
            || string.Equals(context.Request.Host.Host, "localhost", StringComparison.OrdinalIgnoreCase))
        && string.Equals(context.Request.Headers[SimulatorManagement.ClientHeader], SimulatorManagement.ClientVersion, StringComparison.Ordinal);

    /// <summary>Maps the local configuration and live-value endpoints.</summary>
    /// <param name="app">The simulator host.</param>
    private static void MapManagementApi(WebApplication app)
    {
        var api = app.MapGroup("/api");
        _ = api.MapGet("/status", static (SimulatorRuntime runtime, CancellationToken cancellationToken) =>
            runtime.GetStatusAsync(cancellationToken));
        _ = api.MapPost("/validate", static async (SimulatorConfiguration configuration, SimulatorRuntime runtime) =>
        {
            await runtime.ValidateAsync(configuration).ConfigureAwait(false);
            return TypedResults.NoContent();
        });
        _ = api.MapPut("/configuration", static (SimulatorConfiguration configuration, SimulatorRuntime runtime, CancellationToken cancellationToken) =>
            runtime.ConfigureAsync(configuration, cancellationToken));
        _ = api.MapGet("/memory", static (string area, ushort dbNumber, int offset, int length, SimulatorRuntime runtime, CancellationToken cancellationToken) =>
            runtime.UseAsync(instance => ValueTask.FromResult(instance.ReadMemory(area, dbNumber, offset, length)), cancellationToken));
        _ = api.MapPut("/memory", static (SimulatorMemoryWrite write, SimulatorRuntime runtime, CancellationToken cancellationToken) =>
            runtime.UseAsync(
                instance =>
                {
                    instance.WriteMemory(write);
                    return ValueTask.FromResult(TypedResults.NoContent());
                },
                cancellationToken));
        _ = api.MapGet("/tag", static (string path, SimulatorRuntime runtime, CancellationToken cancellationToken) =>
            runtime.UseAsync(instance => instance.ReadTagAsync(path, cancellationToken), cancellationToken));
        _ = api.MapPut("/tag", static (SimulatorTagWrite write, SimulatorRuntime runtime, CancellationToken cancellationToken) =>
            runtime.UseAsync(
                async instance =>
                {
                    await instance.WriteTagAsync(write, cancellationToken).ConfigureAwait(false);
                    return TypedResults.NoContent();
                },
                cancellationToken));
    }

    /// <summary>Gets the per-user or service configuration file location.</summary>
    /// <param name="asService">Whether the Windows Service Control Manager started the process.</param>
    /// <returns>The default configuration path.</returns>
    private static string GetDefaultPath(bool asService)
    {
        var folder = asService ? Environment.SpecialFolder.CommonApplicationData : Environment.SpecialFolder.LocalApplicationData;
        return Path.Combine(Environment.GetFolderPath(folder), SimulatorManagement.ServiceName, ConfigurationFileName);
    }
}
