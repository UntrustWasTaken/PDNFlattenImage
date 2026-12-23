using PaintDotNet.Effects;
using System.Drawing.Imaging;

namespace PDNFlattenImage;

internal static class DocumentSnapshot
{
    public static unsafe Bitmap Capture(IEffectDocumentInfo document)
    {
        // Paint.NET supplies the full canvas with blend modes, opacity, and visibility
        // applied. Do not use the source layer or selection bounds for this operation.
        using var source = document.GetBitmapBgra32();
        var bitmap = new Bitmap(source.Size.Width, source.Size.Height, PixelFormat.Format32bppArgb);
        try
        {
            var resolution = source.Resolution;
            if (double.IsFinite(resolution.X) && double.IsFinite(resolution.Y)
                && resolution.X > 0 && resolution.Y > 0
                && resolution.X <= float.MaxValue && resolution.Y <= float.MaxValue)
            {
                bitmap.SetResolution((float)resolution.X, (float)resolution.Y);
            }

            var data = bitmap.LockBits(new Rectangle(Point.Empty, bitmap.Size),
                ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            try
            {
                source.CopyPixels(data.Scan0.ToPointer(), data.Stride,
                    checked((uint)((long)data.Stride * data.Height)), null);
            }
            finally
            {
                bitmap.UnlockBits(data);
            }

            return bitmap;
        }
        catch
        {
            bitmap.Dispose();
            throw;
        }
    }
}
