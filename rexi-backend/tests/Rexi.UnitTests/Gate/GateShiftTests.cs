using Rexi.Domain.Gate;

namespace Rexi.UnitTests.Gate;

public class GateShiftTests
{
    private static readonly DateTimeOffset Opened = new(2026, 12, 29, 23, 0, 0, TimeSpan.Zero);

    private static GateShift Shift() => new() { DeviceId = "caseta-1", OpenedAt = Opened };

    [Fact]
    public void Se_cierra_una_sola_vez()
    {
        var s = Shift();
        s.Close(ShiftClosure.UserChange, Opened.AddHours(12));
        s.Close(ShiftClosure.Guard, Opened.AddHours(13));
        Assert.Equal((Opened.AddHours(12), ShiftClosure.UserChange), (s.ClosedAt!.Value, s.Closure!.Value));
        Assert.False(s.IsOpenAt(Opened.AddHours(1)));
    }

    [Fact]
    public void Uno_olvidado_queda_cerrado_a_las_24_horas()
    {
        var s = Shift();
        Assert.True(s.IsOpenAt(Opened.AddHours(23)));
        Assert.False(s.IsOpenAt(Opened.AddHours(24)));
        s.Close(ShiftClosure.UserChange, Opened.AddDays(3));
        Assert.Equal((Opened.AddHours(24), ShiftClosure.Expired), (s.ClosedAt!.Value, s.Closure!.Value));
    }
}
