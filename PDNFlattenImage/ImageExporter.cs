using System.Drawing.Imaging;
using System.IO;

namespace PDNFlattenImage;

internal enum ExportFormat
{
    Png,
    Jpeg
}

internal static class ImageExporter
{
    internal const long JpegQuality = 95;

    public static bool HasValidExtension(string path, ExportFormat format)
    {
        string extension = Path.GetExtension(path);
        return format switch
        {
            ExportFormat.Png => extension.Equals(".png", StringComparison.OrdinalIgnoreCase),
            ExportFormat.Jpeg => extension.Equals(".jpg", StringComparison.OrdinalIgnoreCase)
                || extension.Equals(".jpeg", StringComparison.OrdinalIgnoreCase),
            _ => false
        };
    }

    public static void Save(Bitmap snapshot, string path, ExportFormat format, bool overwriteApproved)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        if (!HasValidExtension(path, format))
        {
            throw new ArgumentException("The file extension does not match the export format.", nameof(path));
        }

        string fullPath = Path.GetFullPath(path);
        string directory = Path.GetDirectoryName(fullPath)!;
        string temporaryPath = Path.Combine(directory, $".pdn-export-{Guid.NewGuid():N}.tmp");
        bool ownsTemporaryFile = false;

        try
        {
            // Encode completely before replacing a file. An encode failure must not
            // truncate an earlier export. The temporary file is on the same volume.
            using (var stream = new FileStream(temporaryPath, FileMode.CreateNew,
                FileAccess.Write, FileShare.None))
            {
                ownsTemporaryFile = true;
                if (format == ExportFormat.Png)
                {
                    snapshot.Save(stream, ImageFormat.Png);
                }
                else
                {
                    using Bitmap opaque = CompositeOverWhite(snapshot);
                    ImageCodecInfo codec = ImageCodecInfo.GetImageEncoders()
                        .First(c => c.FormatID == ImageFormat.Jpeg.Guid);
                    using var parameters = new EncoderParameters(1);
                    parameters.Param[0] = new EncoderParameter(Encoder.Quality, JpegQuality);
                    opaque.Save(stream, codec, parameters);
                }

                stream.Flush(flushToDisk: true);
            }

            File.Move(temporaryPath, fullPath, overwriteApproved);
            ownsTemporaryFile = false;
        }
        finally
        {
            if (ownsTemporaryFile)
            {
                try { File.Delete(temporaryPath); }
                catch (IOException) { /* Keep the original export error. */ }
                catch (UnauthorizedAccessException) { /* Keep the original export error. */ }
            }
        }
    }

    internal static unsafe Bitmap CompositeOverWhite(Bitmap source)
    {
        var result = new Bitmap(source.Width, source.Height, PixelFormat.Format24bppRgb);
        try
        {
            result.SetResolution(source.HorizontalResolution, source.VerticalResolution);
            var bounds = new Rectangle(Point.Empty, source.Size);
            var input = source.LockBits(bounds, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            try
            {
                var output = result.LockBits(bounds, ImageLockMode.WriteOnly, PixelFormat.Format24bppRgb);
                try
                {
                    for (int y = 0; y < source.Height; y++)
                    {
                        byte* src = (byte*)input.Scan0 + (nint)y * input.Stride;
                        byte* dst = (byte*)output.Scan0 + (nint)y * output.Stride;
                        for (int x = 0; x < source.Width; x++, src += 4, dst += 3)
                        {
                            int alpha = src[3];
                            int white = 255 * (255 - alpha);
                            dst[0] = (byte)((src[0] * alpha + white + 127) / 255);
                            dst[1] = (byte)((src[1] * alpha + white + 127) / 255);
                            dst[2] = (byte)((src[2] * alpha + white + 127) / 255);
                        }
                    }
                }
                finally { result.UnlockBits(output); }
            }
            finally { source.UnlockBits(input); }

            return result;
        }
        catch
        {
            result.Dispose();
            throw;
        }
    }
}
