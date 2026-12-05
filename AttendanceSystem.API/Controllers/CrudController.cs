using AttendanceSystem.Infrastructure.Repository;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AttendanceSystem.API.Controllers;

[ApiController]
public abstract class CrudController<T, TInput> : ControllerBase
    where T : class, new()
{
    protected readonly IRepository<T> Repository;

    protected CrudController(IRepository<T> repository)
    {
        Repository = repository;
    }

    protected abstract void Apply(T entity, TInput input);

    protected virtual Task<string?> ValidateAsync(
        T entity, T? previous)
    {
        return Task.FromResult<string?>(null);
    }

    protected virtual Task<string?> CanDeleteAsync(T entity)
    {
        return Task.FromResult<string?>(null);
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        return Ok(await Repository.GetAllAsync());
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var entity = await Repository.GetByIdAsync(id);

        if (entity == null)
            return NotFound();

        return Ok(entity);
    }

    [HttpPost]
    public async Task<IActionResult> Create(TInput input)
    {
        var entity = new T();
        Apply(entity, input);

        var error = await ValidateAsync(entity, null);

        if (error != null)
            return BadRequest(error);

        try
        {
            await Repository.AddAsync(entity);
            return StatusCode(201, entity);
        }
        catch (DbUpdateException)
        {
            return Conflict("Database constraint violation.");
        }
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, TInput input)
    {
        var entity = await Repository.GetByIdAsync(id);

        if (entity == null)
            return NotFound();

        var candidate = new T();
        Apply(candidate, input);

        var error = await ValidateAsync(candidate, entity);

        if (error != null)
            return BadRequest(error);

        Apply(entity, input);

        try
        {
            await Repository.UpdateAsync(entity);
            return NoContent();
        }
        catch (DbUpdateException)
        {
            return Conflict("Database constraint violation.");
        }
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var entity = await Repository.GetByIdAsync(id);

        if (entity == null)
            return NotFound();

        var error = await CanDeleteAsync(entity);

        if (error != null)
            return Conflict(error);

        try
        {
            await Repository.DeleteAsync(id);
            return NoContent();
        }
        catch (DbUpdateException)
        {
            return Conflict("Related records prevent deletion.");
        }
    }
}