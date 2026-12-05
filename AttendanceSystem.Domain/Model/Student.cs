namespace AttendanceSystem.Domain.Model;

public class Student
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string FullName { get; set; } = string.Empty;
    public string StudentNumber { get; set; } = string.Empty;

    public List<GroupMembership> Memberships { get; set; } = new();
    public List<Attendance> Attendances { get; set; } = new();
}
