
using AttendanceSystem.Domain.Model;
using AttendanceSystem.Domain.Enums;
using AttendanceSystem.Infrastructure.Data;
using AttendanceSystem.Infrastructure.Repository;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AttendanceSystem.API.Controllers;

public record LessonInput(
    Guid StudyGroupId,
    Guid SubjectId,
    Guid TeacherId,
    DateTime StartTime,
    DateTime EndTime);

public record AttendanceInput(
    Guid StudentId,
    Guid LessonId,
    AttendanceStatus Status,
    string? Comment);

public record MembershipInput(
    Guid StudentId,
    Guid StudyGroupId,
    DateOnly StartDate,
    DateOnly? EndDate,
    string? EndReason);

public record ReplacementInput(
    Guid LessonId,
    Guid ReplacementTeacherId,
    string Reason);

public record TransferInput(
    Guid StudyGroupId,
    DateOnly Date);


[Route("api/lessons")]
public class LessonsController
    : CrudController<Lesson, LessonInput>
{
    private readonly AttendanceDbContext _db;

    public LessonsController(
        IRepository<Lesson> repository,
        AttendanceDbContext db) : base(repository)
    {
        _db = db;
    }

    protected override void Apply(Lesson entity, LessonInput input)
    {
        entity.StudyGroupId = input.StudyGroupId;
        entity.SubjectId = input.SubjectId;
        entity.TeacherId = input.TeacherId;
        entity.StartTime = input.StartTime;
        entity.EndTime = input.EndTime;
    }

    protected override async Task<string?> ValidateAsync(
        Lesson entity, Lesson? previous)
    {
        if (entity.EndTime <= entity.StartTime)
            return "Invalid lesson time.";

        if (!await _db.StudyGroups.AnyAsync(x =>
            x.Id == entity.StudyGroupId))
            return "Group not found.";

        if (!await _db.Subjects.AnyAsync(x =>
            x.Id == entity.SubjectId))
            return "Subject not found.";

        if (!await _db.Teachers.AnyAsync(x =>
            x.Id == entity.TeacherId))
            return "Teacher not found.";

        if (previous != null)
        {
            if (previous.Status != LessonStatus.Planned)
                return "Only planned lessons can be edited.";

            if (await _db.Attendances.AnyAsync(x =>
                x.LessonId == previous.Id) ||
                await _db.TeacherReplacements.AnyAsync(x =>
                x.LessonId == previous.Id))
                return "Lesson already contains attendance or replacements.";
        }

        var previousId = previous?.Id ?? Guid.Empty;

        var busy = await _db.Lessons
            .Include(x => x.Replacements)
            .AsNoTracking()
            .Where(x => x.Id != previousId &&
                x.Status != LessonStatus.Cancelled &&
                x.StartTime < entity.EndTime &&
                x.EndTime > entity.StartTime)
            .ToListAsync();

        if (busy.Any(x =>
            x.GetActualTeacherId() == entity.TeacherId ||
            x.StudyGroupId == entity.StudyGroupId))
            return "Schedule conflict.";

        return null;
    }

    protected override Task<string?> CanDeleteAsync(Lesson entity)
    {
        return Task.FromResult<string?>(
            entity.Status != LessonStatus.Planned
                ? "Historical lessons cannot be deleted."
                : null);
    }

    [HttpGet("{id:guid}/roster")]
    public async Task<IActionResult> Roster(Guid id)
    {
        var lesson = await Repository.GetByIdAsync(id);

        if (lesson == null)
            return NotFound();

        var date = DateOnly.FromDateTime(lesson.StartTime);

        var students = await _db.GroupMemberships
            .Where(x => x.StudyGroupId == lesson.StudyGroupId &&
                x.StartDate <= date &&
                (x.EndDate == null || x.EndDate > date))
            .Select(x => new
            {
                x.StudentId,
                x.Student.FullName
            })
            .ToListAsync();

        return Ok(students);
    }

    [HttpPost("{id:guid}/conduct")]
    public async Task<IActionResult> Conduct(Guid id)
    {
        var lesson = await Repository.GetByIdAsync(id);

        if (lesson == null)
            return NotFound();

        if (lesson.Status != LessonStatus.Planned)
            return BadRequest("Lesson is not planned.");

        var date = DateOnly.FromDateTime(lesson.StartTime);

        var studentIds = await _db.GroupMemberships
            .Where(x => x.StudyGroupId == lesson.StudyGroupId &&
                x.StartDate <= date &&
                (x.EndDate == null || x.EndDate > date))
            .Select(x => x.StudentId)
            .ToListAsync();

        var markedIds = await _db.Attendances
            .Where(x => x.LessonId == id &&
                x.Status != AttendanceStatus.NotMarked)
            .Select(x => x.StudentId)
            .ToListAsync();

        if (studentIds.Except(markedIds).Any())
            return BadRequest("Attendance is incomplete.");

        lesson.Conduct();
        await Repository.UpdateAsync(lesson);

        return NoContent();
    }

    [HttpPost("{id:guid}/cancel")]
    public async Task<IActionResult> Cancel(Guid id)
    {
        var lesson = await Repository.GetByIdAsync(id);

        if (lesson == null)
            return NotFound();

        if (lesson.Status != LessonStatus.Planned)
            return BadRequest("Lesson is not planned.");

        lesson.Cancel();
        await Repository.UpdateAsync(lesson);

        return NoContent();
    }

    [HttpPost("{id:guid}/restore")]
    public async Task<IActionResult> Restore(Guid id)
    {
        var lesson = await Repository.GetByIdAsync(id);

        if (lesson == null)
            return NotFound();

        if (lesson.Status != LessonStatus.Cancelled)
            return BadRequest("Lesson is not cancelled.");

        await _db.Entry(lesson)
            .Collection(x => x.Replacements).LoadAsync();

        var teacherId = lesson.GetActualTeacherId();

        var busy = await _db.Lessons
            .Include(x => x.Replacements)
            .AsNoTracking()
            .Where(x => x.Id != id &&
                x.Status != LessonStatus.Cancelled &&
                x.StartTime < lesson.EndTime &&
                x.EndTime > lesson.StartTime)
            .ToListAsync();

        if (busy.Any(x =>
            x.GetActualTeacherId() == teacherId ||
            x.StudyGroupId == lesson.StudyGroupId))
            return Conflict("Schedule conflict.");

        lesson.Restore();
        await Repository.UpdateAsync(lesson);

        return NoContent();
    }
}


[Route("api/attendances")]
public class AttendancesController
    : CrudController<Attendance, AttendanceInput>
{
    private readonly AttendanceDbContext _db;

    public AttendancesController(
        IRepository<Attendance> repository,
        AttendanceDbContext db) : base(repository)
    {
        _db = db;
    }

    protected override void Apply(
        Attendance entity, AttendanceInput input)
    {
        entity.StudentId = input.StudentId;
        entity.LessonId = input.LessonId;
        entity.Status = input.Status;
        entity.Comment = input.Comment;
    }

    protected override async Task<string?> ValidateAsync(
        Attendance entity, Attendance? previous)
    {
        if (!Enum.IsDefined(entity.Status))
            return "Invalid attendance status.";

        if (previous != null &&
            (previous.StudentId != entity.StudentId ||
             previous.LessonId != entity.LessonId))
            return "Attendance references cannot be changed.";

        var lesson = await _db.Lessons.FindAsync(entity.LessonId);

        if (lesson == null)
            return "Lesson not found.";

        if (lesson.Status == LessonStatus.Cancelled)
            return "Lesson is cancelled.";

        if (lesson.Status == LessonStatus.Conducted &&
            entity.Status == AttendanceStatus.NotMarked)
            return "Conducted lesson requires attendance.";

        var date = DateOnly.FromDateTime(lesson.StartTime);

        var belongs = await _db.GroupMemberships.AnyAsync(x =>
            x.StudentId == entity.StudentId &&
            x.StudyGroupId == lesson.StudyGroupId &&
            x.StartDate <= date &&
            (x.EndDate == null || x.EndDate > date));

        if (!belongs)
            return "Student does not belong to this group.";

        return null;
    }

    protected override async Task<string?> CanDeleteAsync(
        Attendance entity)
    {
        var lesson = await _db.Lessons.FindAsync(entity.LessonId);

        return lesson?.Status == LessonStatus.Planned
            ? null
            : "Historical attendance cannot be deleted.";
    }
}


[Route("api/groupmemberships")]
public class GroupMembershipsController
    : CrudController<GroupMembership, MembershipInput>
{
    private readonly AttendanceDbContext _db;

    public GroupMembershipsController(
        IRepository<GroupMembership> repository,
        AttendanceDbContext db) : base(repository)
    {
        _db = db;
    }

    protected override void Apply(
        GroupMembership entity, MembershipInput input)
    {
        entity.StudentId = input.StudentId;
        entity.StudyGroupId = input.StudyGroupId;
        entity.StartDate = input.StartDate;
        entity.EndDate = input.EndDate;
        entity.EndReason = input.EndReason;
    }

    protected override async Task<string?> ValidateAsync(
        GroupMembership entity, GroupMembership? previous)
    {
        if (entity.EndDate.HasValue &&
            entity.EndDate.Value <= entity.StartDate)
            return "Invalid membership dates.";

        if (entity.EndDate.HasValue &&
            string.IsNullOrWhiteSpace(entity.EndReason))
            return "Exclusion reason is required.";

        if (previous != null)
        {
            if (previous.EndDate.HasValue)
                return "Historical membership cannot be edited.";

            if (previous.StudentId != entity.StudentId ||
                previous.StudyGroupId != entity.StudyGroupId ||
                previous.StartDate != entity.StartDate)
                return "Membership references cannot be changed.";
        }

        var previousId = previous?.Id ?? Guid.Empty;

        var memberships = await _db.GroupMemberships
            .AsNoTracking()
            .Where(x => x.StudentId == entity.StudentId &&
                x.Id != previousId)
            .ToListAsync();

        if (memberships.Any(x =>
            (!x.EndDate.HasValue ||
                x.EndDate.Value > entity.StartDate) &&
            (!entity.EndDate.HasValue ||
                entity.EndDate.Value > x.StartDate)))
            return "Membership periods overlap.";

        var historicalLessons = await _db.Lessons
            .AsNoTracking()
            .Where(x => x.StudyGroupId == entity.StudyGroupId &&
                (x.Status == LessonStatus.Conducted ||
                 x.Attendances.Any(a =>
                     a.StudentId == entity.StudentId)))
            .ToListAsync();

        foreach (var lesson in historicalLessons)
        {
            var date = DateOnly.FromDateTime(lesson.StartTime);

            var oldValue = previous?.IsActiveOn(date) ?? false;
            var newValue = entity.IsActiveOn(date);

            if (oldValue != newValue)
                return "Change affects historical attendance.";
        }

        return null;
    }

    protected override Task<string?> CanDeleteAsync(
        GroupMembership entity)
    {
        return Task.FromResult<string?>(
            "Finish membership instead of deleting history.");
    }

    [HttpPost("{id:guid}/transfer")]
    public async Task<IActionResult> Transfer(
        Guid id, TransferInput input)
    {
        var membership = await Repository.GetByIdAsync(id);

        if (membership == null)
            return NotFound();

        if (membership.EndDate.HasValue ||
            input.Date <= membership.StartDate ||
            input.StudyGroupId == membership.StudyGroupId)
            return BadRequest("Invalid transfer.");

        if (!await _db.StudyGroups.AnyAsync(x =>
            x.Id == input.StudyGroupId))
            return BadRequest("Group not found.");

        var closing = new GroupMembership
        {
            StudentId = membership.StudentId,
            StudyGroupId = membership.StudyGroupId,
            StartDate = membership.StartDate,
            EndDate = input.Date,
            EndReason = "Transfer"
        };

        var error = await ValidateAsync(closing, membership);

        if (error != null)
            return BadRequest(error);

        await using var transaction =
            await _db.Database.BeginTransactionAsync();

        membership.Finish(input.Date, "Transfer");
        await Repository.UpdateAsync(membership);

        var next = new GroupMembership
        {
            StudentId = membership.StudentId,
            StudyGroupId = input.StudyGroupId,
            StartDate = input.Date
        };

        error = await ValidateAsync(next, null);

        if (error != null)
        {
            await transaction.RollbackAsync();
            return BadRequest(error);
        }

        await Repository.AddAsync(next);
        await transaction.CommitAsync();

        return Ok(next);
    }
}


[Route("api/teacherreplacements")]
public class TeacherReplacementsController
    : CrudController<TeacherReplacement, ReplacementInput>
{
    private readonly AttendanceDbContext _db;

    public TeacherReplacementsController(
        IRepository<TeacherReplacement> repository,
        AttendanceDbContext db) : base(repository)
    {
        _db = db;
    }

    protected override void Apply(
        TeacherReplacement entity, ReplacementInput input)
    {
        entity.LessonId = input.LessonId;
        entity.ReplacementTeacherId = input.ReplacementTeacherId;
        entity.Reason = input.Reason.Trim();
    }

    protected override async Task<string?> ValidateAsync(
        TeacherReplacement entity,
        TeacherReplacement? previous)
    {
        if (string.IsNullOrWhiteSpace(entity.Reason))
            return "Replacement reason is required.";

        var lesson = await _db.Lessons.FindAsync(entity.LessonId);

        if (lesson == null ||
            lesson.Status != LessonStatus.Planned)
            return "A planned lesson is required.";

        if (entity.ReplacementTeacherId == lesson.TeacherId)
            return "Teacher cannot replace themselves.";

        if (previous != null &&
            (!previous.IsActive ||
             previous.LessonId != entity.LessonId ||
             previous.ReplacementTeacherId !=
                 entity.ReplacementTeacherId))
            return "Historical replacement cannot be changed.";

        var busy = await _db.Lessons
            .Include(x => x.Replacements)
            .AsNoTracking()
            .Where(x => x.Id != entity.LessonId &&
                x.Status != LessonStatus.Cancelled &&
                x.StartTime < lesson.EndTime &&
                x.EndTime > lesson.StartTime)
            .ToListAsync();

        if (busy.Any(x =>
            x.GetActualTeacherId() ==
                entity.ReplacementTeacherId))
            return "Replacement teacher is busy.";

        return null;
    }

    protected override Task<string?> CanDeleteAsync(
        TeacherReplacement entity)
    {
        return Task.FromResult<string?>(
            "Replacement history cannot be deleted.");
    }

    [HttpPost("assign")]
    public async Task<IActionResult> Assign(ReplacementInput input)
    {
        var replacement = new TeacherReplacement();
        Apply(replacement, input);

        var error = await ValidateAsync(replacement, null);

        if (error != null)
            return BadRequest(error);

        if (!await _db.Teachers.AnyAsync(x =>
            x.Id == replacement.ReplacementTeacherId))
            return BadRequest("Teacher not found.");

        await using var transaction =
            await _db.Database.BeginTransactionAsync();

        var previous = await _db.TeacherReplacements
            .FirstOrDefaultAsync(x =>
                x.LessonId == input.LessonId && x.IsActive);

        if (previous != null)
        {
            previous.Deactivate();
            await Repository.UpdateAsync(previous);
        }

        await Repository.AddAsync(replacement);
        await transaction.CommitAsync();

        return StatusCode(201, replacement);
    }
}
