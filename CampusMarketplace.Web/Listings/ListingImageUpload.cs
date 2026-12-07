using CampusMarketplace.Web.Data;

namespace CampusMarketplace.Web.Listings;

internal static class ListingImageUpload
{
    public const int MaximumImages = 5;
    private const int MaximumImageBytes = 2 * 1024 * 1024;
    public const int MaximumRequestBytes = MaximumImages * MaximumImageBytes + 1024 * 1024;

    public static async Task<(IReadOnlyList<ListingImage> Images, string? Error)> ReadAsync(
        IReadOnlyList<IFormFile> files, CancellationToken cancellationToken)
    {
        var selected = files.Where(file => file.Length != 0 || !string.IsNullOrEmpty(file.FileName)).ToList();
        if (selected.Count > MaximumImages)
        {
            return ([], $"Choose up to {MaximumImages} images.");
        }

        var images = new List<ListingImage>(selected.Count);
        foreach (var file in selected)
        {
            if (file.Length is <= 0 or > MaximumImageBytes)
            {
                return ([], "Each image must be up to 2 MB.");
            }

            var content = new byte[(int)file.Length];
            await using var stream = file.OpenReadStream();
            await stream.ReadExactlyAsync(content, cancellationToken);

            var contentType = GetContentType(content);
            if (contentType is null)
            {
                return ([], "Choose JPEG or PNG images.");
            }

            images.Add(new ListingImage { Position = images.Count, ContentType = contentType, Content = content });
        }

        return (images, null);
    }

    private static string? GetContentType(ReadOnlySpan<byte> content)
    {
        ReadOnlySpan<byte> pngHeader = [137, 80, 78, 71, 13, 10, 26, 10, 0, 0, 0, 13, 73, 72, 68, 82];
        ReadOnlySpan<byte> pngEnd = [0, 0, 0, 0, 73, 69, 78, 68, 174, 66, 96, 130];
        if (content.Length >= 57 && content.StartsWith(pngHeader) && content.EndsWith(pngEnd))
        {
            return "image/png";
        }

        ReadOnlySpan<byte> jpegHeader = [255, 216, 255];
        ReadOnlySpan<byte> jpegEnd = [255, 217];
        if (content.Length > 5 && content.StartsWith(jpegHeader) && content.EndsWith(jpegEnd))
        {
            return "image/jpeg";
        }

        return null;
    }
}
