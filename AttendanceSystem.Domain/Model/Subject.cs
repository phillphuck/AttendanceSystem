namespace AttendanceSystem.Domain.Model;

public class Subject
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;

    public List<Lesson> Lessons { get; set; } = new();
}
