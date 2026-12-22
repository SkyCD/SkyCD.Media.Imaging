// Extension associations adapted from SkyCD (BSD-2-Clause, Copyright (c) 2004, MekDrop).
using System;
using IconifyBundle;
using SkiaSharp;
using Svg.Skia;

namespace SkyCD.Media.Imaging.Icons;

/// <summary>Renders Material Icon Theme file-type artwork into transparent PNG images.</summary>
public static class FileTypeIconRenderer
{
    private const int DefaultPixelSize = 16;

    /// <summary>Renders an icon for a file extension, or a generic document icon for an unknown extension.</summary>
    public static byte[]? RenderFileType(string? extension, int pixelSize = DefaultPixelSize)
    {
        var normalized = (extension ?? string.Empty).Trim().TrimStart('.').ToLowerInvariant();
        return RenderPng(GetFileTypeIcon(normalized), pixelSize);
    }

    /// <summary>Renders the installation package icon as PNG.</summary>
    public static byte[]? RenderInstallationPackage(int pixelSize = DefaultPixelSize) =>
        RenderPng(MaterialIconTheme.Installation, pixelSize);

    private static Icon GetFileTypeIcon(string extension) => extension switch
    {
        "pdf" => MaterialIconTheme.Pdf,
        "doc" or "docx" or "odt" or "rtf" or "pages" => MaterialIconTheme.Word,
        "xls" or "xlsx" or "csv" or "tsv" or "ods" or "numbers" => MaterialIconTheme.Table,
        "ppt" or "pptx" or "odp" or "key" => MaterialIconTheme.Powerpoint,
        "md" or "markdown" => MaterialIconTheme.Markdown,
        "readme" or "nfo" => MaterialIconTheme.Markdown,
        "log" => MaterialIconTheme.Log,
        "cs" or "csproj" => MaterialIconTheme.Csharp,
        "fs" => MaterialIconTheme.Fsharp,
        "vb" or "sln" or "vbproj" => MaterialIconTheme.Visualstudio,
        "js" or "jsx" or "mjs" => MaterialIconTheme.Javascript,
        "ts" or "tsx" => MaterialIconTheme.Typescript,
        "html" or "htm" => MaterialIconTheme.Html,
        "xml" => MaterialIconTheme.Xml,
        "css" => MaterialIconTheme.Css,
        "scss" or "sass" => MaterialIconTheme.Sass,
        "yaml" or "yml" => MaterialIconTheme.Yaml,
        "toml" => MaterialIconTheme.Toml,
        // The JSON glyph in this pack version has an invalid viewport; use the configuration glyph.
        "json" or "ini" or "config" => MaterialIconTheme.Settings,
        "py" or "pyw" => MaterialIconTheme.Python,
        "java" => MaterialIconTheme.Java,
        "php" => MaterialIconTheme.Php,
        "swift" => MaterialIconTheme.Swift,
        "rb" => MaterialIconTheme.Ruby,
        "go" => MaterialIconTheme.Go,
        "rs" => MaterialIconTheme.Rust,
        "sh" or "bat" or "cmd" or "ps1" or "psm1" => MaterialIconTheme.Console,
        "mp3" or "wav" or "aac" or "ogg" or "flac" or "m4a" or "wma" or "mid" or "midi" or "pls" or "m3u" or "xspf" => MaterialIconTheme.Audio,
        "mp4" or "mkv" or "avi" or "wmv" or "mov" or "webm" or "mpg" or "mpeg" or "3gp" or "m4v" => MaterialIconTheme.Video,
        "png" or "jpg" or "jpeg" or "gif" or "bmp" or "svg" or "ico" or "webp" or "tiff" or "psd" or "ai" or "raw" => MaterialIconTheme.Image,
        "iso" or "img" or "vhd" or "vhdx" or "bin" or "cue" or "dmg" => MaterialIconTheme.Disc,
        "exe" or "com" => MaterialIconTheme.Exe,
        "msi" => MaterialIconTheme.Installation,
        "dll" or "sys" or "so" or "dylib" => MaterialIconTheme.Dll,
        "db" or "sqlite" or "sqlite3" or "mdb" or "accdb" or "sql" or "dbf" => MaterialIconTheme.Database,
        "ttf" or "otf" or "woff" or "woff2" or "eot" => MaterialIconTheme.Font,
        "zip" or "7z" or "rar" or "tar" or "gz" or "bz2" or "xz" or "cab" or "tgz" => MaterialIconTheme.Zip,
        _ => MaterialIconTheme.Document
    };

    private static byte[]? RenderPng(Icon icon, int pixelSize)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(pixelSize, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(pixelSize, 256);

        using var svg = new SKSvg();
        using var stream = icon.OpenStream();
        var picture = svg.Load(stream);
        if (picture is null || picture.CullRect.IsEmpty)
        {
            return null;
        }

        var bounds = picture.CullRect;
        var scale = pixelSize / Math.Max(bounds.Width, bounds.Height);
        using var bitmap = new SKBitmap(new SKImageInfo(pixelSize, pixelSize));
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.Transparent);
        canvas.Translate((pixelSize - bounds.Width * scale) / 2, (pixelSize - bounds.Height * scale) / 2);
        canvas.Scale(scale);
        canvas.Translate(-bounds.Left, -bounds.Top);
        canvas.DrawPicture(picture);
        canvas.Flush();

        using var encoded = bitmap.Encode(SKEncodedImageFormat.Png, 100);
        return encoded?.ToArray();
    }
}
