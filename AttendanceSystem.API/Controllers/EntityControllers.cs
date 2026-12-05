using AttendanceSystem.Domain.Model;
using AttendanceSystem.Infrastructure.Repository;
using Microsoft.AspNetCore.Mvc;

namespace AttendanceSystem.API.Controllers;

public record StudentInput(
    string FullName,
    string StudentNumber);

public record NameInput(string Name);

public record TeacherInput(string FullName);


[Route("api/students")]
public class StudentsController
    : CrudController<Student, StudentInput>
{
    public StudentsController(IRepository<Student> repository)
        : base(repository) { }

    protected override void Apply(Student entity, StudentInput input)
    {
        entity.FullName = input.FullName.Trim();
        entity.StudentNumber = input.StudentNumber.Trim();
    }

    protected override Task<string?> ValidateAsync(
        Student entity, Student? previous)
    {
        string? error =
            string.IsNullOrWhiteSpace(entity.FullName) ||
            string.IsNullOrWhiteSpace(entity.StudentNumber)
                ? "Student name and number are required."
                : null;

        return Task.FromResult(error);
    }

    protected override Task<string?> CanDeleteAsync(Student entity)
    {
        return Task.FromResult<string?>(
            "Use group membership exclusion instead.");
    }
}


[Route("api/studygroups")]
public class StudyGroupsController
    : CrudController<StudyGroup, NameInput>
{
    public StudyGroupsController(IRepository<StudyGroup> repository)
        : base(repository) { }

    protected override void Apply(StudyGroup entity, NameInput input)
    {
        entity.Name = input.Name.Trim();
    }

    protected override Task<string?> ValidateAsync(
        StudyGroup entity, StudyGroup? previous)
    {
        return Task.FromResult<string?>(
            string.IsNullOrWhiteSpace(entity.Name)
                ? "Group name is required."
                : null);
    }
}


[Route("api/teachers")]
public class TeachersController
    : CrudController<Teacher, TeacherInput>
{
    public TeachersController(IRepository<Teacher> repository)
        : base(repository) { }

    protected override void Apply(Teacher entity, TeacherInput input)
    {
        entity.FullName = input.FullName.Trim();
    }

    protected override Task<string?> ValidateAsync(
        Teacher entity, Teacher? previous)
    {
        return Task.FromResult<string?>(
            string.IsNullOrWhiteSpace(entity.FullName)
                ? "Teacher name is required."
                : null);
    }
}


[Route("api/subjects")]
public class SubjectsController
    : CrudController<Subject, NameInput>
{
    public SubjectsController(IRepository<Subject> repository)
        : base(repository) { }

    protected override void Apply(Subject entity, NameInput input)
    {
        entity.Name = input.Name.Trim();
    }

    protected override Task<string?> ValidateAsync(
        Subject entity, Subject? previous)
    {
        return Task.FromResult<string?>(
            string.IsNullOrWhiteSpace(entity.Name)
                ? "Subject name is required."
                : null);
    }
}