using SchoolManagement.Domain.Common;

namespace SchoolManagement.Domain.Website.Entities;

/// <summary>
/// A file shown on exactly one parent: a <see cref="WebsitePage"/> or a <see cref="NewsArticle"/>. The parent is fixed
/// at creation through the two factories, so the "exactly one parent" invariant cannot be broken afterwards.
/// A database CHECK ((WebsitePageId IS NULL) &lt;&gt; (NewsArticleId IS NULL)) must back this up. Application must check
/// the file is Available (and an image, if required).
/// </summary>
public sealed class WebsiteMedia : BaseEntity
{
    public Guid FileAssetId { get; private set; }
    public Guid? WebsitePageId { get; private set; }
    public Guid? NewsArticleId { get; private set; }
    public string? AltTextAr { get; private set; }
    public string? AltTextEn { get; private set; }

    private WebsiteMedia() { }

    public static WebsiteMedia ForPage(Guid fileAssetId, Guid websitePageId, string? altTextAr = null, string? altTextEn = null)
        => Build(fileAssetId, Guard.NotEmpty(websitePageId, nameof(websitePageId)), null, altTextAr, altTextEn);

    public static WebsiteMedia ForNewsArticle(Guid fileAssetId, Guid newsArticleId, string? altTextAr = null, string? altTextEn = null)
        => Build(fileAssetId, null, Guard.NotEmpty(newsArticleId, nameof(newsArticleId)), altTextAr, altTextEn);

    public void ChangeAltText(string? altTextAr, string? altTextEn)
    {
        AltTextAr = Guard.Optional(altTextAr, nameof(altTextAr), 300);
        AltTextEn = Guard.Optional(altTextEn, nameof(altTextEn), 300);
    }

    private static WebsiteMedia Build(Guid fileAssetId, Guid? pageId, Guid? articleId, string? altAr, string? altEn)
    {
        Guard.That(pageId.HasValue ^ articleId.HasValue, "Website media must belong to exactly one page or news article.");
        var media = new WebsiteMedia
        {
            FileAssetId = Guard.NotEmpty(fileAssetId, nameof(fileAssetId)),
            WebsitePageId = pageId,
            NewsArticleId = articleId
        };
        media.ChangeAltText(altAr, altEn);
        return media;
    }
}
