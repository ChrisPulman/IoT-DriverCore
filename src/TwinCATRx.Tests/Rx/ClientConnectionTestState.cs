// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reflection;
using IoT.Driver.TwinCATRx.Core;
using ReactiveClient = IoT.Driver.TwinCATRx.Reactive.RxTcAdsClient;
using RxNotification = IoT.Driver.TwinCATRx.Core.INotification;

namespace IoT.Driver.TwinCATRx.Tests.Rx;

/// <summary>Provides deterministic friend access to local connection state.</summary>
internal static class ClientConnectionTestState
{
    /// <summary>Gets a local connection value through its typed internal contract.</summary>
    /// <typeparam name="T">The requested value type.</typeparam>
    /// <param name="client">The containing client.</param>
    /// <param name="name">The legacy state name.</param>
    /// <returns>The state value.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The requested state or operation is unsupported.</exception>
    internal static T Get<T>(object client, string name) => (T)(client switch
    {
        RxTcAdsClient native => name switch
        {
            "_typeInfo" => native.TypeInfo,
            "_clientState" => (object)native.ClientState,
            "_serviceStatus" => native.ServiceStatus,
            "_readWriteVariablesByHandle" => native.ReadWriteVariablesByHandle,
            "_generatedAssemblyIdentifier" => native.GeneratedAssemblyIdentifier,
            "_cleanup" => native.ConnectionResources!,
            "_plcCleanup" => native.InitializationSubscription!,
            _ => throw new ArgumentOutOfRangeException(nameof(name)),
        },
        ReactiveClient reactive when name == "_typeInfo" => reactive.TypeInfo,
        _ => throw new ArgumentOutOfRangeException(nameof(client)),
    });

    /// <summary>Sets a deterministic connection value.</summary>
    /// <param name="client">The native client.</param>
    /// <param name="name">The legacy state name.</param>
    /// <param name="value">The replacement value.</param>
    /// <exception cref="ArgumentOutOfRangeException">The requested state or operation is unsupported.</exception>
    internal static void Set(object client, string name, object value)
    {
        var native = (RxTcAdsClient)client;
        switch (name)
        {
            case "_plcCleanup":
                {
                    native.InitializationSubscription = (IDisposable)value;
                    break;
                }

            case "_initialized":
                {
                    native.Initialized = (bool)value;
                    break;
                }

            default:
                {
                    throw new ArgumentOutOfRangeException(nameof(name));
                }
        }
    }

    /// <summary>Activates local resources without native ADS.</summary>
    /// <param name="client">The client.</param>
    internal static void Activate(object client)
    {
        if (client is RxTcAdsClient native)
        {
            native.ActivateLocalConnection();
        }
        else
        {
            ((ReactiveClient)client).ActivateLocalConnection();
        }
    }

    /// <summary>Runs a local connection callback through typed friend access.</summary>
    /// <param name="client">The client.</param>
    /// <param name="name">The callback name.</param>
    /// <param name="arguments">The typed callback arguments.</param>
    /// <returns>The callback result.</returns>
    internal static object? Invoke(object client, string name, params object?[] arguments)
    {
        var native = (RxTcAdsClient)client;
        return native.ExecuteInConnectionContext(() =>
        {
            try
            {
                return InvokeCore(native, name, arguments);
            }
            catch (Exception error)
            {
                throw new TargetInvocationException(error);
            }
        });
    }

    /// <summary>Dispatches the supported deterministic callbacks.</summary>
    /// <param name="client">The native client.</param>
    /// <param name="name">The operation.</param>
    /// <param name="a">The arguments.</param>
    /// <returns>The operation result.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The requested state or operation is unsupported.</exception>
    private static object? InvokeCore(RxTcAdsClient client, string name, object?[] a) =>
        name switch
        {
            "ResetConnectionState" => InvokeAction(client.ResetConnectionState),
            "ConnectAdsClient" => InvokeAction(() =>
                client.ConnectAdsClient((IAdsClientRuntime)a[0]!, (ICodeGenerator)a[1]!, (IObserver<Unit>)a[2]!)),
            "PublishConnectionError" => InvokeAction(() =>
                client.PublishConnectionError((Exception)a[0]!, (IObserver<Unit>)a[1]!)),
            "ReadAdsState" => InvokeAction(() => client.ReadAdsState((IAdsClientRuntime)a[0]!, (IObserver<Unit>)a[1]!)),
            "MonitorReads" => InvokeAction(() => client.MonitorReads((IAdsClientRuntime)a[0]!)),
            "MonitorWrites" => InvokeAction(() => client.MonitorWrites((IAdsClientRuntime)a[0]!)),
            "PublishNativeValue" => InvokeAction(() => client.PublishNativeValue((uint?)a[0], a[1], (string?)a[2])),
            "MonitorAdsState" => InvokeAction(() => client.MonitorAdsState((IAdsClientRuntime)a[0]!, (IObserver<Unit>)a[1]!)),
            "MonitorInitialization" => InvokeAction(() =>
                client.MonitorInitialization((IAdsClientRuntime)a[0]!, (IObserver<Unit>)a[1]!)),
            "ScheduleNotifications" => InvokeAction(() => client.ScheduleNotifications((IAdsClientRuntime)a[0]!)),
            "ReadNotification" => InvokeAction(() => client.ReadNotification((IAdsClientRuntime)a[0]!, (RxNotification)a[1]!)),
            "TryStartPlcProgram" => InvokeAction(() => client.TryStartPlcProgram((IAdsClientRuntime)a[0]!, (IObserver<Unit>)a[1]!)),
            "FindNotificationArrayLength" => client.FindNotificationArrayLength((string)a[0]!),
            "CreateNotificationVariables" => client.CreateNotificationVariables((IList<RxNotification>?)a[0], (IAdsClientRuntime)a[1]!),
            "CreateWriteVariables" => client.CreateWriteVariables((IList<IWriteVariable>?)a[0], (IAdsClientRuntime)a[1]!),
            "CreateNotificationVariable" => InvokeAction(() =>
                client.CreateNotificationVariable((RxNotification)a[0]!, (IAdsClientRuntime)a[1]!, (bool)a[2]!)),
            "CreateWriteVariable" => InvokeAction(() =>
                client.CreateWriteVariable((IWriteVariable)a[0]!, (IAdsClientRuntime)a[1]!, (bool)a[2]!)),
            "ResolveNotificationType" => client.ResolveNotificationType((string)a[0]!, (string)a[1]!, (bool)a[2]!),
            "CompleteInitialization" => InvokeAction(() =>
                client.CompleteInitialization((IAdsClientRuntime)a[0]!, (IObserver<Unit>)a[1]!)),
            "PublishServiceStatus" => InvokeAction(() =>
                PublishServiceStatus(client, (Dictionary<string, System.ServiceProcess.ServiceControllerStatus>)a[0]!)),
            "TryGetReadTarget" => TryGetReadTarget(client, a),
            _ => throw new ArgumentOutOfRangeException(nameof(name)),
        };

    /// <summary>Executes a callback that does not return a value.</summary>
    /// <param name="action">The callback to execute.</param>
    /// <returns><see langword="null"/>.</returns>
    private static object? InvokeAction(Action action)
    {
        action();
        return null;
    }

    /// <summary>Publishes Windows service state for the test client.</summary>
    /// <param name="client">The client that publishes the update.</param>
    /// <param name="statuses">The service states to publish.</param>
    /// <exception cref="PlatformNotSupportedException">Windows service APIs are unavailable.</exception>
    private static void PublishServiceStatus(
        RxTcAdsClient client,
        Dictionary<string, System.ServiceProcess.ServiceControllerStatus> statuses)
    {
#if !NETFRAMEWORK
        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException();
        }
#endif
        client.PublishServiceStatus(statuses);
    }

    /// <summary>Resolves a read target and copies the returned values to the caller's argument array.</summary>
    /// <param name="client">The client that resolves the target.</param>
    /// <param name="arguments">The read target and its output slots.</param>
    /// <returns>Whether the target was available.</returns>
    private static bool TryGetReadTarget(RxTcAdsClient client, object?[] arguments)
    {
        var result = client.TryGetReadTarget(
            (string)arguments[0]!,
            (int?)arguments[1],
            out var handle,
            out var type,
            out var length);
        arguments[2] = handle;
        arguments[3] = type;
        arguments[4] = length;
        return result;
    }
}
