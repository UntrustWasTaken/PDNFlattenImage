using System.Globalization;
using System.IO;

namespace PDNFlattenImage;

internal static class PngExportSettings
{
    private static string? nextPath;

    public static string? LoadNextPath()
    {
        if (string.IsNullOrWhiteSpace(nextPath))
            return null;

        if (!ImageExporter.HasValidExtension(nextPath, ExportFormat.Png))
            return null;

        return nextPath;
    }

    public static bool SaveNextPath(string path)
    {
        try
        {
            nextPath = Path.GetFullPath(path);
            return true;
        }
        catch (ArgumentException) { return false; }
        catch (IOException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
    }

    public static void ResetNextPath()
    {
        nextPath = null;
    }

    public static string GetNextAvailablePath(string exportedPath)
    {
        string directory = Path.GetDirectoryName(Path.GetFullPath(exportedPath))!;
        string stem = Path.GetFileNameWithoutExtension(exportedPath);

        int separator = stem.LastIndexOf('_');
        long nextNumber = 1;
        string baseName = stem;

        if (separator > 0 &&
            long.TryParse(stem[(separator + 1)..],
                NumberStyles.None, CultureInfo.InvariantCulture,
                out long existingNumber))
        {
            baseName = stem[..separator];
            nextNumber = existingNumber + 1;
        }

        while (true)
        {
            if (nextNumber == long.MaxValue)
                throw new IOException("The export filename sequence has reached its limit.");

            string candidate = Path.Combine(
                directory,
                $"{baseName}_{nextNumber}.png");

            if (!File.Exists(candidate))
                return candidate;

            nextNumber++;
        }
    }
}