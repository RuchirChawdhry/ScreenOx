using System.Drawing;
using ScreenOx.Capture;

namespace ScreenOx.Output;

/// <summary>
/// Bundles an output directory with the image format (png or jpeg, never bmp) and saves
/// bitmaps under it, returning the actual relative path (extension resolved) for manifests.
/// </summary>
public sealed class CaptureSink
{
    public CaptureSink(string outDir, string? format)
    {
        OutDir = outDir;
        Format = ImageOutput.NormalizeFormat(format);
        Directory.CreateDirectory(outDir);
    }

    public string OutDir { get; }
    public string Format { get; }

    /// <summary>Saves the bitmap and returns the relative path with the resolved extension.</summary>
    public string Save(Bitmap bmp, string relPath)
    {
        ImageOutput.Save(bmp, Path.Combine(OutDir, relPath), Format);
        return ImageOutput.ResolvePath(relPath, Format).Replace('\\', '/');
    }
}
