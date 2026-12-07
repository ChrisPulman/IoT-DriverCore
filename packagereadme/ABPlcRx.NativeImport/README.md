# IoT-Driver.ABPlcRx.NativeImport

`IoT-Driver.ABPlcRx.NativeImport` is the stable IoT-Driver redistribution of the
exact [`libplctag.NativeImport` 2.0.0-alpha.12](https://www.nuget.org/packages/libplctag.NativeImport/2.0.0-alpha.12)
asset distribution used by the AB PLC drivers.

It contains the upstream managed assemblies for `net10.0` and `netstandard2.0`,
the nine upstream native runtime assets, and the upstream `build` and
`buildTransitive` MSBuild assets. Byte-identical aliases of the MSBuild files use
the stable package ID so NuGet imports them for consumers. It is intended as an
implementation dependency of `IoT-Driver.ABPlcRx` packages, rather than as an
application-facing API.

## Provenance and license

The redistributed upstream assets are unmodified and originate from
[`libplctag/libplctag.NET` commit `d77dd54f51f06cef1880de84cc07604c5a1bc141`](https://github.com/libplctag/libplctag.NET/tree/d77dd54f51f06cef1880de84cc07604c5a1bc141).
They are licensed under the [Mozilla Public License 2.0](https://www.mozilla.org/MPL/2.0/).
The package contains a third-party notice and MPL-2.0 license reference under
`third-party/libplctag.NativeImport/`.

The package does not modify, replace, or add an API to the upstream distribution.
