namespace SkyCD.Media.Imaging.Exceptions;

public sealed class ImageDecodeException : ImageRenderingException
{
    public ImageDecodeException(string subject)
        : base($"{subject} pixels could not be decoded")
    {
    }
}
