# SkyCD.Media.Imaging

Shared .NET 10 imaging for SkyCD plugins, distributed through the SkyCD GitHub Packages NuGet feed.

- `CoverImageRenderer.Render` takes encoded image bytes and returns an opaque JPEG. It checks the source pixel budget before decoding and reduces the longest edge to the requested bound without upscaling.
- `DocumentThumbnailRenderer.TryCreate` creates a document page. Use `TryDrawText` with `DocumentTextStyle` to lay out text, then call `EncodePng`.

Cover rendering failures derive from `ImageRenderingException`. Each concrete exception has a fixed message template and takes only the parameters for its failure.

The main branch workflow tests, packs, and publishes the package. Update the version in the library project when preparing a new release.

Use `PngTranscoder.TryConvert` to convert a supported encoded image to PNG. It keeps the first frame's original dimensions and transparency and applies the supplied pixel limit. It decodes TIFF with LibTiff.NET on every platform and uses SkiaSharp for PNG encoding.
