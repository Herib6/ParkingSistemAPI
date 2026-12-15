using ParkingSystemAPI.Models;

namespace ParkingSystemAPI.Tests;

/// <summary>CP-02 - Gestionar vehículos (CA-02)</summary>
public class VehiculoCrudTests : IDisposable
{
    private readonly TestDb _db = new();

    private static Vehiculo Nuevo(string placa = "abc123", string tipo = "Auto", string color = "Rojo")
        => new() { Placa = placa, Tipo = tipo, Color = color };

    [Fact] // CP-02.1
    public async Task Crear_DatosValidos_NormalizaPlacaYAudita()
    {
        var r = await _db.Service.CrearVehiculoAsync(Nuevo("abc123"), usuarioId: 7);

        Assert.True(r.success);
        Assert.Equal("ABC123", r.vehiculo!.Placa);
        Assert.Equal("Fuera", r.vehiculo.Estado);
        Assert.Equal(7, r.vehiculo.UsuarioIdCreacion);
    }

    [Theory]
    [InlineData("auto", "Auto")]
    [InlineData(" SUV ", "SUV")]
    public async Task Crear_TipoConEspaciosOMayusculasMixtas_NormalizaTipo(string tipo, string tipoEsperado)
    {
        var r = await _db.Service.CrearVehiculoAsync(Nuevo(tipo: tipo), usuarioId: 1);

        Assert.True(r.success);
        Assert.Equal(tipoEsperado, r.vehiculo!.Tipo);
    }

    [Fact] // CP-02.2
    public async Task Crear_PlacaDuplicada_RechazaConMensajeAccionable()
    {
        _db.AddVehiculo("ABC123");
        var r = await _db.Service.CrearVehiculoAsync(Nuevo("abc123"), 1);

        Assert.False(r.success);
        Assert.Equal("La placa ya está registrada. Ingrese una placa diferente.", r.message);
        Assert.Null(r.vehiculo);
    }

    [Fact]
    public async Task Crear_PlacaNueva_SeRegistraCorrectamente()
    {
        var r = await _db.Service.CrearVehiculoAsync(Nuevo("new123"), 1);

        Assert.True(r.success);
        Assert.Equal("Vehículo creado exitosamente", r.message);
        Assert.Equal("NEW123", r.vehiculo!.Placa);
    }

    [Theory] // CP-02.3
    [InlineData("", "Auto", "Rojo")]
    [InlineData("XYZ789", "Auto", "")]
    [InlineData("XYZ789", "", "Rojo")]
    [InlineData("XYZ789", "Nave", "Rojo")]
    public async Task Crear_DatosInvalidos_Rechaza(string placa, string tipo, string color)
    {
        var r = await _db.Service.CrearVehiculoAsync(Nuevo(placa, tipo, color), 1);
        Assert.False(r.success);
    }

    [Theory] // CP-02.4 (límites de longitud de placa: 3 a 8 caracteres según README)
    [InlineData("AB", false)]
    [InlineData("ABC", true)]
    [InlineData("ABCDEFGH", true)]
    [InlineData("ABCDEFGHI", false)]
    public async Task Crear_LongitudPlaca_Limites(string placa, bool debeCrear)
    {
        var r = await _db.Service.CrearVehiculoAsync(Nuevo(placa), 1);
        Assert.Equal(debeCrear, r.success);
    }

    [Fact] // CP-02.5
    public async Task Eliminar_ConRegistroActivo_Bloquea()
    {
        var v = _db.AddVehiculo("ABC123");
        var e = _db.AddEspacio();
        _db.Context.Registros.Add(new Registro { VehiculoId = v.Id, EspacioId = e.Id, FechaEntrada = DateTime.Now });
        _db.Context.SaveChanges();

        var r = await _db.Service.EliminarVehiculoAsync(v.Id);

        Assert.False(r.success);
        Assert.NotNull(await _db.Repository.GetByIdAsync(v.Id));
    }

    [Fact] // CP-02.6
    public async Task Eliminar_SinRegistros_Elimina()
    {
        var v = _db.AddVehiculo("ABC123");
        var r = await _db.Service.EliminarVehiculoAsync(v.Id);
        Assert.True(r.success);
        Assert.Null(await _db.Repository.GetByIdAsync(v.Id));
    }

    public void Dispose() => _db.Dispose();
}
