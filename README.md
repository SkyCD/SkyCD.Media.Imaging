# SkyCD.Media.Imaging

Shared .NET 10 imaging for SkyCD plugins, distributed through the SkyCD GitHub Packages NuGet feed.

- `CoverImageRenderer.Render` takes encoded image bytes and returns an opaque JPEG. It checks the source pixel budget before decoding and reduces the longest edge to the requested bound without upscaling.
- `DocumentThumbnailRenderer.TryCreate` creates a document page. Use `TryDrawText` with `DocumentTextStyle` to lay out text, then call `EncodePng`.

Cover rendering failures derive from `ImageRenderingException`. Each concrete exception has a fixed message template and takes only the parameters for its failure.

The main branch workflow tests, packs, and publishes the package. Update the version in the library project when preparing a new release.

Use `Convert.TryConvert` with the input and output `ImageFormat` enum values. The default input limit is 16,777,216 pixels. Pass `maximumPixels` to override it.

```csharp
using SkyCD.Media.Imaging.Conversion;
using ImageConvert = SkyCD.Media.Imaging.Conversion.Convert;

byte[]? png = ImageConvert.TryConvert(
    tiffBytes, ImageFormat.Tiff, ImageFormat.Png);
```

The converter reads TIFF, PNG, JPEG, WebP, ICO, BMP, and GIF. It writes PNG, JPEG, and WebP. It keeps the first frame's original dimensions, preserves transparency in PNG and WebP, and uses LibTiff.NET to decode TIFF on every platform.

## Source layout

- `Conversion/` contains the conversion API and TIFF decoder under `SkyCD.Media.Imaging.Conversion`.
- `Covers/` contains the cover renderer.
- `Documents/` contains document thumbnail rendering, text styles, and tokenization.
- `Exceptions/` contains shared rendering exceptions.

The published cover and document rendering types keep their `SkyCD.Media.Imaging` namespace for existing consumers.
