// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using IoT.Driver.S7PlcRx.Simulator;

if (args.Contains("--windows-service", StringComparer.Ordinal))
{
    return await WindowsServiceCommands.ExecuteAsync(args).ConfigureAwait(false);
}

await using var app = SimulatorApplication.Build(args);

await app.RunAsync().ConfigureAwait(false);

return 0;
