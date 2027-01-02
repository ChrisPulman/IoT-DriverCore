# MockS7Plc

MockS7Plc is a Siemens S7 communication simulator in the Siemens solution folder. It includes the existing managed and Snap7 mock library, a simulator host, and a separate CrissCross WPF desktop application.

## Run on Windows

Start the desktop application from the repository root. The build includes the console host in a companion `Host` directory.

```powershell
dotnet run --project src/MockS7Plc.Desktop
```

Choose **Start local simulator** to launch the bundled console host, then **Load from host** to view its settings. Open an existing JSON file first if you want the console to start from that file. The console window shows startup output and accepts Ctrl+C to stop.

Use **Open simulation** and **Save simulation as** to edit and share JSON configurations while offline. Use **Validate settings** with a running management host to check the draft, and **Apply to host** to save it to the connected host's configuration file and start the PLC listeners.

| Connection | Default endpoint |
| --- | --- |
| Classic S7comm over ISO-on-TCP | `127.0.0.1:102` |
| TLS S7CommPlus | `127.0.0.1:1103` |
| Desktop management API | `http://127.0.0.1:8102` |

The desktop application shows the actual ports, connection counts, read and write counts, and the symbolic TLS certificate pin. For an S7PlcRx symbolic client, set `S7SymbolicConnectionOptions.Port` and `CertificateSha256` to the values shown by the host. The host generates a fresh TLS certificate when its process starts and keeps that certificate during configuration changes.

The default configuration includes DB1, inputs, outputs, markers, timers, counters, and the symbolic tags `Simulator.Enabled`, `Simulator.Count`, and `Simulator.Message`. Open the desktop configuration to change the bind address, port numbers, PDU limit, memory layout, and initial tag values. A port of zero lets the operating system select a free port.

## PLC profiles

Select a PLC family in the configuration editor. The S7-200, S7-300, S7-400, and LOGO! 0BA8 profiles expose classic S7comm. The S7-1200, S7-1500, and Custom profiles can also expose S7CommPlus. The listener switches let you choose which supported protocols to serve.

Each profile supplies a representative CPU identity and suggested connection settings. Use **Apply family defaults** to fill the listener, protocol, and CPU fields while keeping the configured memory and tags. Common settings are available from the drop-down lists, including **Auto** for a free port and **Family default** for the PDU size. Blank rack and slot accept any classic destination. Entering a rack or slot enables matching on the classic destination, and entering a four-digit TSAP such as `0102` enables an exact match.

## Remote S7 Tag Viewer

Run the separate CrissCross WPF viewer on the Windows client.

```powershell
dotnet run --project src/MockS7Plc.Viewer
```

In the viewer, give each PLC a profile name and enter its IP address or DNS name and symbolic TCP port (1103 by default). **Discover** looks for simulators on connected IPv4 subnets. Copy the current **Symbolic TLS certificate pin** from **Load from host** in the management desktop on the simulator PC. Hosts generate a new pin when the process restarts. Paste it in the profile and select **Connect**.

Use **Add profile** to configure another simulator. Each profile keeps its own connection, search, and tag page. Switching between profiles keeps their sessions open. **Save profiles** stores connection details locally so you can reopen them later. Profiles reconnect when you select **Connect**.

Use **Search tags** on the selected profile to filter its paths. Each connection refreshes its current page and shows per-tag read errors. Select a writable tag, enter a new value, and choose **Write to tag**. The viewer sends one typed write to the selected PLC and verifies it with a readback. In Beckhoff ADS mode, a write to a mapped tag reaches the Beckhoff PLC. If a write could not be verified, check the refreshed value before writing again.

To enable the remote endpoint, use a numeric address assigned to the intended host interface and list the source IP addresses permitted to read and write. The following example shows the relevant fields to merge into an existing simulation JSON.

```json
{
  "address": "192.168.20.10",
  "symbolicPort": 1103,
  "connection": {
    "enableClassic": false,
    "enableSymbolic": true,
    "symbolicAllowedRemoteAddresses": ["192.168.20.25"],
    "enableSymbolicDiscovery": true
  }
}
```

Allow inbound TCP on the symbolic port from the listed clients in the simulator PC's firewall. For discovery, allow inbound UDP 1104 from the selected interface's local subnet. Discovery returns the address and port only. Across VLANs, routed networks, or VPNs, use the reachable IP address or DNS name directly and allow the client source address visible to the simulator. The management API remains on loopback.

## Import WinCC tags

1. Open a saved simulation, load the host settings, or work from the desktop's default draft.
2. Select **Import WinCC Excel…** and choose a WinCC `.xlsx` tag export.
3. Review the staged definitions and any row issues. Save them to a JSON file with **Save simulation as**, or apply them directly with **Apply to host**.
4. Open **Symbolic values**, select a tag, and use **Read value** or **Write value** to work with its live value.

The importer reads the **Hmi Tags** sheet. For Siemens S7 exports, it uses the `PLC tag` column. For Beckhoff OPC UA exports, it uses the string identifier after `s=` in the Beckhoff OPC UA `Address` column as the exact ADS symbol. Both row formats can appear in the same workbook. It carries over supported datatypes, PLC string capacities, and configured start values. Empty start values initialize numeric tags to zero, Boolean tags to false, and strings to empty text. HMI-only tags and duplicate paths are skipped. Existing definitions in the editor take precedence, and an import can fill a missing ADS mapping when the datatype matches.

Standalone PLC names from the export are grouped in the simulated `WinCcGlobals` data block. For example, a PLC tag named `MachineReady` becomes `WinCcGlobals.MachineReady`. The export's symbol definitions populate the symbolic store. Classic byte-addressed areas are configured separately.

### Beckhoff ADS data source

Choose **Simulation** to use the imported tags and their local values without an ADS connection. To publish live tags, choose **Beckhoff ADS**, enter the Beckhoff PLC's **AMS Net ID** and **ADS port** (`851` for the first TwinCAT 3 PLC runtime), then apply the configuration. The host machine needs an ADS router and a route to the PLC. The WinCC export's connection name is only an HMI label and does not supply the ADS endpoint. [Beckhoff ADS .NET documentation](https://infosys.beckhoff.com/content/1033/tc3_ads.net/9407515403.html)

For example, `ns=urn:BeckhoffAutomation:Ua:PLC1;s=GlobalVariables.Rig.Actuator.ActualPositionActuator` maps to the ADS symbol `GlobalVariables.Rig.Actuator.ActualPositionActuator`. The simulator publishes the same nested symbolic path over S7CommPlus. It suggests a subscription structure from repeated ADS prefixes. Confirm `GlobalVariables.Rig` for this example. The desktop also accepts `GlobalVariables.Rig.*` and uses the parent ADS structure. The host opens one subscription for that structure when the first mapped descendant is accessed. Fresh snapshots can serve compatible member reads, with direct ADS reads when a snapshot is unavailable or stale. Writes go to the exact ADS member. [Beckhoff ADS structure notifications](https://infosys.beckhoff.com/content/1033/tc3_ads.net/9407528715.html)

Tags without ADS mappings and classic S7 byte-addressed areas use local simulator values. A failed live operation reports an error to the S7 client. The desktop **Symbolic values** tab can read a mapped tag to check the route and symbol before connecting WinCC to the simulator's S7CommPlus listener.

## Windows Service

Open the **Windows service** tab in the CrissCross desktop. Select **Install service**, then **Start service**. Approve the Windows administrator prompt for each operation. The tab shows the current service state. Use **Stop service** to stop the simulator and disconnect its PLC clients.

The desktop installs the bundled host into a protected folder under Program Files and registers the service for manual startup. The bundled host requires the [.NET 10 ASP.NET Core Runtime for Windows](https://dotnet.microsoft.com/download/dotnet/10.0). After starting the service, use **Load from host** in the desktop to open its configuration. Use **Apply to host** to save your draft or imported tags to the service.

To remove the service, select **Uninstall service**, confirm, and approve the Windows administrator prompt. A running service stops before removal. The service configuration in `%PROGRAMDATA%\MockS7Plc\simulator.json` and any simulation JSON files you saved are kept. Reinstalling from this tab reuses the saved ProgramData configuration.

### Command-line deployment

For deployment without the desktop, publish a self-contained executable. A framework-dependent deployment requires the .NET 10 ASP.NET Core runtime on the service machine.

```powershell
dotnet publish src/MockS7Plc.Host -c Release -r win-x64 --self-contained
```

From an elevated PowerShell session, register the published executable with the Service Control Manager. Substitute its absolute path in the example.

```powershell
New-Service -Name MockS7Plc -DisplayName 'Mock S7 PLC Simulator' -BinaryPathName '"C:\Simulators\MockS7Plc\MockS7Plc.Host.exe"'
Start-Service MockS7Plc
```

In the desktop app, connect to the service URL and select **Load from host**. The status shows **Windows Service** and the service's active configuration file. Stop the service with `Stop-Service MockS7Plc` in an elevated PowerShell session.

The console and Windows Service use the same management endpoint by default. The host accepts `--config <file>` and `--management-port <port>` as command-line options. Console mode defaults to `%LOCALAPPDATA%\MockS7Plc\simulator.json` and service mode defaults to `%PROGRAMDATA%\MockS7Plc\simulator.json`. The service account needs write access to the selected configuration directory.

If the saved JSON or a PLC listener prevents startup, the management host reports the reason and leaves the original file available for repair. Load the host settings, correct the reported field or choose **Auto** for an occupied PLC port, validate, then apply. For a management port conflict, start the host on a free management port and enter the corresponding URL in the desktop app.

## Configuration and live values

Applying a configuration change replaces the active PLC listeners and disconnects their clients. The simulator carries over bytes in retained memory areas and live values for unchanged tag definitions. A host restart initializes memory to zero and symbols from the saved initial values. The memory and tag write controls change live values. The desktop API is available to local processes and requires the `X-MockS7Plc-Client: 1` request header.

Classic S7 memory and the symbolic tag store are independent. S7CommPlus supports browsing, reading, and writing configured symbols, including nested data-block members and entries in one-dimensional arrays. Array browse shows the declared bounds, and clients read and write the configured elements by index. Whole-array transfers, CPU program execution, physical I/O, model-specific firmware behavior, PLC authentication profiles, subscriptions, alarms, and full TIA Portal interoperability remain outside the simulator's scope.
