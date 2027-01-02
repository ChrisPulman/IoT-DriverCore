// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Net;
using System.Net.Http.Json;
using System.Net.Sockets;
using System.Text.Json;
using IoT.Driver.Core;
using IoT.Driver.S7PlcRx.Simulator;
using IoT.Driver.S7PlcRx.Symbolic;
using Microsoft.AspNetCore.Builder;

namespace IoT.Driver.MockS7Plc.Tests;

/// <summary>Exercises the console application's HTTP control and PLC wire endpoints together.</summary>
[System.Diagnostics.DebuggerDisplay("Simulator host integration tests")]
public sealed class SimulatorApplicationTests
{
    /// <summary>The classic area name.</summary>
    private const string DataBlockArea = "DataBlock";

    /// <summary>The runtime status route.</summary>
    private const string StatusEndpoint = "/api/status";

    /// <summary>The configuration update route.</summary>
    private const string ConfigurationEndpoint = "/api/configuration";

    /// <summary>A classic COTP connection request for destination 0102.</summary>
    private const string ClassicConnectionRequest = "0300001611E00000000100C1020100C2020102C0010A";

    /// <summary>The target slot for the configured rack and slot test.</summary>
    private const byte ProfileSlot = 3;

    /// <summary>The expected classic S7 PDU limit.</summary>
    private const ushort ProfilePduLength = 480;

    /// <summary>The configured counter path.</summary>
    private const string CounterPath = "Simulator.Counter";

    /// <summary>A configured live member of the Beckhoff structure.</summary>
    private const string AdsMemberPath = "GlobalVariables.Rig.Actuator.ActualPositionActuator";

    /// <summary>The configured ADS parent structure.</summary>
    private const string AdsStructurePath = "GlobalVariables.Rig";

    /// <summary>The stand-in PLC's initial member value.</summary>
    private const float InitialAdsValue = 12.5F;

    /// <summary>The ADS value written through the S7 client.</summary>
    private const float WireAdsValue = 20.5F;

    /// <summary>The ADS value written through HTTP.</summary>
    private const float ManagementAdsValue = 8.75F;

    /// <summary>The replacement tag path.</summary>
    private const string ReplacementPath = "Simulator.Replacement";

    /// <summary>The nested string path.</summary>
    private const string MessagePath = "Simulator.Group.Message";

    /// <summary>The simulator's narrow string path.</summary>
    private const string NarrowStringPath = "Simulator.Label";

    /// <summary>The configured narrow string capacity.</summary>
    private const int NarrowStringCapacity = 20;

    /// <summary>The simulator's default wide string capacity.</summary>
    private const int WideStringCapacity = 4096;

    /// <summary>The loopback PLC host.</summary>
    private const string LoopbackAddress = "127.0.0.1";

    /// <summary>The TPKT header length.</summary>
    private const int TpktHeaderLength = 4;

    /// <summary>The initial counter value.</summary>
    private const int InitialCounter = 42;

    /// <summary>The counter written over the PLC transport.</summary>
    private const int WrittenCounter = 73;

    /// <summary>The counter written over HTTP.</summary>
    private const int EditedCounter = 19;

    /// <summary>The persisted configuration format.</summary>
    private static readonly JsonSerializerOptions FileJson = new(JsonSerializerDefaults.Web);

    /// <summary>Verifies HTTP memory edits reach classic S7 clients and wire writes reach the control endpoint.</summary>
    /// <param name="cancellationToken">The test cancellation token.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Timeout(30_000)]
    public async Task ClassicWire_ReadAndWrite_SharesControlMemory(CancellationToken cancellationToken)
    {
        await using var host = await RunningSimulator.StartAsync(cancellationToken);
        using var edit = await host.Client.PutAsJsonAsync("/api/memory", new SimulatorMemoryWrite(DataBlockArea, 1, 0, "12345678"), cancellationToken);
        await Assert.That(edit.StatusCode).IsEqualTo(HttpStatusCode.NoContent);
        using var socket = new TcpClient();
        await socket.ConnectAsync(IPAddress.Loopback, host.Status.ClassicPort, cancellationToken);
        var stream = socket.GetStream();
        _ = await ExchangeAsync(stream, Convert.FromHexString(ClassicConnectionRequest), cancellationToken);
        _ = await ExchangeAsync(stream, Convert.FromHexString("0300001902F08032010000000100080000F0000001000101E0"), cancellationToken);
        var read = await ExchangeAsync(stream, Convert.FromHexString("0300001F02F080320100000002000E00000401120A10020004000184000000"), cancellationToken);
        await Assert.That(Convert.ToHexString(read.AsSpan(read.Length - TpktHeaderLength))).IsEqualTo("12345678");
        var write = await ExchangeAsync(stream, Convert.FromHexString("0300002702F080320100000003000E00080501120A1002000400018400000000040020AABBCCDD"), cancellationToken);
        await Assert.That(write[^1]).IsEqualTo(byte.MaxValue);
        var memory = await host.Client.GetFromJsonAsync<SimulatorMemoryValue>("/api/memory?area=DataBlock&dbNumber=1&offset=0&length=4", cancellationToken);
        await Assert.That(memory!.Hex).IsEqualTo("AABBCCDD");
        var status = await host.Client.GetFromJsonAsync<SimulatorStatus>(StatusEndpoint, cancellationToken);
        await Assert.That(status!.ClassicReads).IsGreaterThan(0L);
        await Assert.That(status.ClassicWrites).IsGreaterThan(0L);
    }

    /// <summary>Verifies a certificate-pinned S7CommPlus client exchanges values with the live control endpoint.</summary>
    /// <param name="loopbackOnly">Whether the explicit empty remote allowlist is applied.</param>
    /// <param name="cancellationToken">The test cancellation token.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Timeout(30_000)]
    [Arguments(false)]
    [Arguments(true)]
    public async Task SymbolicWire_ReadAndWrite_SharesControlTags(bool loopbackOnly, CancellationToken cancellationToken)
    {
        await using var host = await RunningSimulator.StartAsync(cancellationToken, new() { SymbolicAllowedRemoteAddresses = loopbackOnly ? [] : null });
        await using var client = new S7SymbolicClient(new S7SymbolicConnectionOptions(LoopbackAddress)
        { Port = host.Status.SymbolicPort, CertificateSha256 = host.Status.CertificateSha256 });
        await client.ConnectAsync(cancellationToken);
        var symbols = await client.BrowseAsync(cancellationToken);
        await Assert.That(Array.Exists(symbols, static symbol => symbol.Path == "\"Simulator\".\"Counter\"")).IsTrue();
        var initial = await client.ReadAsync(CounterPath, cancellationToken);
        await Assert.That(initial.Value).IsEqualTo(InitialCounter);
        await client.WriteAsync(CounterPath, WrittenCounter, cancellationToken);
        var tag = await host.Client.GetFromJsonAsync<SimulatorTag>("/api/tag?path=Simulator.Counter", cancellationToken);
        await Assert.That(tag!.Value).IsEqualTo("73");
        using var edit = await host.Client.PutAsJsonAsync("/api/tag", new SimulatorTagWrite(CounterPath, "19"), cancellationToken);
        await Assert.That(edit.StatusCode).IsEqualTo(HttpStatusCode.NoContent);
        var changed = await client.ReadAsync(CounterPath, cancellationToken);
        await Assert.That(changed.Value).IsEqualTo(EditedCounter);
        var status = await host.Client.GetFromJsonAsync<SimulatorStatus>(StatusEndpoint, cancellationToken);
        await Assert.That(status!.SymbolicReads).IsGreaterThan(0L);
        await Assert.That(status.SymbolicWrites).IsGreaterThan(0L);
    }

    /// <summary>Verifies the mode switch and nested ADS mapping using real S7 and management clients.</summary>
    /// <param name="cancellationToken">The test cancellation token.</param>
    /// <returns>A task representing the test.</returns>
    [Test]
    [Timeout(30_000)]
    public async Task AdsSource_MappedReadsAndWritesUseSelectedSource(CancellationToken cancellationToken)
    {
        var source = new TestAdsSource();
        SimulatorTag[] tags = [new(AdsMemberPath, "Real", "0") { AdsSymbol = AdsMemberPath }, new(CounterPath, "DInt", "42")];
        await using var host = await RunningSimulator.StartAsync(cancellationToken, tags: tags, createSource: _ => source);
        const string path = $"/api/tag?path={AdsMemberPath}";
        var simulated = await host.Client.GetFromJsonAsync<SimulatorTag>(path, cancellationToken);
        await Assert.That(simulated!.Value).IsEqualTo("0");
        await Assert.That(source.LastMappedPath).IsNull();

        using var apply = await host.Client.PutAsJsonAsync(ConfigurationEndpoint, host.Status.Configuration with { DataSource = CreateAdsSettings() }, cancellationToken);
        await Assert.That(apply.StatusCode).IsEqualTo(HttpStatusCode.OK);
        var live = await apply.Content.ReadFromJsonAsync<SimulatorStatus>(cancellationToken);
        await using var client = new S7SymbolicClient(new S7SymbolicConnectionOptions(LoopbackAddress)
        { Port = live!.SymbolicPort, CertificateSha256 = live.CertificateSha256 });
        await client.ConnectAsync(cancellationToken);
        var first = await client.ReadAsync(AdsMemberPath, cancellationToken);
        await Assert.That(first.Value).IsEqualTo(InitialAdsValue);
        await Assert.That(source.LastMappedPath).IsEqualTo(AdsMemberPath);

        await client.WriteAsync(AdsMemberPath, WireAdsValue, cancellationToken);
        var changed = await host.Client.GetFromJsonAsync<SimulatorTag>(path, cancellationToken);
        await Assert.That(changed!.Value).IsEqualTo("20.5");
        using var edit = await host.Client.PutAsJsonAsync("/api/tag", new SimulatorTagWrite(AdsMemberPath, "8.75"), cancellationToken);
        await Assert.That(edit.StatusCode).IsEqualTo(HttpStatusCode.NoContent);
        await Assert.That((await client.ReadAsync(AdsMemberPath, cancellationToken)).Value).IsEqualTo(ManagementAdsValue);
    }

    /// <summary>Verifies that an unavailable ADS member fails without falling back to the simulator.</summary>
    /// <param name="cancellationToken">The test cancellation token.</param>
    /// <returns>A task representing the test.</returns>
    [Test]
    [Timeout(30_000)]
    public async Task AdsSource_UnavailableMappedTagReportsFailureWhileLocalTagWorks(CancellationToken cancellationToken)
    {
        SimulatorTag[] tags = [new(AdsMemberPath, "Real", "0") { AdsSymbol = AdsMemberPath }, new(CounterPath, "DInt", "42")];
        await using var host = await RunningSimulator.StartAsync(
            cancellationToken,
            tags: tags,
            dataSource: CreateAdsSettings(),
            createSource: static _ => new TestAdsSource { IsUnavailable = true });
        await using var client = new S7SymbolicClient(new S7SymbolicConnectionOptions(LoopbackAddress)
        { Port = host.Status.SymbolicPort, CertificateSha256 = host.Status.CertificateSha256 });
        await client.ConnectAsync(cancellationToken);
        var read = await client.ReadManyAsync([AdsMemberPath, CounterPath], cancellationToken);
        await Assert.That(read[0].IsSuccess).IsFalse();
        await Assert.That(read[1].Value!.Value).IsEqualTo(InitialCounter);

        var writes = await client.WriteManyAsync(new Dictionary<string, S7SymbolicValue> { [AdsMemberPath] = new(S7SymbolicDataType.Real, WireAdsValue) }, cancellationToken);
        await Assert.That(writes[0].IsSuccess).IsFalse();
        using var failed = await host.Client.GetAsync(new Uri($"/api/tag?path={AdsMemberPath}", UriKind.Relative), cancellationToken);
        await Assert.That(failed.StatusCode).IsEqualTo(HttpStatusCode.Conflict);
        await Assert.That(await failed.Content.ReadAsStringAsync(cancellationToken)).Contains("ADS unavailable in test");
    }

    /// <summary>Checks fixed-width ADS snapshot decoding and rejection of incompatible fields.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task AdsSnapshot_DecodesDeclaredScalarAndRejectsIncompatibleField()
    {
        var bytes = new byte[sizeof(float)];
        BinaryPrimitives.WriteSingleLittleEndian(bytes, InitialAdsValue);
        await Assert.That(BeckhoffAdsSymbolSource.DecodeSnapshotScalar(S7SymbolicDataType.Real, bytes)).IsEqualTo(InitialAdsValue);
        await Assert.That(BeckhoffAdsSymbolSource.DecodeSnapshotScalar(S7SymbolicDataType.LReal, bytes)).IsNull();
        await Assert.That(BeckhoffAdsSymbolSource.DecodeSnapshotScalar(S7SymbolicDataType.WString, bytes)).IsNull();
    }

    /// <summary>Verifies native PLC string values and their declared capacities over S7CommPlus.</summary>
    /// <param name="path">The configured string path.</param>
    /// <param name="dataType">The configured string type.</param>
    /// <param name="startingValue">The configured value.</param>
    /// <param name="updatedValue">The value written by the PLC client.</param>
    /// <param name="capacity">The expected string capacity.</param>
    /// <param name="cancellationToken">The test cancellation token.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(MessagePath, "WString", "Line α", "Changed β", WideStringCapacity)]
    [Arguments(NarrowStringPath, "String", "Cafe", "Café", NarrowStringCapacity)]
    [Timeout(30_000)]
    public async Task SymbolicWire_DeclaredString_RoundTripsValue(
        string path,
        string dataType,
        string startingValue,
        string updatedValue,
        int capacity,
        CancellationToken cancellationToken)
    {
        await using var host = await RunningSimulator.StartAsync(cancellationToken);
        await using var client = new S7SymbolicClient(new S7SymbolicConnectionOptions(LoopbackAddress)
        { Port = host.Status.SymbolicPort, CertificateSha256 = host.Status.CertificateSha256 });
        await client.ConnectAsync(cancellationToken);
        var key = new LogicalTagKey<string>(path);
        var symbol = await client.ResolveAsync(path, cancellationToken);
        await Assert.That(symbol.MaximumStringLength).IsEqualTo(capacity);
        var initial = await client.ReadAsync(key, cancellationToken);
        await Assert.That(initial).IsEqualTo(startingValue);
        await client.WriteAsync(path, updatedValue, cancellationToken);
        var changed = await client.ReadAsync(key, cancellationToken);
        await Assert.That(changed).IsEqualTo(updatedValue);
        var tag = await host.Client.GetFromJsonAsync<SimulatorTag>($"/api/tag?path={path}", cancellationToken);
        await Assert.That(tag!.DataType).IsEqualTo(dataType);
        await Assert.That(tag.Value).IsEqualTo(updatedValue);
    }

    /// <summary>Verifies native array metadata and indexed scalar and structure-member access.</summary>
    /// <param name="cancellationToken">The test cancellation token.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Timeout(30_000)]
    public async Task SymbolicWire_IndexedScalarsAndStructures_RoundTrip(CancellationToken cancellationToken)
    {
        const string ScalarPath = "ArrayDb.Gains[3]";
        const string FieldPath = "ArrayDb.Rows[2].Actual";
        const uint ArraySpan = 3;
        const short NewGain = 13;
        const float InitialActual = 2.5F;
        await using var host = await RunningSimulator.StartAsync(
            cancellationToken,
            tags:
            [
                new(ScalarPath, "Int", "12"),
                new("ArrayDb.Gains[5]", "Int", "17"),
                new("ArrayDb.Rows[1].Actual", "Real", "1.5"),
                new(FieldPath, "Real", "2.5"),
                new("ArrayDb.Rows[2].Target", "Real", "9.5"),
            ]);
        await using var client = new S7SymbolicClient(new S7SymbolicConnectionOptions(LoopbackAddress)
        { Port = host.Status.SymbolicPort, CertificateSha256 = host.Status.CertificateSha256 });
        await client.ConnectAsync(cancellationToken);
        var array = await client.ResolveAsync("ArrayDb.Gains", cancellationToken);
        await Assert.That(array.ArrayLengths[0]).IsEqualTo(ArraySpan);
        await client.WriteAsync(ScalarPath, NewGain, cancellationToken);
        var gain = await client.ReadAsync(new LogicalTagKey<short>(ScalarPath), cancellationToken);
        var actual = await client.ReadAsync(new LogicalTagKey<float>(FieldPath), cancellationToken);
        await Assert.That(gain).IsEqualTo(NewGain);
        await Assert.That(actual).IsEqualTo(InitialActual);
    }

    /// <summary>Verifies configuration replacement persists data and recreates the configured runtime.</summary>
    /// <param name="cancellationToken">The test cancellation token.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Timeout(30_000)]
    public async Task Configuration_Replacement_PersistsAndRecreatesRuntime(CancellationToken cancellationToken)
    {
        await using var host = await RunningSimulator.StartAsync(cancellationToken);
        var configuration = host.Status.Configuration with { Tags = [new SimulatorTag(ReplacementPath, "Bool", "True")] };
        using var response = await host.Client.PutAsJsonAsync(ConfigurationEndpoint, configuration, cancellationToken);
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        var tag = await host.Client.GetFromJsonAsync<SimulatorTag>("/api/tag?path=Simulator.Replacement", cancellationToken);
        await Assert.That(tag!.Value).IsEqualTo("True");
        var savedJson = await File.ReadAllTextAsync(host.ConfigurationPath, cancellationToken);
        var persisted = JsonSerializer.Deserialize<SimulatorConfiguration>(savedJson, FileJson);
        await Assert.That(persisted!.Tags[0].Path).IsEqualTo(ReplacementPath);
        await Assert.That(persisted.Tags[0].DataType).IsEqualTo("Bool");
    }

    /// <summary>Verifies browser requests without the explicit management header cannot mutate memory.</summary>
    /// <param name="cancellationToken">The test cancellation token.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Timeout(30_000)]
    public async Task Control_MissingClientHeader_RejectsMutation(CancellationToken cancellationToken)
    {
        await using var host = await RunningSimulator.StartAsync(cancellationToken);
        _ = host.Client.DefaultRequestHeaders.Remove("X-MockS7Plc-Client");
        using var response = await host.Client.PutAsJsonAsync("/api/memory", new SimulatorMemoryWrite(DataBlockArea, 1, 0, "FF"), cancellationToken);
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.Forbidden);
    }

    /// <summary>Verifies an occupied replacement port preserves the previous runtime and saved configuration.</summary>
    /// <param name="cancellationToken">The test cancellation token.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Timeout(30_000)]
    public async Task Configuration_OccupiedPort_RollsBackRuntimeAndPersistence(CancellationToken cancellationToken)
    {
        await using var host = await RunningSimulator.StartAsync(cancellationToken);
        using var occupied = new TcpListener(IPAddress.Loopback, 0);
        occupied.Start();
        var port = ((IPEndPoint)occupied.LocalEndpoint).Port;
        var original = await File.ReadAllTextAsync(host.ConfigurationPath, cancellationToken);
        var replacement = host.Status.Configuration with { ClassicPort = port, Tags = [new SimulatorTag(ReplacementPath, "Bool", "True")] };
        using var response = await host.Client.PutAsJsonAsync(ConfigurationEndpoint, replacement, cancellationToken);
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.Conflict);
        await Assert.That(await File.ReadAllTextAsync(host.ConfigurationPath, cancellationToken)).IsEqualTo(original);
        var tag = await host.Client.GetFromJsonAsync<SimulatorTag>("/api/tag?path=Simulator.Counter", cancellationToken);
        await Assert.That(tag!.Value).IsEqualTo("42");
        var status = await host.Client.GetFromJsonAsync<SimulatorStatus>(StatusEndpoint, cancellationToken);
        await Assert.That(status!.ClassicPort).IsEqualTo(host.Status.ClassicPort);
        await Assert.That(status.SymbolicPort).IsEqualTo(host.Status.SymbolicPort);
        using var client = new TcpClient();
        await client.ConnectAsync(IPAddress.Loopback, status!.ClassicPort, cancellationToken);
        var confirmation = await ExchangeAsync(client.GetStream(), Convert.FromHexString(ClassicConnectionRequest), cancellationToken);
        await Assert.That(confirmation[5]).IsEqualTo((byte)0xD0);
    }

    /// <summary>Verifies classic-only models expose their configured rack and slot on the live listener.</summary>
    /// <param name="cancellationToken">The test cancellation token.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Timeout(30_000)]
    public async Task ClassicModel_ExplicitRackAndSlot_AcceptsMatchingTarget(CancellationToken cancellationToken)
    {
        var connection = new SimulatorConnectionSettings { PlcType = SimulatorPlcType.S7300, Rack = 1, Slot = ProfileSlot };
        await using var host = await RunningSimulator.StartAsync(cancellationToken, connection);
        await Assert.That(host.Status.SymbolicPort).IsEqualTo(0);
        await Assert.That(host.Status.ClassicPort).IsGreaterThan(0);
        using var socket = new TcpClient();
        await socket.ConnectAsync(IPAddress.Loopback, host.Status.ClassicPort, cancellationToken);
        var confirmation = await ExchangeAsync(socket.GetStream(), Convert.FromHexString("0300001611E00000000100C1020100C2020123C0010A"), cancellationToken);
        await Assert.That(confirmation[5]).IsEqualTo((byte)0xD0);
        var setup = await ExchangeAsync(socket.GetStream(), Convert.FromHexString("0300001902F08032010000000100080000F0000001000105A0"), cancellationToken);
        var negotiatedPdu = BinaryPrimitives.ReadUInt16BigEndian(setup.AsSpan(setup.Length - sizeof(ushort)));
        await Assert.That(negotiatedPdu).IsEqualTo(ProfilePduLength);
    }

    /// <summary>Verifies an explicit TSAP is honored and an incorrect target closes the connection.</summary>
    /// <param name="cancellationToken">The test cancellation token.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Timeout(30_000)]
    public async Task ClassicModel_ExplicitTsap_RejectsWrongTarget(CancellationToken cancellationToken)
    {
        var connection = new SimulatorConnectionSettings { PlcType = SimulatorPlcType.S7300, ClassicTsap = "1234" };
        await using var host = await RunningSimulator.StartAsync(cancellationToken, connection);
        using var accepted = new TcpClient();
        await accepted.ConnectAsync(IPAddress.Loopback, host.Status.ClassicPort, cancellationToken);
        var confirmation = await ExchangeAsync(accepted.GetStream(), Convert.FromHexString("0300001611E00000000100C1020100C2021234C0010A"), cancellationToken);
        await Assert.That(confirmation[5]).IsEqualTo((byte)0xD0);
        using var rejected = new TcpClient();
        await rejected.ConnectAsync(IPAddress.Loopback, host.Status.ClassicPort, cancellationToken);
        var stream = rejected.GetStream();
        await stream.WriteAsync(Convert.FromHexString(ClassicConnectionRequest), cancellationToken);
        var received = await stream.ReadAsync(new byte[1], cancellationToken);
        await Assert.That(received).IsEqualTo(0);
    }

    /// <summary>Verifies unsupported symbolic enablement is rejected and a supported replacement persists all connection settings.</summary>
    /// <param name="cancellationToken">The test cancellation token.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Timeout(30_000)]
    public async Task Configuration_ModelChange_ValidatesAndPersistsConnection(CancellationToken cancellationToken)
    {
        var connection = new SimulatorConnectionSettings { PlcType = SimulatorPlcType.S7300, Rack = 1, Slot = ProfileSlot, CpuName = "Test CPU", OrderCode = "Test order" };
        await using var host = await RunningSimulator.StartAsync(cancellationToken, connection);
        var original = await File.ReadAllTextAsync(host.ConfigurationPath, cancellationToken);
        var unsupported = host.Status.Configuration with { Connection = connection with { EnableSymbolic = true } };
        using var rejected = await host.Client.PutAsJsonAsync(ConfigurationEndpoint, unsupported, cancellationToken);
        await Assert.That(rejected.StatusCode).IsEqualTo(HttpStatusCode.BadRequest);
        await Assert.That(await File.ReadAllTextAsync(host.ConfigurationPath, cancellationToken)).IsEqualTo(original);
        var replacement = host.Status.Configuration with { Connection = connection with { PlcType = SimulatorPlcType.S71500, EnableSymbolic = true } };
        using var accepted = await host.Client.PutAsJsonAsync(ConfigurationEndpoint, replacement, cancellationToken);
        await Assert.That(accepted.StatusCode).IsEqualTo(HttpStatusCode.OK);
        var status = await host.Client.GetFromJsonAsync<SimulatorStatus>(StatusEndpoint, cancellationToken);
        await Assert.That(status!.SymbolicPort).IsGreaterThan(0);
        var persisted = JsonSerializer.Deserialize<SimulatorConfiguration>(await File.ReadAllTextAsync(host.ConfigurationPath, cancellationToken), FileJson);
        await Assert.That(persisted!.Connection).IsEqualTo(replacement.Connection);
    }

    /// <summary>Verifies unreadable saved settings leave management available and can be repaired.</summary>
    /// <param name="savedJson">The saved file contents.</param>
    /// <param name="expectedFeedback">The detail shown to the user.</param>
    /// <param name="cancellationToken">The test cancellation token.</param>
    /// <returns>The test operation.</returns>
    [Test]
    [Arguments("{\n  broken json", "LineNumber")]
    [Arguments("null", "does not contain a configuration")]
    [Timeout(30_000)]
    public async Task Startup_InvalidJsonConfiguration_KeepsManagementAndPreservesFile(string savedJson, string expectedFeedback, CancellationToken cancellationToken)
    {
        await using var host = await RunningSimulator.StartAsync(cancellationToken, savedJson: savedJson);
        await Assert.That(host.Status.StartupError).IsNotNull();
        await Assert.That(host.Status.StartupError!).Contains(expectedFeedback);
        await Assert.That(host.Status.ClassicPort).IsEqualTo(0);
        await Assert.That(host.Status.SymbolicPort).IsEqualTo(0);
        await Assert.That(host.Status.ConfigurationPath).IsEqualTo(host.ConfigurationPath);
        await Assert.That(host.Status.HostMode).IsEqualTo("Console");
        await Assert.That(await File.ReadAllTextAsync(host.ConfigurationPath, cancellationToken)).IsEqualTo(savedJson);
        using var memory = await host.Client.GetAsync(new Uri("/api/memory?area=DataBlock&dbNumber=1&offset=0&length=1", UriKind.Relative), cancellationToken);
        await Assert.That(memory.StatusCode).IsEqualTo(HttpStatusCode.ServiceUnavailable);
        var repair = host.Status.Configuration with { ClassicPort = 0, SymbolicPort = 0 };
        using var applied = await host.Client.PutAsJsonAsync(ConfigurationEndpoint, repair, cancellationToken);
        await Assert.That(applied.StatusCode).IsEqualTo(HttpStatusCode.OK);
        var repaired = await applied.Content.ReadFromJsonAsync<SimulatorStatus>(cancellationToken);
        await Assert.That(repaired!.StartupError).IsNull();
        await Assert.That(repaired.ClassicPort).IsGreaterThan(0);
    }

    /// <summary>Verifies a blocked listener retains loaded settings and validation has no side effects.</summary>
    /// <param name="symbolic">Whether to block the symbolic listener.</param>
    /// <param name="cancellationToken">The test cancellation token.</param>
    /// <returns>The test operation.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    [Timeout(30_000)]
    public async Task Startup_BlockedPort_ReportsEndpointAndAllowsValidation(bool symbolic, CancellationToken cancellationToken)
    {
        using var blocker = new TcpListener(IPAddress.Loopback, 0);
        blocker.Start();
        var port = ((IPEndPoint)blocker.LocalEndpoint).Port;
        var configuration = SimulatorPlcProfiles.CreateConfiguration(SimulatorPlcType.S71500) with
        {
            ClassicPort = symbolic ? 0 : port,
            SymbolicPort = symbolic ? port : 0,
        };
        var json = JsonSerializer.Serialize(configuration, FileJson);
        await using var host = await RunningSimulator.StartAsync(cancellationToken, savedJson: json);
        await Assert.That(host.Status.StartupError!).Contains($"127.0.0.1:{port}");
        await Assert.That(host.Status.Configuration.ClassicPort).IsEqualTo(configuration.ClassicPort);
        await Assert.That(host.Status.Configuration.SymbolicPort).IsEqualTo(configuration.SymbolicPort);
        using var valid = await host.Client.PostAsJsonAsync("/api/validate", configuration, cancellationToken);
        await Assert.That(valid.StatusCode).IsEqualTo(HttpStatusCode.NoContent);
        using var invalid = await host.Client.PostAsJsonAsync("/api/validate", configuration with { Address = "invalid" }, cancellationToken);
        await Assert.That(invalid.StatusCode).IsEqualTo(HttpStatusCode.BadRequest);
        await Assert.That(await File.ReadAllTextAsync(host.ConfigurationPath, cancellationToken)).IsEqualTo(json);
        var status = await host.Client.GetFromJsonAsync<SimulatorStatus>(StatusEndpoint, cancellationToken);
        await Assert.That(status!.ClassicPort).IsEqualTo(0);
    }

    /// <summary>Exchanges one complete TPKT frame over the real classic TCP endpoint.</summary>
    /// <param name="stream">The connected PLC stream.</param>
    /// <param name="request">The complete TPKT request.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The complete response.</returns>
    private static async Task<byte[]> ExchangeAsync(NetworkStream stream, byte[] request, CancellationToken cancellationToken)
    {
        await stream.WriteAsync(request, cancellationToken);
        var header = new byte[TpktHeaderLength];
        await stream.ReadExactlyAsync(header, cancellationToken);
        var response = new byte[(header[2] << 8) | header[3]];
        header.CopyTo(response, 0);
        await stream.ReadExactlyAsync(response.AsMemory(TpktHeaderLength), cancellationToken);
        return response;
    }

    /// <summary>Creates a syntactically valid test endpoint used only with an injected source.</summary>
    /// <returns>The selected ADS source settings.</returns>
    private static SimulatorDataSourceSettings CreateAdsSettings() => new()
    { Mode = SimulatorDataSourceMode.BeckhoffAds, AmsNetId = "1.2.3.4.5.6", SubscriptionRoot = AdsStructurePath };

    /// <summary>An in-memory ADS stand-in that records the mapped symbol and shares values across endpoints.</summary>
    private sealed class TestAdsSource : IoT.Driver.S7PlcRx.Simulator.Symbolic.ISimulatorSymbolSource
    {
        /// <summary>The current value on the stand-in PLC.</summary>
        private float _value = InitialAdsValue;

        /// <summary>Gets the last exact ADS path sent to the stand-in.</summary>
        public string? LastMappedPath { get; private set; }

        /// <summary>Gets whether the source rejects all operations.</summary>
        public bool IsUnavailable { get; init; }

        /// <inheritdoc />
        public ValueTask<S7SymbolicValue> ReadAsync(IoT.Driver.S7PlcRx.Simulator.Symbolic.SimulatorSymbol symbol, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            CheckAvailability();
            LastMappedPath = symbol.AdsSymbol;
            return ValueTask.FromResult(new S7SymbolicValue(S7SymbolicDataType.Real, Volatile.Read(ref _value)));
        }

        /// <inheritdoc />
        public ValueTask WriteAsync(IoT.Driver.S7PlcRx.Simulator.Symbolic.SimulatorSymbol symbol, S7SymbolicValue value, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            CheckAvailability();
            LastMappedPath = symbol.AdsSymbol;
            Volatile.Write(ref _value, (float)value.Value!);
            return ValueTask.CompletedTask;
        }

        /// <summary>Rejects actions when the stand-in is unavailable.</summary>
        /// <exception cref="IOException">The simulated route is unavailable.</exception>
        private void CheckAvailability()
        {
            if (IsUnavailable)
            {
                throw new IOException("ADS unavailable in test.");
            }
        }
    }

    /// <summary>Owns an isolated real HTTP host, ephemeral PLC listeners, and a temporary configuration file.</summary>
    /// <param name="application">The running host.</param>
    /// <param name="client">The management client.</param>
    /// <param name="configurationPath">The temporary configuration path.</param>
    /// <param name="status">The initial runtime status.</param>
    [System.Diagnostics.DebuggerDisplay("Simulator {ConfigurationPath}")]
    private sealed class RunningSimulator(WebApplication application, HttpClient client, string configurationPath, SimulatorStatus status) : IAsyncDisposable
    {
        /// <summary>The configured maximum PDU length.</summary>
        private const ushort PduLength = 480;

        /// <summary>The configured DB size.</summary>
        private const int AreaSize = 64;

        /// <summary>The management request deadline.</summary>
        private const int HttpTimeoutSeconds = 15;

        /// <summary>Gets the control transport.</summary>
        public HttpClient Client { get; } = client;

        /// <summary>Gets the isolated configuration path.</summary>
        public string ConfigurationPath { get; } = configurationPath;

        /// <summary>Gets the running listener information.</summary>
        public SimulatorStatus Status { get; } = status;

        /// <summary>Starts a host without reserving shared ports or touching user configuration.</summary>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <param name="connection">Optional model and connection settings.</param>
        /// <param name="tags">Optional symbolic tag definitions for the test.</param>
        /// <param name="savedJson">Optional saved file contents for startup recovery tests.</param>
        /// <param name="dataSource">Optional data source settings.</param>
        /// <param name="createSource">An optional factory for a live source stand-in.</param>
        /// <returns>The running simulator.</returns>
        /// <exception cref="InvalidOperationException">The management endpoint returned no status.</exception>
        public static async Task<RunningSimulator> StartAsync(
            CancellationToken cancellationToken,
            SimulatorConnectionSettings? connection = null,
            SimulatorTag[]? tags = null,
            string? savedJson = null,
            SimulatorDataSourceSettings? dataSource = null,
            Func<SimulatorDataSourceSettings, IoT.Driver.S7PlcRx.Simulator.Symbolic.ISimulatorSymbolSource>? createSource = null)
        {
            var path = Path.Combine(Path.GetTempPath(), $"mock-s7-{Guid.NewGuid():N}.json");
            tags ??=
            [
                new(CounterPath, "DInt", "42"),
                new(MessagePath, "WString", "Line α"),
                new(NarrowStringPath, "String", "Cafe") { StringLength = NarrowStringCapacity },
            ];
            var configuration = new SimulatorConfiguration(
                LoopbackAddress,
                0,
                0,
                PduLength,
                [new SimulatorArea(DataBlockArea, 1, AreaSize)],
                tags) { Connection = connection ?? new SimulatorConnectionSettings(), DataSource = dataSource ?? new SimulatorDataSourceSettings() };
            await File.WriteAllTextAsync(path, savedJson ?? JsonSerializer.Serialize(configuration, FileJson), cancellationToken);
            string[] arguments = ["--management-port", "0", "--config", path];
            var app = createSource is null ? SimulatorApplication.Build(arguments) : SimulatorApplication.Build(arguments, createSource);
            try
            {
                await app.StartAsync(cancellationToken);
                var client = new HttpClient { BaseAddress = new(GetAddress(app)), Timeout = TimeSpan.FromSeconds(HttpTimeoutSeconds) };
                client.DefaultRequestHeaders.Add("X-MockS7Plc-Client", "1");
                var status = await client.GetFromJsonAsync<SimulatorStatus>(StatusEndpoint, cancellationToken) ?? throw new InvalidOperationException("The host returned no status.");
                return new(app, client, path, status);
            }
            catch
            {
                await app.DisposeAsync();
                File.Delete(path);
                throw;
            }
        }

        /// <summary>Stops all listeners before removing the isolated configuration.</summary>
        /// <returns>A task representing host disposal.</returns>
        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await application.DisposeAsync();
            File.Delete(ConfigurationPath);
        }

        /// <summary>Gets the published management address.</summary>
        /// <param name="app">The running application.</param>
        /// <returns>The management URL.</returns>
        /// <exception cref="InvalidOperationException">No management address was published.</exception>
        private static string GetAddress(WebApplication app)
        {
            using var addresses = app.Urls.GetEnumerator();
            return addresses.MoveNext() ? addresses.Current : throw new InvalidOperationException("The host published no management address.");
        }
    }
}
