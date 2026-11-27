using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Moq;
using ParkingSystemAPI.Data;
using ParkingSystemAPI.Models;
using ParkingSystemAPI.Services;

namespace ParkingSystemAPI.Tests;

/// <summary>
/// Base de datos SQLite en memoria para pruebas de integración.
/// Cada instancia crea una base nueva y aislada.
/// </summary>
public sealed class TestDb : IDisposable
{
    private readonly SqliteConnection _connection;
    public AppDbContext Context { get; }
    public VehiculoRepository Repository { get; }
    public VehiculoService Service { get; }

    public TestDb()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection)
            .Options;

        Context = new AppDbContext(options);
        Context.Database.EnsureCreated();

        Repository = new VehiculoRepository(Context);

        // El servicio lanza una tarea en segundo plano (simulación de sensor) que usa
        // IServiceScopeFactory; en las pruebas se simula para no depender de ella.
        var scopeFactory = new Mock<IServiceScopeFactory>();
        Service = new VehiculoService(Repository, Context, scopeFactory.Object);
    }

    public Vehiculo AddVehiculo(string placa = "ABC123", string tipo = "Auto", string color = "Rojo", string estado = "Fuera")
    {
        var v = new Vehiculo { Placa = placa, Tipo = tipo, Color = color, Estado = estado };
        Context.Vehiculos.Add(v);
        Context.SaveChanges();
        return v;
    }

    public Espacio AddEspacio(int numero = 1, string estado = "Disponible")
    {
        var e = new Espacio { Numero = numero, Estado = estado, TipoEspacio = "Carro", SensorId = numero };
        Context.Espacios.Add(e);
        Context.SaveChanges();
        return e;
    }

    public void Dispose()
    {
        Context.Dispose();
        _connection.Dispose();
    }
}
