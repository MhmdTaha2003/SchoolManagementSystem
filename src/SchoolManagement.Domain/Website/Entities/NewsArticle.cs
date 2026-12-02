using SchoolManagement.Domain.Common;

namespace SchoolManagement.Domain.Website.Entities;

/// <summary>A bilingual news article. PublishedAt records the first publication and is kept if hidden and republished.</summary>
public sealed class NewsArticle : BaseAuditableEntity
{
    public string TitleAr { get; private set; } = string.Empty;
    public string TitleEn { get; private set; } = string.Empty;
    public string BodyAr { get; private set; } = string.Empty;
    public string BodyEn { get; private set; } = string.Empty;
    public PublicationStatus Status { get; private set; }
    public DateTimeOffset? PublishedAt { get; private set; }

    private NewsArticle() { }

    public static NewsArticle Create(string titleAr, string titleEn, string bodyAr, string bodyEn, DateTimeOffset createdAt)
    {
        var article = new NewsArticle { Status = PublicationStatus.Draft, CreatedAt = createdAt };
        article.Update(titleAr, titleEn, bodyAr, bodyEn);
        return article;
    }

    public void Update(string titleAr, string titleEn, string bodyAr, string bodyEn)
    {
        TitleAr = Guard.NotBlank(titleAr, nameof(titleAr), 200);
        TitleEn = Guard.NotBlank(titleEn, nameof(titleEn), 200);
        BodyAr = Guard.NotBlank(bodyAr, nameof(bodyAr), 100_000);
        BodyEn = Guard.NotBlank(bodyEn, nameof(bodyEn), 100_000);
    }

    public void Publish(DateTimeOffset now)
    {
        Status = PublicationStatus.Published;
        PublishedAt ??= now;
    }

    public void Hide() => Status = PublicationStatus.Hidden;
}
