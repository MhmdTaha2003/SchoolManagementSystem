using SchoolManagement.Domain.Common;

namespace SchoolManagement.Domain.Learning.Entities;

/// <summary>
/// Aggregate root: Unit → Lessons → Materials, attached to a year-specific GradeSubject.
/// Students see published content only: use <see cref="GetStudentVisibleLessons"/> (a lesson is visible only if both
/// it and its unit are Published). Unit display order uniqueness per grade subject is an Application/database rule.
/// Application must check the editor is the assigned subject teacher and that attached files are Available.
/// </summary>
public sealed class Unit : BaseEntity
{
    private readonly List<Lesson> _lessons = [];

    public Guid GradeSubjectId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public int DisplayOrder { get; private set; }
    public PublicationStatus Status { get; private set; }
    public IReadOnlyCollection<Lesson> Lessons => _lessons.OrderBy(l => l.DisplayOrder).ToList().AsReadOnly();

    private Unit() { }

    public static Unit Create(Guid gradeSubjectId, string title, string? description, int displayOrder)
    {
        Guard.That(displayOrder >= 1, "Display order starts at 1.");
        return new Unit
        {
            GradeSubjectId = Guard.NotEmpty(gradeSubjectId, nameof(gradeSubjectId)),
            Title = Guard.NotBlank(title, nameof(title), 200),
            Description = Guard.Optional(description, nameof(description), 2000),
            DisplayOrder = displayOrder,
            Status = PublicationStatus.Draft
        };
    }

    public void Update(string title, string? description)
    {
        Title = Guard.NotBlank(title, nameof(title), 200);
        Description = Guard.Optional(description, nameof(description), 2000);
    }

    public void ChangeDisplayOrder(int displayOrder)
    {
        Guard.That(displayOrder >= 1, "Display order starts at 1.");
        DisplayOrder = displayOrder;
    }

    public void Publish() => Status = PublicationStatus.Published;
    public void Hide() => Status = PublicationStatus.Hidden;
    public void RevertToDraft() => Status = PublicationStatus.Draft;

    public Lesson AddLesson(string title, string? description = null)
    {
        var lesson = new Lesson(Id, title, description, (_lessons.Count == 0 ? 0 : _lessons.Max(l => l.DisplayOrder)) + 1);
        _lessons.Add(lesson);
        return lesson;
    }

    public Lesson GetLesson(Guid lessonId)
        => _lessons.FirstOrDefault(l => l.Id == lessonId) ?? throw new DomainException("The lesson was not found in this unit.");

    public void RemoveLesson(Guid lessonId)
    {
        _lessons.Remove(GetLesson(lessonId));
        Renumber(_lessons.OrderBy(l => l.DisplayOrder).ToList());
    }

    /// <summary>Sets the order of all lessons; <paramref name="orderedLessonIds"/> must list every lesson once.</summary>
    public void ReorderLessons(IReadOnlyList<Guid> orderedLessonIds)
    {
        Guard.That(orderedLessonIds.Count == _lessons.Count && orderedLessonIds.Distinct().Count() == _lessons.Count
                   && _lessons.All(l => orderedLessonIds.Contains(l.Id)),
            "The new order must list every lesson exactly once.");
        Renumber(orderedLessonIds.Select(GetLesson).ToList());
    }

    public IReadOnlyList<Lesson> GetStudentVisibleLessons()
        => Status != PublicationStatus.Published
            ? []
            : _lessons.Where(l => l.Status == PublicationStatus.Published).OrderBy(l => l.DisplayOrder).ToList();

    private static void Renumber(List<Lesson> ordered)
    {
        for (var i = 0; i < ordered.Count; i++) ordered[i].SetOrder(i + 1);
    }
}
