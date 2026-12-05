namespace AttendanceSystem.Domain.Model;

public class Teacher
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string FullName { get; set; } = string.Empty;

    public List<Lesson> Lessons { get; set; } = new();
    public List<TeacherReplacement> Replacements { get; set; } = new();
}
