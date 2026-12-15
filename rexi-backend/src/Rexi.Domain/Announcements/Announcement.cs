using Rexi.Domain.Residential;

namespace Rexi.Domain.Announcements;

/// <summary>A quién va un comunicado (F8a): todo el conjunto, unas torres o unas unidades.</summary>
public enum AudienceKind
{
    Complex,
    Towers,
    Units,
}

/// <summary>Propietarios, arrendatarios o ambos.</summary>
public enum AudienceRole
{
    All,
    Owner,
    Tenant,
}

public enum AnnouncementStatus
{
    Published,
    Scheduled,
    Withdrawn,
    /// <summary>Programado que se canceló antes de su hora: no se publica ni sale en las listas.</summary>
    Cancelled,
}

/// <summary>
/// Comunicado de la administración (E08 › CU-1.08.01 a .04). Sin comentarios ni respuestas en el MVP 1: para
/// conversar está la PQRS. Nada se borra: retirar lo oculta a los residentes.
/// </summary>
public sealed class Announcement
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public Guid ComplexId { get; init; }
    public required string Title { get; set; }
    public required string Body { get; set; }

    /// <summary>Llave del adjunto en el almacenamiento y su nombre original.</summary>
    public string? AttachmentKey { get; set; }
    public string? AttachmentName { get; set; }

    public AudienceKind Audience { get; set; }
    public List<Guid> TowerIds { get; set; } = [];
    public List<Guid> UnitIds { get; set; } = [];
    public AudienceRole Role { get; set; }

    public AnnouncementStatus Status { get; set; }

    /// <summary>Cuándo se publicó o cuándo se publica si está programado.</summary>
    public DateTimeOffset PublishAt { get; set; }

    /// <summary>«Importante»: fijo arriba en el Inicio del residente hasta este día (incluido).</summary>
    public DateOnly? ImportantUntil { get; set; }

    /// <summary>Se editó después de publicado: los residentes lo ven con la marca «Editado».</summary>
    public bool Edited { get; set; }

    public Guid AuthorUserId { get; init; }
    public required string AuthorName { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? WithdrawnAt { get; set; }

    /// <summary>Ya lo ven los residentes: publicado, o programado cuya hora pasó (aunque el worker aún no lo marque).</summary>
    public bool LiveAt(DateTimeOffset now) => Status == AnnouncementStatus.Published || (Status == AnnouncementStatus.Scheduled && PublishAt <= now);

    /// <summary>Si la audiencia incluye a quien vive (o es dueño) en la unidad, según su relación y la torre de la unidad.</summary>
    public bool Includes(ResidentRelation relation, Guid unitId, Guid? towerId) =>
        (Role == AudienceRole.All || (Role == AudienceRole.Owner) == (relation == ResidentRelation.Owner))
        && Audience switch
        {
            AudienceKind.Towers => towerId is { } t && TowerIds.Contains(t),
            AudienceKind.Units => UnitIds.Contains(unitId),
            _ => true,
        };
}

/// <summary>Un residente con cuenta abrió el comunicado (cuenta en «Lo leyeron»).</summary>
public sealed class AnnouncementRead
{
    public Guid AnnouncementId { get; init; }
    public Guid UserId { get; init; }
    public DateTimeOffset ReadAt { get; init; }
}
