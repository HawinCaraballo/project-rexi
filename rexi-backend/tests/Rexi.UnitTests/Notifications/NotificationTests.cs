using Rexi.Domain.Enums;
using Rexi.Domain.Notifications;

namespace Rexi.UnitTests.Notifications;

public class NotificationTests
{
    private static readonly DateTimeOffset Now = new(2027, 3, 1, 10, 0, 0, TimeSpan.FromHours(-5));

    [Fact]
    public void Abrirla_la_deja_leida_una_sola_vez()
    {
        var n = new Notification { UserId = Guid.NewGuid(), Type = NotificationType.ParcelArrived, Title = "Llegó una encomienda", Body = "x", EventKey = "k", CreatedAt = Now };
        Assert.False(n.Read);
        n.MarkRead(Now.AddHours(1));
        n.MarkRead(Now.AddHours(2));
        Assert.True(n.Read);
        Assert.Equal(Now.AddHours(1), n.ReadAt);
    }

    [Theory]
    [InlineData(NotificationType.ArrearsBlock, true)]
    [InlineData(NotificationType.AccountSecurity, true)]
    [InlineData(NotificationType.ParcelArrived, false)]
    [InlineData(NotificationType.AnnouncementPublished, false)]
    public void Solo_mora_y_seguridad_son_criticos(NotificationType type, bool critical) => Assert.Equal(critical, NotificationRules.IsCritical(type));

    [Theory]
    [InlineData(Roles.Admin, new[] { NotificationType.IncidentUrgent, NotificationType.PqrsReceived, NotificationType.PqrsDueSoon, NotificationType.BookingRequested, NotificationType.TenantAccess,
        NotificationType.VehicleSubmitted, NotificationType.GateAlert, NotificationType.FineReceived, NotificationType.MaintenanceReceived, NotificationType.AccountSecurity })]
    [InlineData(Roles.Guard, new[] { NotificationType.IncidentAttended, NotificationType.AccountSecurity })]
    public void Cada_rol_ve_solo_los_avisos_que_le_pueden_llegar(string role, NotificationType[] expected) =>
        Assert.Equal(expected, Enum.GetValues<NotificationType>().Where(t => NotificationRules.Reaches(t, role)));

    [Fact]
    public void Todo_aviso_le_llega_a_algun_rol() =>
        Assert.All(Enum.GetValues<NotificationType>(), t => Assert.Contains(Roles.All, role => NotificationRules.Reaches(t, role)));
}

public class DeliveryTests
{
    private static readonly DateTimeOffset Now = new(2027, 3, 1, 10, 0, 0, TimeSpan.FromHours(-5));

    private static NotificationDelivery Pending() =>
        new() { EventKey = "k", UserId = Guid.NewGuid(), Channel = NotificationChannel.Email, Status = DeliveryStatus.Pending, Title = "t", Body = "b", Link = "/x", NextAttemptAt = Now };

    [Fact]
    public void Cada_fallo_espera_mas_que_el_anterior_y_al_quinto_se_rinde()
    {
        var d = Pending();
        var waits = new List<TimeSpan>();
        for (var i = 0; i < 4; i++)
        {
            d.Fail("503", permanent: false, Now);
            Assert.Equal(DeliveryStatus.Pending, d.Status);
            waits.Add(d.NextAttemptAt!.Value - Now);
        }
        Assert.Equal(waits.Order(), waits);
        Assert.Equal(4, waits.Distinct().Count());
        Assert.Equal("b", d.Body);

        d.Fail(new string('x', 500), permanent: false, Now);
        Assert.Equal((DeliveryStatus.Failed, 5, 300), (d.Status, d.Attempts, d.Error!.Length));
        Assert.Null(d.NextAttemptAt);
    }

    [Fact]
    public void Al_terminar_no_guarda_el_texto_y_un_rechazo_no_se_reintenta()
    {
        var sent = Pending();
        sent.Succeed(Now);
        Assert.Equal((DeliveryStatus.Sent, 1), (sent.Status, sent.Attempts));
        Assert.True(sent is { Title: null, Body: null, Link: null, NextAttemptAt: null });

        var rejected = Pending();
        rejected.Fail("correo inválido", permanent: true, Now);
        Assert.Equal((DeliveryStatus.Failed, 1), (rejected.Status, rejected.Attempts));
        Assert.Null(rejected.NextAttemptAt);
    }
}
