using Microsoft.EntityFrameworkCore;

namespace ParkingSystemAPI.Tests;

/// <summary>CP-03 (entrada), CP-04 (salida) y CP-05 (consistencia) - integración servicio + repositorio + BD</summary>
public class MovimientosIntegrationTests : IDisposable
{
    private readonly TestDb _db = new();

    // ---------- CP-03 Registrar entrada (CA-03) ----------

    [Fact] // CP-03.1
    public async Task Entrada_EspacioLibre_RegistraMovimiento()
    {
        var v = _db.AddVehiculo("ABC123");
        var e = _db.AddEspacio(1);

        var r = await _db.Service.RegistrarEntradaAsync(v.Id, e.Id);

        Assert.True(r.success);
        var veh = await _db.Context.Vehiculos.AsNoTracking().FirstAsync(x => x.Id == v.Id);
        var esp = await _db.Context.Espacios.AsNoTracking().FirstAsync(x => x.Id == e.Id);
        Assert.Equal("Dentro", veh.Estado);
        Assert.NotEqual("Disponible", esp.Estado); // "Transiendo" y luego "Ocupado"
        Assert.Equal(1, await _db.Context.Registros.CountAsync(x => x.VehiculoId == v.Id && x.FechaSalida == null));
    }

    [Fact] // CP-03.2
    public async Task Entrada_EspacioOcupado_Rechaza()
    {
        var v = _db.AddVehiculo("ABC123");
        var e = _db.AddEspacio(1, estado: "Ocupado");

        var r = await _db.Service.RegistrarEntradaAsync(v.Id, e.Id);

        Assert.False(r.success);
        Assert.Equal(0, await _db.Context.Registros.CountAsync());
    }

    [Fact] // CP-03.3
    public async Task Entrada_VehiculoYaDentro_Rechaza()
    {
        var v = _db.AddVehiculo("ABC123", estado: "Dentro");
        var e = _db.AddEspacio(2);

        var r = await _db.Service.RegistrarEntradaAsync(v.Id, e.Id);

        Assert.False(r.success);
    }

    [Fact] // CP-03.4
    public async Task Entrada_VehiculoOEspacioInexistente_ErrorControlado()
    {
        var v = _db.AddVehiculo("ABC123");
        var e = _db.AddEspacio(1);

        var sinVehiculo = await _db.Service.RegistrarEntradaAsync(9999, e.Id);
        var sinEspacio = await _db.Service.RegistrarEntradaAsync(v.Id, 9999);

        Assert.False(sinVehiculo.success);
        Assert.False(sinEspacio.success);
    }

    [Fact] // CP-03.5 (límite): ocupar el último espacio libre
    public async Task Entrada_UltimoEspacioLibre_Exitosa()
    {
        var v1 = _db.AddVehiculo("AAA111");
        var v2 = _db.AddVehiculo("BBB222");
        var e1 = _db.AddEspacio(1);
        var e2 = _db.AddEspacio(2);

        Assert.True((await _db.Service.RegistrarEntradaAsync(v1.Id, e1.Id)).success);
        Assert.True((await _db.Service.RegistrarEntradaAsync(v2.Id, e2.Id)).success);

        var libres = await _db.Context.Espacios.CountAsync(x => x.Estado == "Disponible");
        Assert.Equal(0, libres);
    }

    // ---------- CP-04 Registrar salida (CA-04) ----------

    private async Task<(int vehiculoId, int espacioId)> VehiculoDentroAsync()
    {
        var v = _db.AddVehiculo("ABC123");
        var e = _db.AddEspacio(1);
        Assert.True((await _db.Service.RegistrarEntradaAsync(v.Id, e.Id)).success);
        return (v.Id, e.Id);
    }

    [Fact] // CP-04.1
    public async Task Salida_VehiculoDentro_LiberaEspacio()
    {
        var (vid, eid) = await VehiculoDentroAsync();

        var r = await _db.Service.RegistrarSalidaAsync(vid);

        Assert.True(r.success);
        var veh = await _db.Context.Vehiculos.AsNoTracking().FirstAsync(x => x.Id == vid);
        var esp = await _db.Context.Espacios.AsNoTracking().FirstAsync(x => x.Id == eid);
        var reg = await _db.Context.Registros.AsNoTracking().FirstAsync(x => x.VehiculoId == vid);
        Assert.Equal("Fuera", veh.Estado);
        Assert.Equal("Disponible", esp.Estado);
        Assert.NotNull(reg.FechaSalida);
    }

    [Fact] // CP-04.2
    public async Task Salida_SinEntradaActiva_Rechaza()
    {
        var v = _db.AddVehiculo("ABC123");
        var r = await _db.Service.RegistrarSalidaAsync(v.Id);
        Assert.False(r.success);
    }

    [Fact] // CP-04.3
    public async Task Salida_Repetida_Rechaza()
    {
        var (vid, _) = await VehiculoDentroAsync();
        Assert.True((await _db.Service.RegistrarSalidaAsync(vid)).success);

        var segunda = await _db.Service.RegistrarSalidaAsync(vid);

        Assert.False(segunda.success);
    }

    [Fact] // CP-04.4 (límite): salida inmediata, duración no negativa
    public async Task Salida_Inmediata_DuracionNoNegativa()
    {
        var (vid, _) = await VehiculoDentroAsync();
        await _db.Service.RegistrarSalidaAsync(vid);

        var reg = await _db.Context.Registros.AsNoTracking().FirstAsync(x => x.VehiculoId == vid);
        Assert.True(reg.FechaSalida!.Value >= reg.FechaEntrada);
    }

    [Fact] // CP-04.5
    public async Task Salida_VehiculoInexistente_ErrorControlado()
    {
        var r = await _db.Service.RegistrarSalidaAsync(9999);
        Assert.False(r.success);
    }

    // ---------- CP-05 Consistencia de historial y espacios (CA-05) ----------

    [Fact] // CP-05.1 / CP-05.5
    public async Task Historial_TrasEntradaYSalida_EsConsistenteConEspacios()
    {
        var v1 = _db.AddVehiculo("AAA111");
        var v2 = _db.AddVehiculo("BBB222");
        var e1 = _db.AddEspacio(1);
        var e2 = _db.AddEspacio(2);

        await _db.Service.RegistrarEntradaAsync(v1.Id, e1.Id);
        await _db.Service.RegistrarEntradaAsync(v2.Id, e2.Id);
        await _db.Service.RegistrarSalidaAsync(v1.Id);

        var registros = await _db.Context.Registros.AsNoTracking().OrderBy(x => x.Id).ToListAsync();
        Assert.Equal(2, registros.Count);
        Assert.NotNull(registros[0].FechaSalida);   // v1 salió
        Assert.Null(registros[1].FechaSalida);      // v2 sigue dentro

        var esp1 = await _db.Context.Espacios.AsNoTracking().FirstAsync(x => x.Id == e1.Id);
        var esp2 = await _db.Context.Espacios.AsNoTracking().FirstAsync(x => x.Id == e2.Id);
        Assert.Equal("Disponible", esp1.Estado);
        Assert.NotEqual("Disponible", esp2.Estado);
    }

    [Fact] // CP-05.4 (límite): historial vacío
    public async Task Historial_Vacio_NoLanzaExcepcion()
    {
        var lista = await _db.Context.Registros.ToListAsync();
        Assert.Empty(lista);
    }

    public void Dispose() => _db.Dispose();
}
