// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace IoT.Driver.S7PlcRx.Reactive.Enterprise;
#else
namespace IoT.Driver.S7PlcRx.Enterprise;
#endif

/// <summary>Provides high-availability PLC connectivity extensions.</summary>
public static partial class EnterpriseExtensions
{
    /// <summary>Extension members for <c>IRxS7</c>.</summary>
    /// <param name="primaryPlc">The primary PLC instance.</param>
    extension(IRxS7 primaryPlc)
    {
        /// <summary>Creates a high-availability manager using the default health-check interval.</summary>
        /// <param name="backupPlcs">The backup PLCs.</param>
        /// <returns>A high-availability PLC manager.</returns>
        public HighAvailabilityPlcManager CreateHighAvailabilityConnection(
            IList<IRxS7> backupPlcs) => new(primaryPlc, backupPlcs);

        /// <summary>Creates a high-availability manager using a specified health-check interval.</summary>
        /// <param name="backupPlcs">The backup PLCs.</param>
        /// <param name="healthCheckInterval">The health-check interval.</param>
        /// <returns>A high-availability PLC manager.</returns>
        public HighAvailabilityPlcManager CreateHighAvailabilityConnection(
            IList<IRxS7> backupPlcs,
            TimeSpan healthCheckInterval) => new(primaryPlc, backupPlcs, healthCheckInterval);
    }
}
