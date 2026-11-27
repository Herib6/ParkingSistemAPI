using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using ParkingSystemAPI.Models;
using ParkingSystemAPI.Services;

namespace ParkingSystemAPI.Tests;

/// <summary>CP-01 - Iniciar sesión (CA-01)</summary>
public class AuthServiceTests : IDisposable
{
    private readonly TestDb _db = new();
    private readonly AuthService _auth;

    public AuthServiceTests()
    {
        _auth = new AuthService(_db.Context, new Mock<IEmailService>().Object, NullLogger<AuthService>.Instance);
    }

    private Usuario AddUsuario(bool activo = true, bool verificado = true)
    {
        var u = new Usuario
        {
            Nombre = "Admin",
            Email = "admin@test.com",
            ContraseniaHash = BCrypt.Net.BCrypt.HashPassword("Clave123"),
            Activo = activo,
            EmailVerificado = verificado
        };
        _db.Context.Usuarios.Add(u);
        _db.Context.SaveChanges();
        return u;
    }

    [Fact] // CP-01.1
    public async Task Login_CredencialesValidas_Exitoso()
    {
        AddUsuario();
        var r = await _auth.LoginAsync("admin@test.com", "Clave123");
        Assert.True(r.success);
        Assert.NotNull(r.usuario);
    }

    [Fact] // CP-01.2
    public async Task Login_ContraseniaIncorrecta_Rechaza()
    {
        AddUsuario();
        var r = await _auth.LoginAsync("admin@test.com", "Incorrecta");
        Assert.False(r.success);
        Assert.Null(r.usuario);
    }

    [Theory] // CP-01.3
    [InlineData("", "")]
    [InlineData("admin@test.com", "")]
    [InlineData("", "Clave123")]
    public async Task Login_CamposVacios_Rechaza(string email, string pass)
    {
        var r = await _auth.LoginAsync(email, pass);
        Assert.False(r.success);
    }

    [Fact] // CP-01.5 (límite): email sin verificar
    public async Task Login_EmailSinVerificar_Rechaza()
    {
        AddUsuario(verificado: false);
        var r = await _auth.LoginAsync("admin@test.com", "Clave123");
        Assert.False(r.success);
    }

    public void Dispose() => _db.Dispose();
}
