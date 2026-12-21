using FluentValidation;
using MediatR;
using Rexi.Application.Common;
using Rexi.Application.Common.Exceptions;
using Rexi.Application.Common.Interfaces;
using Rexi.Application.Residential;
using Rexi.Domain.Maintenance;

namespace Rexi.Application.Maintenance;

// ───────────── Proveedores ─────────────

internal static class ProviderView
{
    public static ProviderDto Of(MaintenanceProvider p) => new(p.Id, p.Name, p.Specialty, p.Contact, p.Active);

    public static async Task<Result<MaintenanceProvider>> OfComplexAsync(IMaintenanceRepository repo, IResidentialRepository complexes, ICurrentUser user, Guid complexId, Guid id, CancellationToken ct)
    {
        var access = await ComplexAccess.LoadAsync(complexes, user, complexId, ct);
        if (access.IsFailure) return Result.Failure<MaintenanceProvider>(access.Error!);
        var p = await repo.GetProviderAsync(id, ct);
        return p is null || p.ComplexId != complexId ? Result.Failure<MaintenanceProvider>(MaintenanceErrors.ProviderNotFound) : Result.Success(p);
    }
}

public sealed record ListProvidersQuery(Guid ComplexId) : IRequest<Result<IReadOnlyList<ProviderDto>>>;

public sealed class ListProvidersHandler(IMaintenanceRepository repo, IResidentialRepository complexes, ICurrentUser user)
    : IRequestHandler<ListProvidersQuery, Result<IReadOnlyList<ProviderDto>>>
{
    public async Task<Result<IReadOnlyList<ProviderDto>>> Handle(ListProvidersQuery r, CancellationToken ct)
    {
        var access = await ComplexAccess.LoadAsync(complexes, user, r.ComplexId, ct);
        return access.IsFailure
            ? Result.Failure<IReadOnlyList<ProviderDto>>(access.Error!)
            : Result.Success<IReadOnlyList<ProviderDto>>((await repo.ProvidersAsync(r.ComplexId, ct)).Select(ProviderView.Of).ToList());
    }
}

/// <summary>Crea (sin <c>Id</c>) o corrige un proveedor.</summary>
public sealed record SaveProviderCommand(Guid ComplexId, Guid? Id, string? Name, string? Specialty, string? Contact) : IRequest<Result<ProviderDto>>;

public sealed class SaveProviderValidator : AbstractValidator<SaveProviderCommand>
{
    public SaveProviderValidator()
    {
        RuleFor(x => x.Name).Must(t => !string.IsNullOrWhiteSpace(t)).WithMessage("Escribe el nombre").OverridePropertyName("name");
        RuleFor(x => x.Name).MaximumLength(120).WithMessage("Usa máximo 120 caracteres").OverridePropertyName("name");
        RuleFor(x => x.Specialty).Must(t => !string.IsNullOrWhiteSpace(t)).WithMessage("Escribe la especialidad").OverridePropertyName("specialty");
        RuleFor(x => x.Specialty).MaximumLength(80).WithMessage("Usa máximo 80 caracteres").OverridePropertyName("specialty");
        RuleFor(x => x.Contact).Must(t => !string.IsNullOrWhiteSpace(t)).WithMessage("Escribe el contacto").OverridePropertyName("contact");
        RuleFor(x => x.Contact).MaximumLength(120).WithMessage("Usa máximo 120 caracteres").OverridePropertyName("contact");
    }
}

public sealed class SaveProviderHandler(IMaintenanceRepository repo, IResidentialRepository complexes, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<SaveProviderCommand, Result<ProviderDto>>
{
    public async Task<Result<ProviderDto>> Handle(SaveProviderCommand r, CancellationToken ct)
    {
        var access = await ComplexAccess.LoadAsync(complexes, user, r.ComplexId, ct);
        if (access.IsFailure) return Result.Failure<ProviderDto>(access.Error!);
        var now = clock.GetUtcNow();
        MaintenanceProvider p;
        if (r.Id is { } id)
        {
            var found = await ProviderView.OfComplexAsync(repo, complexes, user, r.ComplexId, id, ct);
            if (found.IsFailure) return Result.Failure<ProviderDto>(found.Error!);
            p = found.Value!;
            p.Name = r.Name!.Trim();
            p.Specialty = r.Specialty!.Trim();
            p.Contact = r.Contact!.Trim();
            p.UpdatedAt = now;
        }
        else
        {
            p = new MaintenanceProvider
            {
                ComplexId = r.ComplexId, Name = r.Name!.Trim(), Specialty = r.Specialty!.Trim(), Contact = r.Contact!.Trim(), CreatedAt = now, UpdatedAt = now, CreatedBy = user.UserId,
            };
            repo.Add(p);
        }
        await repo.SaveChangesAsync(ct);
        return Result.Success(ProviderView.Of(p));
    }
}

/// <summary>Desactiva o reactiva: inactivo no sale para nuevas asignaciones y conserva su historial.</summary>
public sealed record SetProviderActiveCommand(Guid ComplexId, Guid Id, bool Active) : IRequest<Result<ProviderDto>>;

public sealed class SetProviderActiveHandler(IMaintenanceRepository repo, IResidentialRepository complexes, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<SetProviderActiveCommand, Result<ProviderDto>>
{
    public async Task<Result<ProviderDto>> Handle(SetProviderActiveCommand r, CancellationToken ct)
    {
        var found = await ProviderView.OfComplexAsync(repo, complexes, user, r.ComplexId, r.Id, ct);
        if (found.IsFailure) return Result.Failure<ProviderDto>(found.Error!);
        var p = found.Value!;
        p.Active = r.Active;
        p.UpdatedAt = clock.GetUtcNow();
        await repo.SaveChangesAsync(ct);
        return Result.Success(ProviderView.Of(p));
    }
}

// ───────────── Tareas preventivas ─────────────

internal static class TaskView
{
    public static PreventiveTaskDto Of(PreventiveTask t) =>
        new(t.Id, t.Area, t.Description, t.Every, t.Unit, t.NextDate, t.Retired ? "retired" : t.Paused ? "paused" : "active");

    public static async Task<Result<PreventiveTask>> OfComplexAsync(IMaintenanceRepository repo, IResidentialRepository complexes, ICurrentUser user, Guid complexId, Guid id, CancellationToken ct)
    {
        var access = await ComplexAccess.LoadAsync(complexes, user, complexId, ct);
        if (access.IsFailure) return Result.Failure<PreventiveTask>(access.Error!);
        var t = await repo.GetTaskAsync(id, ct);
        return t is null || t.ComplexId != complexId ? Result.Failure<PreventiveTask>(MaintenanceErrors.TaskNotFound) : Result.Success(t);
    }
}

public sealed record ListPreventiveTasksQuery(Guid ComplexId) : IRequest<Result<IReadOnlyList<PreventiveTaskDto>>>;

public sealed class ListPreventiveTasksHandler(IMaintenanceRepository repo, IResidentialRepository complexes, ICurrentUser user)
    : IRequestHandler<ListPreventiveTasksQuery, Result<IReadOnlyList<PreventiveTaskDto>>>
{
    public async Task<Result<IReadOnlyList<PreventiveTaskDto>>> Handle(ListPreventiveTasksQuery r, CancellationToken ct)
    {
        var access = await ComplexAccess.LoadAsync(complexes, user, r.ComplexId, ct);
        return access.IsFailure
            ? Result.Failure<IReadOnlyList<PreventiveTaskDto>>(access.Error!)
            : Result.Success<IReadOnlyList<PreventiveTaskDto>>((await repo.TasksAsync(r.ComplexId, ct)).Select(TaskView.Of).ToList());
    }
}

/// <summary>Crea (sin <c>Id</c>) o corrige una tarea preventiva; la próxima fecha no puede ser pasada.</summary>
public sealed record SavePreventiveTaskCommand(Guid ComplexId, Guid? Id, string? Area, string? Description, int? Every, PeriodUnit? Unit, DateOnly? NextDate)
    : IRequest<Result<PreventiveTaskDto>>;

public sealed class SavePreventiveTaskValidator : AbstractValidator<SavePreventiveTaskCommand>
{
    public SavePreventiveTaskValidator()
    {
        RuleFor(x => x.Area).Must(t => !string.IsNullOrWhiteSpace(t)).WithMessage("Escribe la zona o el activo").OverridePropertyName("area");
        RuleFor(x => x.Area).MaximumLength(100).WithMessage("Usa máximo 100 caracteres").OverridePropertyName("area");
        RuleFor(x => x.Description).Must(t => !string.IsNullOrWhiteSpace(t)).WithMessage("Describe la tarea").OverridePropertyName("description");
        RuleFor(x => x.Description).MaximumLength(500).WithMessage("Usa máximo 500 caracteres").OverridePropertyName("description");
        RuleFor(x => x.Every).Must(n => n is >= 1 and <= 365).WithMessage("Escribe un número entre 1 y 365").OverridePropertyName("every");
        RuleFor(x => x.Unit).NotNull().WithMessage("Elige días, meses o años").OverridePropertyName("unit");
        RuleFor(x => x.NextDate).NotNull().WithMessage("Elige la próxima fecha").OverridePropertyName("nextDate");
    }
}

public sealed class SavePreventiveTaskHandler(IMaintenanceRepository repo, IResidentialRepository complexes, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<SavePreventiveTaskCommand, Result<PreventiveTaskDto>>
{
    public async Task<Result<PreventiveTaskDto>> Handle(SavePreventiveTaskCommand r, CancellationToken ct)
    {
        var access = await ComplexAccess.LoadAsync(complexes, user, r.ComplexId, ct);
        if (access.IsFailure) return Result.Failure<PreventiveTaskDto>(access.Error!);
        if (r.NextDate!.Value < MaintenanceView.Today(clock)) throw MaintenanceView.Field("nextDate", "Debe ser hoy o una fecha futura");
        var now = clock.GetUtcNow();
        PreventiveTask t;
        if (r.Id is { } id)
        {
            var found = await TaskView.OfComplexAsync(repo, complexes, user, r.ComplexId, id, ct);
            if (found.IsFailure) return Result.Failure<PreventiveTaskDto>(found.Error!);
            t = found.Value!;
            if (t.Retired) return Result.Failure<PreventiveTaskDto>(MaintenanceErrors.TaskClosed);
            t.Area = r.Area!.Trim();
            t.Description = r.Description!.Trim();
            t.Every = r.Every!.Value;
            t.Unit = r.Unit!.Value;
            t.NextDate = r.NextDate.Value;
            t.UpdatedAt = now;
        }
        else
        {
            t = new PreventiveTask
            {
                ComplexId = r.ComplexId, Area = r.Area!.Trim(), Description = r.Description!.Trim(), Every = r.Every!.Value, Unit = r.Unit!.Value,
                NextDate = r.NextDate.Value, CreatedAt = now, UpdatedAt = now, CreatedBy = user.UserId,
            };
            repo.Add(t);
        }
        await repo.SaveChangesAsync(ct);
        return Result.Success(TaskView.Of(t));
    }
}

public enum PreventiveAction
{
    Pause,
    Resume,
    Retire,
}

public sealed record ChangePreventiveTaskCommand(Guid ComplexId, Guid Id, PreventiveAction Action) : IRequest<Result<PreventiveTaskDto>>;

public sealed class ChangePreventiveTaskHandler(IMaintenanceRepository repo, IResidentialRepository complexes, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<ChangePreventiveTaskCommand, Result<PreventiveTaskDto>>
{
    public async Task<Result<PreventiveTaskDto>> Handle(ChangePreventiveTaskCommand r, CancellationToken ct)
    {
        var found = await TaskView.OfComplexAsync(repo, complexes, user, r.ComplexId, r.Id, ct);
        if (found.IsFailure) return Result.Failure<PreventiveTaskDto>(found.Error!);
        var t = found.Value!;
        var now = clock.GetUtcNow();
        var ok = r.Action switch
        {
            PreventiveAction.Pause => t.Pause(now),
            PreventiveAction.Resume => t.Resume(MaintenanceView.Today(clock), now),
            _ => t.Retire(now),
        };
        if (!ok) return Result.Failure<PreventiveTaskDto>(new Error(ErrorKind.Conflict, "Esta tarea ya estaba así. Actualiza la lista."));
        await repo.SaveChangesAsync(ct);
        return Result.Success(TaskView.Of(t));
    }
}

/// <summary>
/// Lo que corre cada día: crea el ticket de cada tarea cuya fecha llegó (uno por tarea y fecha) y avisa a la administración
/// 7 días antes. Devuelve cuántos tickets creó.
/// </summary>
public sealed record RunPreventiveMaintenanceCommand : IRequest<int>;

public sealed class RunPreventiveMaintenanceHandler(IMaintenanceRepository repo, IMaintenanceNotifier notifier, TimeProvider clock)
    : IRequestHandler<RunPreventiveMaintenanceCommand, int>
{
    public const int NoticeDays = 7;

    public async Task<int> Handle(RunPreventiveMaintenanceCommand request, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var today = MaintenanceView.Today(clock);
        var created = 0;
        foreach (var task in await repo.DueTasksAsync(today, ct))
        {
            var due = task.NextDate;
            var ticket = new Ticket
            {
                ComplexId = task.ComplexId, Number = await repo.NextNumberAsync(task.ComplexId, ct), Area = task.Area, Description = task.Description,
                RequestedByName = "Mantenimiento preventivo", PreventiveTaskId = task.Id, DueDate = due, CreatedAt = now, UpdatedAt = now,
            };
            repo.Add(ticket);
            repo.Add(ticket.Created("Mantenimiento preventivo", now));
            task.Advance(today);
            task.UpdatedAt = now;
            try
            {
                // Un tick por tarea: así cada ticket toma su consecutivo y un choque de una tarea no frena a las demás.
                await repo.SaveChangesAsync(ct);
            }
            catch (ConflictException)
            {
                continue;
            }
            await notifier.CreatedAsync(ticket, ct);
            created++;
        }
        foreach (var task in await repo.UpcomingTasksAsync(today, today.AddDays(NoticeDays), ct))
        {
            task.NoticeFor = task.NextDate;
            try
            {
                await repo.SaveChangesAsync(ct);
            }
            catch (ConflictException)
            {
                continue;
            }
            await notifier.UpcomingAsync(task, ct);
        }
        return created;
    }
}
