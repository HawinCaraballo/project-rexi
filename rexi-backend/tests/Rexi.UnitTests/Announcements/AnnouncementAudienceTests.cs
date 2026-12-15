using Rexi.Domain.Announcements;
using Rexi.Domain.Residential;

namespace Rexi.UnitTests.Announcements;

/// <summary>CU-1.08.01 y .04: a quién llega cada audiencia y cuándo lo ven los residentes.</summary>
public sealed class AnnouncementAudienceTests
{
    private static readonly Guid TorreA = Guid.NewGuid(), TorreB = Guid.NewGuid(), A103 = Guid.NewGuid(), B301 = Guid.NewGuid();

    private static Announcement Of(AudienceKind kind, AudienceRole role = AudienceRole.All, List<Guid>? towers = null, List<Guid>? units = null) => new()
    {
        Title = "Aviso", Body = "Texto", AuthorName = "Carolina Ruiz", Audience = kind, Role = role, TowerIds = towers ?? [], UnitIds = units ?? [],
        Status = AnnouncementStatus.Published,
    };

    [Fact]
    public void Todo_el_conjunto_llega_a_propietarios_y_arrendatarios()
    {
        var a = Of(AudienceKind.Complex);
        Assert.True(a.Includes(ResidentRelation.Owner, A103, TorreA));
        Assert.True(a.Includes(ResidentRelation.Tenant, B301, TorreB));
    }

    [Fact]
    public void Solo_propietarios_deja_fuera_a_los_arrendatarios()
    {
        var a = Of(AudienceKind.Complex, AudienceRole.Owner);
        Assert.True(a.Includes(ResidentRelation.Owner, A103, TorreA));
        Assert.False(a.Includes(ResidentRelation.Tenant, A103, TorreA));
    }

    [Fact]
    public void Por_torre_y_por_unidad()
    {
        var torre = Of(AudienceKind.Towers, towers: [TorreB]);
        Assert.True(torre.Includes(ResidentRelation.Tenant, B301, TorreB));
        Assert.False(torre.Includes(ResidentRelation.Owner, A103, TorreA));
        Assert.False(torre.Includes(ResidentRelation.Owner, A103, null));

        var unidad = Of(AudienceKind.Units, AudienceRole.Tenant, units: [A103]);
        Assert.True(unidad.Includes(ResidentRelation.Tenant, A103, TorreA));
        Assert.False(unidad.Includes(ResidentRelation.Owner, A103, TorreA));
        Assert.False(unidad.Includes(ResidentRelation.Tenant, B301, TorreB));
    }

    [Fact]
    public void Un_programado_se_ve_desde_su_hora()
    {
        var now = new DateTimeOffset(2026, 12, 11, 15, 0, 0, TimeSpan.Zero);
        var a = Of(AudienceKind.Complex);
        a.Status = AnnouncementStatus.Scheduled;
        a.PublishAt = now.AddMinutes(1);
        Assert.False(a.LiveAt(now));
        Assert.True(a.LiveAt(now.AddMinutes(1)));
        a.Status = AnnouncementStatus.Withdrawn;
        Assert.False(a.LiveAt(now.AddDays(1)));
    }
}
