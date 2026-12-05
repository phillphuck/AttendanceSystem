namespace AttendanceSystem.Domain.Model;

public class StudyGroup
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;

    public List<GroupMembership> Memberships { get; set; } = new();
    public List<Lesson> Lessons { get; set; } = new();
}
