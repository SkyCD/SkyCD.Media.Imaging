using System;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace SkyCD.Media.Imaging;

[SupportedOSPlatform("macos")]
internal static class MacTiffPngConverter
{
    private const string ObjC = "/usr/lib/libobjc.A.dylib";
    private const int BitmapFileTypePng = 4;
    private static readonly Lazy<bool> AppKitLoaded = new(() =>
        NativeLibrary.TryLoad("/System/Library/Frameworks/AppKit.framework/AppKit", out _));

    internal static byte[]? TryConvert(ReadOnlyMemory<byte> tiff, long maximumPixels)
    {
        if (!AppKitLoaded.Value)
        {
            return null;
        }

        var pool = objc_autoreleasePoolPush();
        try
        {
            var data = CreateData(objc_getClass("NSData"), sel_registerName("dataWithBytes:length:"),
                tiff.ToArray(), (nuint)tiff.Length);
            var image = Send(objc_getClass("NSBitmapImageRep"), sel_registerName("imageRepWithData:"), data);
            var width = (long)Send(image, sel_registerName("pixelsWide"));
            var height = (long)Send(image, sel_registerName("pixelsHigh"));
            if (width <= 0 || height <= 0 || width > maximumPixels / height)
            {
                return null;
            }

            var properties = Send(objc_getClass("NSDictionary"), sel_registerName("dictionary"));
            var png = Send(image, sel_registerName("representationUsingType:properties:"), BitmapFileTypePng, properties);
            if (png == 0)
            {
                return null;
            }

            var bytes = new byte[checked((int)Send(png, sel_registerName("length")))];
            Marshal.Copy(Send(png, sel_registerName("bytes")), bytes, 0, bytes.Length);
            return bytes;
        }
        finally
        {
            objc_autoreleasePoolPop(pool);
        }
    }

    [DllImport(ObjC)]
    private static extern nint objc_autoreleasePoolPush();

    [DllImport(ObjC)]
    private static extern void objc_autoreleasePoolPop(nint pool);

    [DllImport(ObjC)]
    private static extern nint objc_getClass(string name);

    [DllImport(ObjC)]
    private static extern nint sel_registerName(string name);

    [DllImport(ObjC, EntryPoint = "objc_msgSend")]
    private static extern nint Send(nint receiver, nint selector);

    [DllImport(ObjC, EntryPoint = "objc_msgSend")]
    private static extern nint Send(nint receiver, nint selector, nint value);

    [DllImport(ObjC, EntryPoint = "objc_msgSend")]
    private static extern nint Send(nint receiver, nint selector, nint first, nint second);

    [DllImport(ObjC, EntryPoint = "objc_msgSend")]
    private static extern nint CreateData(nint receiver, nint selector, byte[] bytes, nuint length);
}
