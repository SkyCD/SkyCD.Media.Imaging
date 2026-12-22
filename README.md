[![License](https://img.shields.io/github/license/SkyCD/SkyCD.Media.Imaging?style=flat-square&label=license&color=blue&logo=opensourceinitiative&logoColor=white)](https://github.com/SkyCD/SkyCD.Media.Imaging/blob/main/LICENSE)
[![Build](https://img.shields.io/github/actions/workflow/status/SkyCD/SkyCD.Media.Imaging/ci.yml?style=flat-square&branch=main&logo=github&logoColor=white&label=build)](https://github.com/SkyCD/SkyCD.Media.Imaging/actions/workflows/ci.yml?branch=main)
[![NuGet downloads](https://img.shields.io/nuget/dt/SkyCD.Media.Imaging?style=flat-square&logo=nuget&logoColor=white&label=NuGet%20downloads)](https://www.nuget.org/packages/SkyCD.Media.Imaging)
[![.NET](https://img.shields.io/badge/dynamic/xml?url=https%3A%2F%2Fraw.githubusercontent.com%2FSkyCD%2FSkyCD.Media.Imaging%2Fmain%2Fsrc%2FSkyCD.Media.Imaging%2FSkyCD.Media.Imaging.csproj&query=%2F%2FTargetFramework%5B1%5D&label=.NET&color=512BD4&logo=dotnet&logoColor=white)](https://learn.microsoft.com/en-us/dotnet/core/versions/)

# SkyCD.Media.Imaging

SkyCD.Media.Imaging produces the small pictures a catalog shows next to its entries: the cover of an album, book or game, and the first-page thumbnail of a document. It also converts an encoded picture from one image format to another. One renderer serves every consumer, so a cover or a page is drawn the same way whichever code path asked for it.

## Why this library?

- Any project that already holds the bytes can render them. The library depends on [SkiaSharp](https://github.com/mono/SkiaSharp), its Linux native assets and [LibTiff.NET](https://github.com/BitMiracle/libtiff.net) and on nothing else, so no host application, plugin SDK or UI toolkit sits behind it (`src/SkyCD.Media.Imaging/SkyCD.Media.Imaging.csproj`).
- Encoded bytes go in and encoded bytes come back: `CoverImageRenderer.Render` returns a JPEG, `DocumentThumbnailRenderer.EncodePng` a PNG, `Convert.TryConvert` the format you asked for. Drawing happens on an in-memory surface, nothing is read from disk and nothing is cached, so the caller keeps its own storage and the stream it read from, and no decoder reaches back into it for more bytes.
- A small file can describe a canvas far larger than the cover needs, so the budget is checked before the pixels exist: `Render` and `TryConvert` compare the reported width and height against `maximumPixels` before they decode anything. `CoverImageRenderer.ScaleTo` shrinks the longest edge to the requested bound, never upscales, and never returns an edge below one pixel.

## Installation

### From the SkyCD NuGet feed

The workflow publishes the package to GitHub Packages on every push to `main` (`.github/workflows/ci.yml`, `publish` job). GitHub Packages requires a token with the `read:packages` scope even for public packages, so register the feed with your GitHub credentials:

```powershell
dotnet nuget add source https://nuget.pkg.github.com/SkyCD/index.json --name skycd
dotnet add package SkyCD.Media.Imaging
```

SkyCD consumer repositories add the feed under the source name `skycd` and list `SkyCD.Media.Imaging` in a `packageSourceMapping` entry for it, which keeps SkyCD packages on that feed and everything else on nuget.org.

The `publish` job creates a `v<version>` git tag and a GitHub release on the commit that produced each published package, so `0.1.1` is tagged `v0.1.1`. The version string comes from `<Version>0.1.1</Version>` in the library project, which the `pack` step feeds to `dotnet nuget push --skip-duplicate`. Add `--version 0.1.1` only when you know that build is on the feed, otherwise use the path below.

### From source

```powershell
git clone https://github.com/SkyCD/SkyCD.Media.Imaging
cd SkyCD.Media.Imaging
dotnet restore SkyCD.Media.Imaging.slnx --locked-mode
dotnet pack src/SkyCD.Media.Imaging --configuration Release --output artifacts
dotnet nuget add source "$(pwd)/artifacts" --name skycd-imaging-local
```

`global.json` pins `10.0.100` with `rollForward: latestFeature` and `allowPrerelease: false`. The solution uses the XML format (`SkyCD.Media.Imaging.slnx`). There are no submodules and no native build step; SkiaSharp and LibTiff.NET carry their own binaries. `--locked-mode` fails when a `packages.lock.json` would need changing, which is how the pinned dependency set is enforced.

## Usage

Types sit in three namespaces: `SkyCD.Media.Imaging` for `CoverImageRenderer`, `DocumentThumbnailRenderer` and `DocumentTextStyle`, `SkyCD.Media.Imaging.Conversion` for the converter, and `SkyCD.Media.Imaging.Exceptions` for the failures.

```csharp
using System.Threading;
using SkyCD.Media.Imaging;

// source holds the encoded bytes of an image a plugin located.
byte[] jpeg = CoverImageRenderer.Render(
    source, 240, 4_000_000, 90, "the cover", CancellationToken.None);
```

Draw and encode a blank document page:

```csharp
using SkyCD.Media.Imaging;

using var page = DocumentThumbnailRenderer.TryCreate(200); // a 200x283 A-series page
if (page is not null)
{
    page.TryDrawText("Chapter One", DocumentTextStyle.Bold);
    byte[]? png = page.EncodePng();
}
```

Convert a TIFF image to PNG:

```csharp
using SkyCD.Media.Imaging.Conversion;
using ImageConvert = SkyCD.Media.Imaging.Conversion.Convert;

byte[]? png = ImageConvert.TryConvert(tiffBytes, ImageFormat.Tiff, ImageFormat.Png);
```

- `Render` throws instead of returning null. Unrecognised container, empty dimensions, a budget overflow, decode failure, surface allocation failure and encode failure map to `UnrecognizedImageContainerException`, `EmptyImageDimensionsException`, `ImagePixelLimitExceededException`, `ImageDecodeException`, `ImageSurfaceAllocationException` and `ImageEncodeException`. All six derive from `ImageRenderingException` and carry a fixed message template with `subject` written into it verbatim.
- `TryConvert` converts the first frame and leaves its dimensions alone. It returns null for empty input, an output format other than PNG, JPEG or WebP, bytes that do not match the declared `ImageFormat`, or a pixel count above `maximumPixels`, which defaults to 16,777,216 pixels. It throws `ArgumentOutOfRangeException` for a `maximumPixels` of zero or less. TIFF input must begin with the `II*\0` or `MM\0*` magic and is decoded by LibTiff.NET on every platform; the decoder also refuses a raster above the smaller of `maximumPixels` and the `Array.MaxLength / 4` allocation cap. Output is encoded at quality 100 with transparency preserved for PNG and WebP.
- The document page reports, it does not fail. `TryCreate` returns null when the surface or the `sans-serif` typeface is unavailable, `EncodePng` returns null while `DrawnCharacters` is zero, and `TryDrawText` and `TryDrawToken` return false once the baseline passes the bottom margin (`IsFinished`) or `maxCharacters` is reached. Page metrics come from the width alone: margin `max(8, width / 12)`, font size `max(8, width / 40)`, line height `1.35` times the font size, height the width rounded to the A-series aspect.
- `Render` and `TryDrawText` take a `CancellationToken` and test it between stages, not inside Skia; `TryDrawToken` has no token. `DocumentThumbnailRenderer` is `IDisposable` and owns its surface, paints, fonts and typefaces, and it keeps the draw cursor and character count as instance state, so one page is drawn by one caller and disposed by it.

### Portable file artwork and raster resizing

```csharp
using SkyCD.Media.Imaging.Icons;
using ImageConvert = SkyCD.Media.Imaging.Conversion.Convert;

byte[]? fileIcon = FileTypeIconRenderer.RenderFileType(".pdf", 32);
byte[]? installationPackage = FileTypeIconRenderer.RenderInstallationPackage(32);
byte[]? resized = ImageConvert.TryResizeToPng(encodedImage, 64, 64, nearestNeighbor: true);
```

The icon renderer uses [Material Icon Theme](https://github.com/material-extensions/vscode-material-icon-theme) artwork from `IconifyBundle.MaterialIconTheme` and rasterizes it with Svg.Skia directly at the requested size (1–256 pixels). The resizing operation independently supports linear or nearest-neighbor sampling and enforces a decoded-pixel budget. The Material Icon Theme MIT license and the license for the file-extension associations adapted from SkyCD are included in the package.

## Testing & Quality

`.github/workflows/ci.yml`, displayed as "Imaging package", runs these commands in this order:

```sh
dotnet restore SkyCD.Media.Imaging.slnx --locked-mode
dotnet format SkyCD.Media.Imaging.slnx --verify-no-changes --no-restore --verbosity minimal
dotnet build SkyCD.Media.Imaging.slnx --configuration Release --no-restore
dotnet test SkyCD.Media.Imaging.slnx --configuration Release --no-build
dotnet pack src/SkyCD.Media.Imaging --configuration Release --no-build --output artifacts
```

- The single `package` job runs on `ubuntu-latest`, with `actions/setup-dotnet@v6` reading `global.json`. The `publish` job also runs on `ubuntu-latest`, requests `packages: write`, and installs the .NET SDK version the workflow pins; the workflow default is `permissions: contents: read`.
- On a push, `actions/upload-artifact@v7` uploads `artifacts/*.nupkg` with `if-no-files-found: error`, and the `publish` job pushes it to `https://nuget.pkg.github.com/SkyCD/index.json` with `--skip-duplicate`. This workflow has no SBOM or signing gate.
- `tests/SkyCD.Media.Imaging.Tests` sets `Nullable` to `enable` and `ImplicitUsings` to `disable`, and runs on xUnit: `xunit` 2.9.3, `xunit.runner.visualstudio` 4.0.1, `Microsoft.NET.Test.Sdk` 18.11.0, `coverlet.collector` 10.1.0. Seven `[Fact]` methods and two `[Theory]` methods with five `[InlineData]` rows give twelve cases.
- The tests assert outputs. The cover tests assert the JPEG container, the exact downscaled size, a white pixel at the origin, and two exception messages; the converter tests assert size and alpha preservation, the pixel limit boundary at 31 versus 32 pixels, and the rejection of a mismatched input format and of an unsupported output format; the document test asserts that `EncodePng` returns null before any drawing, the drawn character count, and a 200x283 PNG.
- Restore is locked: `Directory.Build.props` sets `RestorePackagesWithLockFile`, and both projects commit a `packages.lock.json` with resolved versions and content hashes, which is what `--locked-mode` checks against. The library pins `SkiaSharp` 3.119.4, `SkiaSharp.NativeAssets.Linux` 3.119.4 and `BitMiracle.LibTiff.NET` 2.4.660 in `src/SkyCD.Media.Imaging/SkyCD.Media.Imaging.csproj`.
- Formatting is enforced by `.editorconfig` through `dotnet format`. Neither `Directory.Build.props` nor the projects set `TreatWarningsAsErrors`.

## Contributing

- Report a bug at <https://github.com/SkyCD/SkyCD.Media.Imaging/issues/new> with the package version, the operating system and a minimal repro. For an app-level symptom, open the issue in the host repository `SkyCD/SkyCD`.
- Open an issue first when none covers the change, then branch from `main` as `<issue>-<short-slug>`, one issue per branch.
- Start each commit message with the issue number in brackets, for example `[12] Raise the default pixel budget for very large scans`.
- Open a pull request against `main` and start its body with `Fixes #<issue-number>: <issue title>`, listing the commands you ran from Testing & Quality.
- Run `dotnet format SkyCD.Media.Imaging.slnx --verify-no-changes` before committing, and update `<Version>` in the library project when the change should ship as a new package version.

## Third-party licenses

| Component | Role here | License | Upstream |
| --- | --- | --- | --- |
| [SkiaSharp](https://github.com/mono/SkiaSharp) | the managed raster decoding and drawing API | MIT, per the package license expression and `LICENSE.txt` | mono/SkiaSharp |
| [SkiaSharp.NativeAssets.Linux](https://github.com/mono/SkiaSharp) | `runtimes/*/native` binaries, with the Win32 and macOS asset packages pulled in transitively | MIT expression, but the binaries carry Skia and other notices (see below) | mono/SkiaSharp |
| [Skia](https://github.com/google/skia) | the C++ imaging library inside those native binaries | BSD-3-Clause, `(c) 2011 Google Inc.` | google/skia |
| [LibTiff.Net](https://github.com/BitMiracle/libtiff.net) | TIFF decoding in `Conversion/TiffDecoder.cs` | BSD-3-Clause-style, `(c) 2008-2026 Bit Miracle`, with libtiff and IJG notices | BitMiracle/libtiff.net |

The `MIT` expression on the SkiaSharp packages covers the bindings, not everything in the native binaries.
`SkiaSharp.NativeAssets.Linux` packs a `THIRD-PARTY-NOTICES.txt` that reproduces each upstream license text,
including a `skia` entry quoting `Copyright (c) 2011 Google Inc.` with BSD-style conditions, and entries for
ANGLE, HarfBuzz, ICU, libpng, libjpeg-turbo, libwebp, expat, and freetype, so MIT is not the whole story.

`BitMiracle.LibTiff.NET` records no SPDX expression; its `license.txt` grants BSD-3-Clause-style terms by Bit
Miracle and carries copyright lines for LibTIFF (Sam Leffler, Silicon Graphics) and the IJG JPEG software. This
repository ships no `THIRD-PARTY-NOTICES` file of its own, so pass the two files named above along with the
package rather than in place of them.