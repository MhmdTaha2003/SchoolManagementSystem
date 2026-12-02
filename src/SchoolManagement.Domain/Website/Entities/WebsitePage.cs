using System.Text.RegularExpressions;
using SchoolManagement.Domain.Common;

namespace SchoolManagement.Domain.Website.Entities;

/// <summary>
/// A bilingual public page. Slug is lower-case letters, digits and single hyphens; its uniqueness is a database
/// constraint. Contact info, vision and mission live in settings, not here.
/// </summary>
public sealed partial class WebsitePage : BaseEntity
{
    public string Slug { get; private set; } = string.Empty;
    public string TitleAr { get; private set; } = string.Empty;
    public string TitleEn { get; private set; } = string.Empty;
    public string ContentAr { get; private set; } = string.Empty;
    public string ContentEn { get; private set; } = string.Empty;
    public PublicationStatus Status { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    private WebsitePage() { }

    public static WebsitePage Create(string slug, string titleAr, string titleEn, string contentAr, string contentEn,
        DateTimeOffset now)
    {
        var page = new WebsitePage { Status = PublicationStatus.Draft };
        page.ChangeSlug(slug, now);
        page.Update(titleAr, titleEn, contentAr, contentEn, now);
        return page;
    }

    public void ChangeSlug(string slug, DateTimeOffset now)
    {
        var normalized = Guard.NotBlank(slug, nameof(slug), 100).ToLowerInvariant();
        Guard.That(SlugPattern().IsMatch(normalized), "The slug may contain only lower-case letters, digits and single hyphens.");
        Slug = normalized;
        UpdatedAt = now;
    }

    public void Update(string titleAr, string titleEn, string contentAr, string contentEn, DateTimeOffset now)
    {
        TitleAr = Guard.NotBlank(titleAr, nameof(titleAr), 200);
        TitleEn = Guard.NotBlank(titleEn, nameof(titleEn), 200);
        ContentAr = Guard.Text(contentAr, nameof(contentAr), 100_000);
        ContentEn = Guard.Text(contentEn, nameof(contentEn), 100_000);
        UpdatedAt = now;
    }

    public void Publish(DateTimeOffset now) { Status = PublicationStatus.Published; UpdatedAt = now; }
    public void Hide(DateTimeOffset now) { Status = PublicationStatus.Hidden; UpdatedAt = now; }

    [GeneratedRegex("^[a-z0-9]+(-[a-z0-9]+)*$")]
    private static partial Regex SlugPattern();
}
