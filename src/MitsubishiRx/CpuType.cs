// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM

namespace IoT.Driver.MitsubishiRx.Reactive;

#else

namespace IoT.Driver.MitsubishiRx;

#endif

/// <summary>Defines the CpuType values.</summary>
public enum CpuType
{
    /// <summary>Represents the None option.</summary>
    None = 0,

    /// <summary>Represents the ASeries option.</summary>
    ASeries = 1,

    /// <summary>Represents the QnaSeries option.</summary>
    QnaSeries = 2,

    /// <summary>Represents the QSeries option.</summary>
    QSeries = 3,

    /// <summary>Represents the LSeries option.</summary>
    LSeries = 4,

    /// <summary>Represents the Fx3 option.</summary>
    Fx3 = 5,

    /// <summary>Represents the Fx5 option.</summary>
    Fx5 = 6,

    /// <summary>Represents the IQR option.</summary>
    IQR = 7,
}
