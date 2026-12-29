using Rexi.Application.Auth.Commands;
using Rexi.Application.Staff;
using Rexi.Domain.Residential;

namespace Rexi.UnitTests.Staff;

public class StaffRulesTests
{
    [Theory]
    [InlineData("Jorge Díaz", "jdiaz")]
    [InlineData("Jorge Díaz Petro", "jdiaz")]
    [InlineData("Luis Alberto Ñáñez Hoyos", "lnanez")]
    [InlineData("  Ana   O'Brien ", "aobrien")]
    public void El_usuario_es_la_inicial_y_el_primer_apellido(string nombre, string esperado) => Assert.Equal(esperado, GatePin.UsernameFor(nombre));

    [Theory]
    [InlineData("111111", true)]
    [InlineData("123456", true)]
    [InlineData("987654", true)]
    [InlineData("890123", true)]
    [InlineData("482915", false)]
    public void Un_pin_con_numeros_iguales_o_seguidos_es_debil(string pin, bool debil) => Assert.Equal(debil, GatePin.IsWeak(pin));

    [Fact]
    public void Los_datos_temporales_cumplen_las_reglas()
    {
        for (var i = 0; i < 200; i++)
        {
            var pin = StaffRules.NewPin();
            Assert.True(GatePin.IsWellFormed(pin) && !GatePin.IsWeak(pin));
        }
        Assert.Matches("^[a-z2-9]{4}-[a-z2-9]{4}-[a-z2-9]{4}$", StaffRules.NewPassword());
        Assert.NotEqual(StaffRules.NewPassword(), StaffRules.NewPassword());
    }

    [Theory]
    [InlineData("482915", "482915", "Elige uno distinto al temporal")]
    [InlineData("482915", "123456", "Es fácil de adivinar. Evita números iguales o seguidos")]
    [InlineData("482915", "12345", "Escribe 6 números")]
    [InlineData("482915", "12a456", "Escribe 6 números")]
    [InlineData("482915", "730416", null)]
    public void El_pin_propio_se_valida(string temporal, string nuevo, string? error) =>
        Assert.Equal(error, new FirstPinValidator().Validate(new FirstPinCommand("jdiaz", temporal, nuevo)).Errors.FirstOrDefault()?.ErrorMessage);

    [Fact]
    public void Porteria_queda_activa_con_cualquiera_de_sus_dos_ingresos()
    {
        var now = DateTimeOffset.UtcNow;
        StaffRow Fila(bool clave, DateTimeOffset? pin, bool activo = true, DateTimeOffset? bloqueo = null) =>
            new(Guid.NewGuid(), "Jorge Díaz", "j@ejemplo.test", StaffRole.Guard, activo, bloqueo, clave, new StaffProfile { PinHash = "x", TemporaryPinExpiresAt = pin });

        Assert.Equal(StaffState.Pending, StaffRules.StateOf(Fila(true, now), now));
        Assert.Equal(StaffState.Active, StaffRules.StateOf(Fila(true, null), now));
        Assert.Equal(StaffState.Active, StaffRules.StateOf(Fila(false, now), now));
        Assert.Equal(StaffState.Locked, StaffRules.StateOf(Fila(false, null, bloqueo: now.AddMinutes(1)), now));
        Assert.Equal(StaffState.Deactivated, StaffRules.StateOf(Fila(false, null, activo: false), now));
    }
}
