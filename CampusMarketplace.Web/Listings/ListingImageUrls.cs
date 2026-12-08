namespace CampusMarketplace.Web.Listings;

internal static class ListingImageUrls
{
    public const int MaximumImages = 5;
    public const int MaximumUrlLength = 2048;
    public const int MaximumInputLength = MaximumImages * (MaximumUrlLength + 2);

    public static bool TryNormalize(string value, out string url)
    {
        url = string.Empty;
        return value.Length <= MaximumUrlLength &&
            Uri.TryCreate(value.Trim(), UriKind.Absolute, out var parsed) &&
            parsed.Scheme == Uri.UriSchemeHttps &&
            !string.IsNullOrEmpty(parsed.Host) &&
            string.IsNullOrEmpty(parsed.UserInfo) &&
            (url = parsed.AbsoluteUri).Length <= MaximumUrlLength;
    }
}
