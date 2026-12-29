using FluentValidation;
using MediatR;
using Rexi.Application.Common;
using Rexi.Application.Common.Exceptions;
using Rexi.Application.Common.Interfaces;
using Rexi.Application.Finance;
using Rexi.Application.Pqrs;
using Rexi.Application.Residential;
using Rexi.Application.Residential.Residents;
using Rexi.Domain.Knowledge;
using ValidationException = Rexi.Application.Common.Exceptions.ValidationException;

namespace Rexi.Application.Knowledge;

// Biblioteca de documentos del conjunto (openspec/changes/chatbot-reglamento; *Supuesto* hasta que el CEO apruebe el alcance).

internal static class DocumentView
{
    public static DocumentRowDto Row(KnowledgeDocument d)
    {
        var v = d.CurrentVersion ?? d.Versions.OrderByDescending(x => x.UploadedAt).First();
        return new DocumentRowDto(d.Id, d.Title, d.Kind, v.Label, v.EffectiveFrom, v.FileName, v.SizeBytes, v.UploadedAt, d.Retired, d.Versions.Count, v.Index);
    }

    public static DocumentDetailDto Detail(KnowledgeDocument d) =>
        new(Row(d), d.Versions.OrderByDescending(v => v.UploadedAt).Select(v => new DocumentVersionDto(v.Id, v.Label, v.EffectiveFrom, v.FileName, v.SizeBytes, v.UploadedAt, v.UploadedBy, v.Current, v.Index)).ToList());

    public static async Task<Result<KnowledgeDocument>> OfComplexAsync(IKnowledgeRepository repo, IResidentialRepository complexes, ICurrentUser user, Guid complexId, Guid id, CancellationToken ct)
    {
        var access = await ComplexAccess.LoadAsync(complexes, user, complexId, ct);
        if (access.IsFailure) return Result.Failure<KnowledgeDocument>(access.Error!);
        var d = await repo.GetAsync(id, ct);
        return d is null || d.ComplexId != complexId ? Result.Failure<KnowledgeDocument>(DocumentErrors.NotFound) : Result.Success(d);
    }

    /// <summary>Solo se acepta un PDF de verdad: se mira el encabezado del archivo, no solo la extensión.</summary>
    public static async Task EnsurePdfAsync(Stream file, CancellationToken ct)
    {
        var head = new byte[5];
        var read = 0;
        while (read < head.Length)
        {
            var n = await file.ReadAsync(head.AsMemory(read), ct);
            if (n == 0) break;
            read += n;
        }
        if (file.CanSeek) file.Position = 0;
        if (read < 5 || head[0] != '%' || head[1] != 'P' || head[2] != 'D' || head[3] != 'F' || head[4] != '-')
            throw new ValidationException(new Dictionary<string, string[]> { ["file"] = ["El archivo no es un PDF válido"] });
    }

    public static string DisplayName(string? fileName, string title)
    {
        var name = Path.GetFileName(fileName ?? "");
        return string.IsNullOrWhiteSpace(name) ? $"{title}.pdf" : name.Length > 150 ? name[^150..] : name;
    }

    public static async Task<DocumentVersion> NewVersionAsync(
        IKnowledgeRepository repo, IStorageService storage, KnowledgeDocument doc, DocumentFileInput f, string by, DateTimeOffset now, CancellationToken ct)
    {
        await EnsurePdfAsync(f.File!, ct);
        var key = await storage.SaveAsync(f.File!, "documentos", ".pdf", ct);
        var v = new DocumentVersion
        {
            DocumentId = doc.Id, Label = f.Version!.Trim(), EffectiveFrom = f.EffectiveFrom!.Value, FileKey = key, FileName = DisplayName(f.FileName, doc.Title),
            SizeBytes = f.Length, UploadedAt = now, UploadedBy = by,
        };
        repo.Add(v);
        // Con el documento ya rastreado, EF ya lo enlazó al agregarlo: no se repite en la lista.
        if (!doc.Versions.Contains(v)) doc.Versions.Add(v);
        return v;
    }
}

public interface IDocumentFileInput
{
    string? Version { get; }
    DateOnly? EffectiveFrom { get; }
    Stream? File { get; }
    string? FileName { get; }
    long Length { get; }
}

/// <summary>Lo común de subir un documento o una versión: archivo PDF de hasta 20 MB, versión y fecha de vigencia.</summary>
public sealed record DocumentFileInput(string? Version, DateOnly? EffectiveFrom, Stream? File, string? FileName, long Length) : IDocumentFileInput;

public class DocumentFileValidator<T> : AbstractValidator<T> where T : IDocumentFileInput
{
    public DocumentFileValidator()
    {
        RuleFor(x => x.Version).Must(v => !string.IsNullOrWhiteSpace(v)).WithMessage("Escribe la versión").OverridePropertyName("version");
        RuleFor(x => x.Version).MaximumLength(20).WithMessage("Usa máximo 20 caracteres").OverridePropertyName("version");
        RuleFor(x => x.EffectiveFrom).NotNull().WithMessage("Elige desde cuándo está vigente").OverridePropertyName("effectiveFrom");
        RuleFor(x => x.File).NotNull().WithMessage("Sube el documento en PDF").OverridePropertyName("file");
        RuleFor(x => x.FileName).Must(n => string.Equals(Path.GetExtension(n ?? ""), ".pdf", StringComparison.OrdinalIgnoreCase)).When(x => x.File is not null)
            .WithMessage("Sube un archivo PDF").OverridePropertyName("file");
        RuleFor(x => x.Length).LessThanOrEqualTo(DocumentErrors.MaxBytes).WithMessage("El archivo pesa más de 20 MB").OverridePropertyName("file");
    }
}

// ───────────── Administradora ─────────────

public sealed record UploadDocumentCommand(Guid ComplexId, string? Title, DocumentKind? Kind, string? Version, DateOnly? EffectiveFrom, Stream? File, string? FileName, long Length)
    : IRequest<Result<DocumentDetailDto>>, IDocumentFileInput;

public sealed class UploadDocumentValidator : DocumentFileValidator<UploadDocumentCommand>
{
    public UploadDocumentValidator()
    {
        RuleFor(x => x.Title).Must(t => !string.IsNullOrWhiteSpace(t)).WithMessage("Escribe el título").OverridePropertyName("title");
        RuleFor(x => x.Title).MaximumLength(150).WithMessage("Usa máximo 150 caracteres").OverridePropertyName("title");
        RuleFor(x => x.Kind).Must(k => k is not null && Enum.IsDefined(k.Value)).WithMessage("Elige el tipo de documento").OverridePropertyName("kind");
    }
}

public sealed class UploadDocumentHandler(
    IKnowledgeRepository repo, IResidentialRepository complexes, IIdentityService identity, IStorageService storage, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<UploadDocumentCommand, Result<DocumentDetailDto>>
{
    public async Task<Result<DocumentDetailDto>> Handle(UploadDocumentCommand r, CancellationToken ct)
    {
        var access = await ComplexAccess.LoadAsync(complexes, user, r.ComplexId, ct);
        if (access.IsFailure) return Result.Failure<DocumentDetailDto>(access.Error!);
        var now = clock.GetUtcNow();
        var doc = new KnowledgeDocument { ComplexId = r.ComplexId, Title = r.Title!.Trim(), Kind = r.Kind!.Value, CreatedAt = now, UpdatedAt = now, CreatedBy = user.UserId };
        var by = user.UserId is { } id ? (await identity.FindByIdAsync(id, ct))?.FullName ?? "" : "";
        await DocumentView.NewVersionAsync(repo, storage, doc, new DocumentFileInput(r.Version, r.EffectiveFrom, r.File, r.FileName, r.Length), by, now, ct);
        repo.Add(doc);
        await repo.SaveChangesAsync(ct);
        return Result.Success(DocumentView.Detail(doc));
    }
}

public sealed record UploadVersionCommand(Guid ComplexId, Guid Id, string? Version, DateOnly? EffectiveFrom, Stream? File, string? FileName, long Length)
    : IRequest<Result<DocumentDetailDto>>, IDocumentFileInput;

public sealed class UploadVersionValidator : DocumentFileValidator<UploadVersionCommand>;

public sealed class UploadVersionHandler(
    IKnowledgeRepository repo, IResidentialRepository complexes, IIdentityService identity, IStorageService storage, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<UploadVersionCommand, Result<DocumentDetailDto>>
{
    public async Task<Result<DocumentDetailDto>> Handle(UploadVersionCommand r, CancellationToken ct)
    {
        var found = await DocumentView.OfComplexAsync(repo, complexes, user, r.ComplexId, r.Id, ct);
        if (found.IsFailure) return Result.Failure<DocumentDetailDto>(found.Error!);
        var doc = found.Value!;
        if (doc.Retired) return Result.Failure<DocumentDetailDto>(DocumentErrors.Retired);
        var now = clock.GetUtcNow();
        var by = user.UserId is { } id ? (await identity.FindByIdAsync(id, ct))?.FullName ?? "" : "";
        // El archivo se valida antes de tocar la versión vigente: si no sirve, la anterior sigue vigente.
        var input = new DocumentFileInput(r.Version, r.EffectiveFrom, r.File, r.FileName, r.Length);
        await DocumentView.EnsurePdfAsync(r.File!, ct);
        doc.Supersede(now);
        await DocumentView.NewVersionAsync(repo, storage, doc, input, by, now, ct);
        await repo.SaveChangesAsync(ct);
        return Result.Success(DocumentView.Detail(doc));
    }
}

/// <summary>Deshace el retiro, dentro del primer minuto.</summary>
public sealed record UndoRetireDocumentCommand(Guid ComplexId, Guid Id) : IRequest<Result>;

public sealed class UndoRetireDocumentHandler(IKnowledgeRepository repo, IResidentialRepository complexes, ICurrentUser user, TimeProvider clock) : IRequestHandler<UndoRetireDocumentCommand, Result>
{
    public async Task<Result> Handle(UndoRetireDocumentCommand r, CancellationToken ct)
    {
        var found = await DocumentView.OfComplexAsync(repo, complexes, user, r.ComplexId, r.Id, ct);
        if (found.IsFailure) return Result.Failure(found.Error!);
        if (!found.Value!.UndoRetire(clock.GetUtcNow())) return Result.Failure(DocumentErrors.CannotUndo);
        await repo.SaveChangesAsync(ct);
        return Result.Success();
    }
}

public sealed record RetireDocumentCommand(Guid ComplexId, Guid Id) : IRequest<Result>;

public sealed class RetireDocumentHandler(IKnowledgeRepository repo, IResidentialRepository complexes, ICurrentUser user, TimeProvider clock) : IRequestHandler<RetireDocumentCommand, Result>
{
    public async Task<Result> Handle(RetireDocumentCommand r, CancellationToken ct)
    {
        var found = await DocumentView.OfComplexAsync(repo, complexes, user, r.ComplexId, r.Id, ct);
        if (found.IsFailure) return Result.Failure(found.Error!);
        if (!found.Value!.Retire(clock.GetUtcNow())) return Result.Failure(DocumentErrors.AlreadyRetired);
        await repo.SaveChangesAsync(ct);
        return Result.Success();
    }
}

public sealed record ListDocumentsQuery(Guid ComplexId) : IRequest<Result<IReadOnlyList<DocumentRowDto>>>;

public sealed class ListDocumentsHandler(IKnowledgeRepository repo, IResidentialRepository complexes, ICurrentUser user) : IRequestHandler<ListDocumentsQuery, Result<IReadOnlyList<DocumentRowDto>>>
{
    public async Task<Result<IReadOnlyList<DocumentRowDto>>> Handle(ListDocumentsQuery r, CancellationToken ct)
    {
        var access = await ComplexAccess.LoadAsync(complexes, user, r.ComplexId, ct);
        if (access.IsFailure) return Result.Failure<IReadOnlyList<DocumentRowDto>>(access.Error!);
        return Result.Success<IReadOnlyList<DocumentRowDto>>((await repo.ListAsync(r.ComplexId, ct)).Select(DocumentView.Row).ToList());
    }
}

public sealed record GetDocumentQuery(Guid ComplexId, Guid Id) : IRequest<Result<DocumentDetailDto>>;

public sealed class GetDocumentHandler(IKnowledgeRepository repo, IResidentialRepository complexes, ICurrentUser user) : IRequestHandler<GetDocumentQuery, Result<DocumentDetailDto>>
{
    public async Task<Result<DocumentDetailDto>> Handle(GetDocumentQuery r, CancellationToken ct)
    {
        var d = await DocumentView.OfComplexAsync(repo, complexes, user, r.ComplexId, r.Id, ct);
        return d.IsFailure ? Result.Failure<DocumentDetailDto>(d.Error!) : Result.Success(DocumentView.Detail(d.Value!));
    }
}

/// <summary>Descarga la versión vigente, o una anterior si se pide por su id.</summary>
public sealed record DownloadDocumentQuery(Guid ComplexId, Guid Id, Guid? VersionId) : IRequest<Result<ReceiptFile>>;

public sealed class DownloadDocumentHandler(IKnowledgeRepository repo, IResidentialRepository complexes, IStorageService storage, ICurrentUser user)
    : IRequestHandler<DownloadDocumentQuery, Result<ReceiptFile>>
{
    public async Task<Result<ReceiptFile>> Handle(DownloadDocumentQuery r, CancellationToken ct)
    {
        var found = await DocumentView.OfComplexAsync(repo, complexes, user, r.ComplexId, r.Id, ct);
        if (found.IsFailure) return Result.Failure<ReceiptFile>(found.Error!);
        var d = found.Value!;
        var v = r.VersionId is { } vid ? d.Versions.FirstOrDefault(x => x.Id == vid) : d.CurrentVersion ?? d.Versions.OrderByDescending(x => x.UploadedAt).FirstOrDefault();
        if (v is null) return Result.Failure<ReceiptFile>(DocumentErrors.NotFound);
        var stream = await storage.OpenAsync(v.FileKey, ct);
        return stream is null ? Result.Failure<ReceiptFile>(DocumentErrors.NotFound) : Result.Success(new ReceiptFile(stream, "application/pdf", v.FileName));
    }
}

// ───────────── Residente ─────────────

public sealed record ListMyDocumentsQuery : IRequest<Result<IReadOnlyList<MyDocumentDto>>>;

/// <summary>Solo lo vigente y no retirado de su conjunto: nunca documentos de otros conjuntos.</summary>
public sealed class ListMyDocumentsHandler(IKnowledgeRepository repo, IResidentRepository residents, ICurrentUser user) : IRequestHandler<ListMyDocumentsQuery, Result<IReadOnlyList<MyDocumentDto>>>
{
    public async Task<Result<IReadOnlyList<MyDocumentDto>>> Handle(ListMyDocumentsQuery r, CancellationToken ct)
    {
        var complexIds = (await MyUnits.OfAsync(residents, user, ct)).Select(m => m.ComplexId).Distinct().ToList();
        if (complexIds.Count == 0) return Result.Success<IReadOnlyList<MyDocumentDto>>([]);
        var docs = await repo.ListVisibleAsync(complexIds, ct);
        return Result.Success<IReadOnlyList<MyDocumentDto>>(
            docs.Where(d => d.CurrentVersion is not null).OrderBy(d => d.Kind).ThenBy(d => d.Title)
                .Select(d => new MyDocumentDto(d.Id, d.Title, d.Kind, d.CurrentVersion!.Label, d.CurrentVersion.EffectiveFrom, d.CurrentVersion.SizeBytes)).ToList());
    }
}

public sealed record DownloadMyDocumentQuery(Guid Id) : IRequest<Result<ReceiptFile>>;

public sealed class DownloadMyDocumentHandler(IKnowledgeRepository repo, IResidentRepository residents, IStorageService storage, ICurrentUser user)
    : IRequestHandler<DownloadMyDocumentQuery, Result<ReceiptFile>>
{
    public async Task<Result<ReceiptFile>> Handle(DownloadMyDocumentQuery r, CancellationToken ct)
    {
        var complexIds = (await MyUnits.OfAsync(residents, user, ct)).Select(m => m.ComplexId).ToHashSet();
        var d = await repo.GetAsync(r.Id, ct);
        // Otro conjunto o retirado: 404, como si no existiera.
        if (d is null || d.Retired || !complexIds.Contains(d.ComplexId) || d.CurrentVersion is not { } v) return Result.Failure<ReceiptFile>(DocumentErrors.NotFound);
        var stream = await storage.OpenAsync(v.FileKey, ct);
        return stream is null ? Result.Failure<ReceiptFile>(DocumentErrors.NotFound) : Result.Success(new ReceiptFile(stream, "application/pdf", v.FileName));
    }
}
