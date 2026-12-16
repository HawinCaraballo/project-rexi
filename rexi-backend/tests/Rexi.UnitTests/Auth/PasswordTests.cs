using NSubstitute;
using Rexi.Application.Auth.Commands;
using Rexi.Application.Auth.Dtos;
using Rexi.Application.Common.Interfaces;
using Rexi.Application.Residential;

namespace Rexi.UnitTests.Auth;

public class PasswordTests
{
    [Fact]
    public async Task Recuperar_responde_igual_si_el_correo_no_existe()
    {
        var identity = Substitute.For<IIdentityService>();
        var email = Substitute.For<IEmailService>();

        var result = await new ForgotPasswordHandler(identity, email).Handle(new ForgotPasswordCommand("nadie@ejemplo.test"), default);

        Assert.True(result.IsSuccess);
        await email.DidNotReceiveWithAnyArgs().SendPasswordResetAsync(default!, default!, default!, default);
    }

    [Fact]
    public async Task Recuperar_envia_el_enlace_si_el_correo_existe()
    {
        var user = new AuthUser(Guid.NewGuid(), "a@ejemplo.test", "Ana", "Owner", null, true);
        var identity = Substitute.For<IIdentityService>();
        identity.FindByEmailAsync(user.Email, default).Returns(user);
        identity.GeneratePasswordResetTokenAsync(user.Id, default).Returns("token");
        var email = Substitute.For<IEmailService>();

        await new ForgotPasswordHandler(identity, email).Handle(new ForgotPasswordCommand(user.Email), default);

        await email.Received(1).SendPasswordResetAsync(user.Email, "Ana", "token", default);
    }

    [Theory]
    [InlineData("1234567", false)]
    [InlineData("12345678", true)]
    [InlineData("clave sin mayusculas", true)]
    public void La_contrasena_nueva_pide_al_menos_8_caracteres(string clave, bool valida)
    {
        var result = new ResetPasswordValidator().Validate(new ResetPasswordCommand("a@ejemplo.test", "t", clave));
        Assert.Equal(valida, result.IsValid);
    }

    [Fact]
    public async Task Renovar_con_token_revocado_falla()
    {
        var store = Substitute.For<IRefreshTokenStore>();
        store.RotateAsync("viejo", default).Returns((RefreshRotation?)null);

        var result = await new RefreshTokenHandler(Substitute.For<IIdentityService>(), Substitute.For<ITokenService>(), store, Substitute.For<IResidentialRepository>())
            .Handle(new RefreshTokenCommand("viejo"), default);

        Assert.True(result.IsFailure);
    }
}
