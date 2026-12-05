using AttendanceSystem.Domain.Enums;

namespace AttendanceSystem.Domain.Model;

public class Lesson
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid StudyGroupId { get; set; }
    public Guid SubjectId { get; set; }
    public Guid TeacherId { get; set; }

    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public DateTime? ConductedAt { get; set; }

    public LessonStatus Status { get; set; } = LessonStatus.Planned;

    public StudyGroup StudyGroup { get; set; } = null!;
    public Subject Subject { get; set; } = null!;
    public Teacher Teacher { get; set; } = null!;

    public List<Attendance> Attendances { get; set; } = new();
    public List<TeacherReplacement> Replacements { get; set; } = new();

    public Guid GetActualTeacherId()
    {
        var replacement = Replacements.SingleOrDefault(r => r.IsActive);
        return replacement?.ReplacementTeacherId ?? TeacherId;
    }

    public void Conduct()
    {
        if (Status != LessonStatus.Planned)
        {
            throw new InvalidOperationException("Lesson is not planned.");
        }

        Status = LessonStatus.Conducted;
        ConductedAt = DateTime.UtcNow;
    }

    public void Cancel()
    {
        if (Status != LessonStatus.Planned)
        {
            throw new InvalidOperationException("Only planned lessons can be cancelled.");
        }

        Status = LessonStatus.Cancelled;
    }

    public void Restore()
    {
        if (Status != LessonStatus.Cancelled)
        {
            throw new InvalidOperationException("Lesson is not cancelled.");
        }

        Status = LessonStatus.Planned;
    }
}