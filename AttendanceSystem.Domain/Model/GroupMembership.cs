namespace AttendanceSystem.Domain.Model;

public class GroupMembership
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid StudentId { get; set; }
    public Guid StudyGroupId { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public string? EndReason { get; set; }

    public Student Student { get; set; } = null!;
    public StudyGroup StudyGroup { get; set; } = null!;

    public bool IsActiveOn(DateOnly date)
    {
        return StartDate <= date &&
            (!EndDate.HasValue || date < EndDate.Value);
    }

    public void Finish(DateOnly endDate, string reason)
    {
        if (EndDate.HasValue)
            throw new InvalidOperationException(
                "Членство уже завершено.");

        if (endDate <= StartDate)
            throw new ArgumentException(
                "Некорректная дата исключения.");

        if (string.IsNullOrWhiteSpace(reason))
            throw new ArgumentException(
                "Необходимо указать причину.");

        EndDate = endDate;
        EndReason = reason;
    }
}
