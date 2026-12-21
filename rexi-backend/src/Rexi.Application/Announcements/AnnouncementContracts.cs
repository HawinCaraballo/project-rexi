using Rexi.Application.Common;
using Rexi.Domain.Announcements;

namespace Rexi.Application.Announcements;

public interface IAnnouncementRepository
{
    Task<IReadOnlyList<Announcement>> ListAsync(Guid complexId, CancellationToken ct);
    Task<Announcement?> GetAsync(Guid id, CancellationToken ct);
    void Add(Announcement announcement);

    /// <summary>Programados de todos los conjuntos cuya hora ya llegó (para el worker que los publica).</summary>
    Task<IReadOnlyList<Announcement>> DueAsync(DateTimeOffset now, CancellationToken ct);

    /// <summary>Quiénes (por usuario) abrieron cada comunicado de la lista.</summary>
    Task<ILookup<Guid, Guid>> ReadersAsync(IReadOnlyCollection<Guid> announcementIds, CancellationToken ct);
    Task<bool> WasReadAsync(Guid announcementId, Guid userId, CancellationToken ct);
    void Add(AnnouncementRead read);
    Task SaveChangesAsync(CancellationToken ct);
}

/// <summary>Avisos de comunicados. *Dato pendiente*: app y correo; hoy solo quedan en el log.</summary>
public interface IAnnouncementNotifier
{
    /// <summary>A los residentes con cuenta activa de la audiencia: se publicó un comunicado.</summary>
    Task PublishedAsync(Announcement announcement, IReadOnlyCollection<Guid> recipients, CancellationToken ct);
}

public sealed record AudienceDto(AudienceKind Kind, IReadOnlyList<Guid> TowerIds, IReadOnlyList<Guid> UnitIds, AudienceRole Role);

/// <summary>Cuántos lo reciben (cuenta activa) y cuántos no (sin cuenta o con la invitación sin aceptar).</summary>
public sealed record ReachDto(int Recipients, int WithoutAccount);

/// <summary>Fila de A6 Comunicados. <c>Audience</c> es el texto ya armado («Torre B, solo propietarios»).</summary>
public sealed record AnnouncementRowDto(
    Guid Id, string Title, AnnouncementStatus Status, DateTimeOffset Date, string Audience, DateOnly? ImportantUntil, bool Edited, int Read, int Recipients);

public sealed record NotReachedDto(Guid ResidentId, string Unit, string Account, string Name, string Relation, string Phone);

public sealed record AnnouncementDetailDto(
    Guid Id, string Title, string Body, string? Attachment, AnnouncementStatus Status, DateTimeOffset Date, AudienceDto AudienceValue,
    string Audience, DateOnly? ImportantUntil, bool Edited, string Author, int Read, int Recipients, IReadOnlyList<NotReachedDto> NotReached);

/// <summary>Lo que ve el residente: sin estado, sin audiencia y sin lecturas de otros.</summary>
public sealed record MyAnnouncementDto(Guid Id, string Title, string Body, string? Attachment, DateTimeOffset Date, DateOnly? ImportantUntil, bool Edited, bool Read);

public sealed record AnnouncementFile(Stream Content, string ContentType, string FileName);

public static class AnnouncementLimits
{
    /// <summary>*Supuesto* de ingeniería (`edge-cases.md`): PDF, JPG o PNG de hasta 10 MB.</summary>
    public const long MaxAttachmentBytes = 10 * 1024 * 1024;
}

public static class AnnouncementErrors
{
    public static readonly Error NotFound = new(ErrorKind.NotFound, "Este comunicado no existe. Actualiza la lista.");
    public const string WithdrawnCode = "comunicado-retirado";

    /// <summary>404 con <c>code</c>: el enlace viejo a uno retirado explica por qué no se ve.</summary>
    public static readonly Error Withdrawn = new(
        ErrorKind.NotFound, "Este comunicado ya no está disponible. La administración lo retiró.", Extensions: new Dictionary<string, object?> { ["code"] = WithdrawnCode });
    public static readonly Error NotEditable = new(ErrorKind.Conflict, "Este comunicado ya no se puede editar. Actualiza la página.");
    public static readonly Error AlreadyPublished = new(ErrorKind.Conflict, "Ya se publicó. Ahora puedes retirarlo.");
    public static readonly Error NoAttachment = new(ErrorKind.NotFound, "Este comunicado no tiene adjunto.");
}
