using PdfSharp.Fonts;

namespace PVNext.Infrastructure.Reporting;

internal sealed class PlatformFallbackFontResolver : IFontResolver
{
    private const string FaceName = "PVNext.PlatformFallback";

    private static readonly string[] CandidatePaths =
    [
        "/System/Library/Fonts/Supplemental/Arial.ttf",
        "/Library/Fonts/Arial.ttf",
        "/System/Library/Fonts/Supplemental/Times New Roman.ttf",
        "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf",
        "/usr/share/fonts/truetype/liberation2/LiberationSans-Regular.ttf",
    ];

    private static readonly Lazy<byte[]> FontData = new(LoadFontData);

    private PlatformFallbackFontResolver()
    {
    }

    public static PlatformFallbackFontResolver Instance { get; } = new();

    public byte[] GetFont(string faceName)
    {
        if (!string.Equals(faceName, FaceName, StringComparison.Ordinal))
        {
            throw new ArgumentException($"Unknown font face '{faceName}'.", nameof(faceName));
        }

        return FontData.Value;
    }

    public FontResolverInfo ResolveTypeface(string familyName, bool isBold, bool isItalic) =>
        new(FaceName, mustSimulateBold: isBold, mustSimulateItalic: isItalic);

    private static byte[] LoadFontData()
    {
        foreach (var path in CandidatePaths)
        {
            if (File.Exists(path))
            {
                return File.ReadAllBytes(path);
            }
        }

        throw new InvalidOperationException(
            "No supported system font was found for PDF export. Install Arial, Times New Roman, DejaVu Sans or Liberation Sans.");
    }
}
