namespace Fancy3DBay.Application.PrintJobs;

/// <summary>Accepted model formats and cheap content checks, so a renamed executable is not stored as a model.</summary>
public static class ModelFileRules
{
    public const int HeaderLength = 512;
    private const int BinaryStlMinimumLength = 84;
    private const int MaxFileNameLength = 255;

    private static readonly Dictionary<string, string> ContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".stl"] = "model/stl",
        [".obj"] = "model/obj",
        [".3mf"] = "model/3mf",
    };

    private static readonly byte[][] ForeignSignatures =
    [
        "MZ"u8.ToArray(),
        [0x7F, (byte)'E', (byte)'L', (byte)'F'],
        "%PDF"u8.ToArray(),
        "GIF8"u8.ToArray(),
        [0x89, (byte)'P', (byte)'N', (byte)'G'],
        [0xFF, 0xD8, 0xFF],
    ];

    private static readonly byte[] ZipSignature = [(byte)'P', (byte)'K', 0x03, 0x04];

    public static string? NormalizeFileName(string? fileName)
    {
        var name = Path.GetFileName(fileName ?? string.Empty).Trim();
        name = new string([.. name.Where(c => !char.IsControl(c))]);

        return name.Length is 0 or > MaxFileNameLength ? null : name;
    }

    public static bool TryGetContentType(string extension, out string contentType) =>
        ContentTypes.TryGetValue(extension, out contentType!);

    public static bool HasValidHeader(string extension, ReadOnlySpan<byte> header)
    {
        if (header.IsEmpty)
        {
            return false;
        }

        if (extension.Equals(".3mf", StringComparison.OrdinalIgnoreCase))
        {
            return header.StartsWith(ZipSignature);
        }

        if (header.StartsWith(ZipSignature) || StartsWithForeignSignature(header))
        {
            return false;
        }

        return extension.Equals(".stl", StringComparison.OrdinalIgnoreCase)
            ? header.Length >= BinaryStlMinimumLength || StartsWithSolid(header)
            : IsText(header);
    }

    private static bool StartsWithForeignSignature(ReadOnlySpan<byte> header)
    {
        foreach (var signature in ForeignSignatures)
        {
            if (header.StartsWith(signature))
            {
                return true;
            }
        }

        return false;
    }

    private static bool StartsWithSolid(ReadOnlySpan<byte> header) =>
        header.TrimStart((byte)' ').StartsWith("solid"u8);

    private static bool IsText(ReadOnlySpan<byte> header)
    {
        foreach (var b in header)
        {
            var isControl = b < 0x20 && b is not (byte)'\t' and not (byte)'\n' and not (byte)'\r';
            if (isControl)
            {
                return false;
            }
        }

        return true;
    }
}
