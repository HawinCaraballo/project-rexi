using NSubstitute;
using Rexi.Application.Auth;
using Rexi.Application.Auth.Commands;
using Rexi.Application.Auth.Dtos;
using Rexi.Application.Common.Interfaces;
using Rexi.Application.Residential;

namespace Rexi.UnitTests.Auth;

public class LoginHandlerTests
{
    private static readonly AuthUser Admin = new(Guid.NewGuid(), "admin@ejemplo.test", "Carolina Ruiz", "Admin", Guid.NewGuid(), true);

    private readonly IIdentityService _identity = Substitute.For<IIdentityService>();
    private readonly ITokenService _tokens = Substitute.For<ITokenService>();
    private readonly IRefreshTokenStore _refresh = Substitute.For<IRefreshTokenStore>();

    private LoginHandler Handler() => new(_identity, _tokens, _refresh, Substitute.For<IResidentialRepository>());

    [Fact]
    public async Task Credenciales_validas_devuelven_la_sesion()
    {
        _identity.FindByEmailAsync(Admin.Email, default).Returns(Admin);
        _identity.CheckPasswordAsync(Admin.Id, "clave-correcta", default).Returns(PasswordCheck.Success);
        _tokens.CreateAccessToken(Admin).Returns(new AccessToken("jwt", DateTimeOffset.UtcNow.AddMinutes(15)));
        _refresh.IssueAsync(Admin.Id, default).Returns("refresh");

        var result = await Handler().Handle(new LoginCommand(Admin.Email, "clave-correcta"), default);

        Assert.True(result.IsSuccess);
        Assert.Equal("jwt", result.Value!.AccessToken);
        Assert.Equal("refresh", result.Value.RefreshToken);
        Assert.Equal("Admin", result.Value.User.Role);
    }

    [Fact]
    public async Task Contrasena_equivocada_no_dice_cual_campo_fallo()
    {
        _identity.FindByEmailAsync(Admin.Email, default).Returns(Admin);
        _identity.CheckPasswordAsync(Admin.Id, "otra", default).Returns(PasswordCheck.Invalid);

        var result = await Handler().Handle(new LoginCommand(Admin.Email, "otra"), default);

        Assert.Equal(AuthErrors.InvalidCredentials, result.Error);
        await _refresh.DidNotReceiveWithAnyArgs().IssueAsync(default, default);
    }

    [Fact]
    public async Task Correo_inexistente_da_el_mismo_error_que_la_contrasena()
    {
        var result = await Handler().Handle(new LoginCommand("nadie@ejemplo.test", "x"), default);
        Assert.Equal(AuthErrors.InvalidCredentials, result.Error);
    }

    [Fact]
    public async Task Cuenta_bloqueada_lo_dice()
    {
        _identity.FindByEmailAsync(Admin.Email, default).Returns(Admin);
        _identity.CheckPasswordAsync(Admin.Id, "x", default).Returns(PasswordCheck.LockedOut);

        var result = await Handler().Handle(new LoginCommand(Admin.Email, "x"), default);

        Assert.Equal(AuthErrors.LockedOut, result.Error);
    }

    [Theory]
    [InlineData("", "clave", "email")]
    [InlineData("no-es-correo", "clave", "email")]
    [InlineData("a@ejemplo.test", "", "password")]
    public void El_validador_marca_el_campo(string email, string password, string campo)
    {
        var errores = new LoginValidator().Validate(new LoginCommand(email, password)).Errors;
        Assert.Contains(errores, e => string.Equals(e.PropertyName, campo, StringComparison.OrdinalIgnoreCase));
    }
}
