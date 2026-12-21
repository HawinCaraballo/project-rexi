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
}
