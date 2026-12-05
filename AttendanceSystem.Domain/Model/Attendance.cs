using AttendanceSystem.Domain.Enums;

namespace AttendanceSystem.Domain.Model;

public class Attendance
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid StudentId { get; set; }
    public Guid LessonId { get; set; }

    public AttendanceStatus Status { get; set; }
        = AttendanceStatus.NotMarked;

    public string? Comment { get; set; }

    public Student Student { get; set; } = null!;
    public Lesson Lesson { get; set; } = null!;

    public void Mark(
        AttendanceStatus status,
        string? comment = null)
    {
        if (!Enum.IsDefined(status))
            throw new ArgumentException(
                "Недопустимый статус посещаемости.");

        Status = status;
        Comment = comment;
    }
}
