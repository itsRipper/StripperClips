# Building StripperClips

## Requirements

- Windows with Windows PowerShell 5.1
- Git with Git LFS (`git lfs install` before cloning). The asset bundles are stored in LFS, and the
  build stops if it finds LFS pointer files instead of bundles.
- .NET 10 SDK
- Internet access for the reference packages from nuget.org and nuget.sp-tushonka.com (see `NuGet.Config`)
- Fika 3.0 (`Fika.Core.dll`) for the co-op layer and the installation ZIP

The game references come from NuGet, so building the client and server does not need an SPT installation.

## Commands

```powershell
# Build and test StripperClips and the Fika co-op layer
powershell -ExecutionPolicy Bypass -File scripts\Build.ps1 -FikaCore "<path to Fika.Core.dll>"

# The same, then create the installation ZIP and its SHA-256 list in dist\
powershell -ExecutionPolicy Bypass -File scripts\Package.ps1 -FikaCore "<path to Fika.Core.dll>"
```

If Fika is installed in your SPT folder, you can pass `-SptRoot "<SPT folder>"` or set `SPT_ROOT` instead of
`-FikaCore`. Without Fika, `Build.ps1` builds and tests everything except the co-op layer.

## Projects

| Path | Output |
|---|---|
| `client` | BepInEx plugin and its reload framework (.NET 10, IL2CPP) |
| `server` | SPT server mod for the clip items and their Prapor and Peacekeeper offers (.NET 10) |
| `fika` | Fika co-op layer (.NET 10), loaded by the plugin only when Fika is installed |
| `tests/StripperClips.Tests` | Reload rules and framework tests |
| `tests/StripperClips.Fika.Tests` | Fika packet tests |

## Assets

`clips/` contains the prebuilt reload and magazine-loading animation bundles and their sidecars.
`items/` contains the three prebuilt inventory model bundles, which reference EFT shaders and cubemaps.
The build uses these files directly and needs neither the Unity Editor nor Blender.
