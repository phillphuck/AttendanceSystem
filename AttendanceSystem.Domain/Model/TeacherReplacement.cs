namespace AttendanceSystem.Domain.Model;

public class TeacherReplacement
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid LessonId { get; set; }
    public Guid ReplacementTeacherId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string Reason { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;

    public Lesson Lesson { get; set; } = null!;
    public Teacher ReplacementTeacher { get; set; } = null!;

    public void Deactivate()
    {
        IsActive = false;
    }
}
