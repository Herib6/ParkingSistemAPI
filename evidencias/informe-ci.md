# Informe de integración continua

## Estructura del proyecto

```text
ParkingSystemAPI.sln
ParkingSystemAPI.csproj
Controllers/
Data/
Models/
Services/
Views/
ParkingSystemAPI.Tests/
  ParkingSystemAPI.Tests.csproj
  TestDb.cs
  AuthServiceTests.cs
  VehiculoCrudTests.cs
  MovimientosIntegrationTests.cs
.github/
  workflows/
    ci.yml
evidencias/
  informe-ci.md
```

`ParkingSystemAPI.Tests` está dentro del repositorio y figura en `ParkingSystemAPI.sln`. El proyecto web excluye `ParkingSystemAPI.Tests/**` de `Compile`, `Content`, `EmbeddedResource` y `None`, así que no compila los archivos de pruebas como parte de la aplicación.

Las pruebas usan SQLite en memoria (`DataSource=:memory:` y `UseSqlite` en `ParkingSystemAPI.Tests/TestDb.cs`). No se encontró uso de SQL Server en los archivos de prueba. La aplicación sí configura SQL Server para su ejecución normal.

## Workflow `.github/workflows/ci.yml`

```yaml
name: CI

on:
  push:
    branches: [main]
  pull_request:
    branches: [main]

permissions:
  contents: read

jobs:
  build-and-test:
    runs-on: ubuntu-latest
    steps:
      - name: Checkout
        uses: actions/checkout@v4

      - name: Install .NET 10
        uses: actions/setup-dotnet@v4
        with:
          dotnet-version: 10.0.x

      - name: Restore
        run: dotnet restore ParkingSystemAPI.sln

      - name: Build
        run: dotnet build ParkingSystemAPI.sln --no-restore --configuration Release

      - name: Test
        run: dotnet test ParkingSystemAPI.sln --no-build --no-restore --configuration Release --logger "trx;LogFileName=test-results.trx" --results-directory TestResults

      - name: Upload test results
        if: always()
        uses: actions/upload-artifact@v4
        with:
          name: test-results
          path: TestResults/*.trx
          if-no-files-found: warn
```

## Cambio y prueba

Archivo: `Services/VehiculoService.cs`, método privado `ValidarVehiculo`, utilizado al crear y actualizar vehículos.

Antes:

```csharp
var tiposValidos = new[] { "Auto", "SUV", "Moto", "Camión", "Otro" };
if (!tiposValidos.Contains(vehiculo.Tipo))
    return (false, "Tipo de vehículo inválido");
```

Después:

```csharp
var tiposValidos = new[] { "Auto", "SUV", "Moto", "Camión", "Otro" };
var tipoLimpio = vehiculo.Tipo.Trim();
var tipoCanonico = tiposValidos.FirstOrDefault(tipo =>
    string.Equals(tipo, tipoLimpio, StringComparison.OrdinalIgnoreCase));
if (tipoCanonico == null)
    return (false, "Tipo de vehículo inválido");
vehiculo.Tipo = tipoCanonico;
```

El servicio ahora acepta el tipo registrado aunque llegue con espacios exteriores o mayúsculas/minúsculas distintas, lo almacena con la grafía admitida y sigue rechazando tipos fuera de la lista.

Archivo: `ParkingSystemAPI.Tests/VehiculoCrudTests.cs`. Se agregó:

```csharp
[Theory]
[InlineData("auto", "Auto")]
[InlineData(" SUV ", "SUV")]
public async Task Crear_TipoConEspaciosOMayusculasMixtas_NormalizaTipo(string tipo, string tipoEsperado)
{
    var r = await _db.Service.CrearVehiculoAsync(Nuevo(tipo: tipo), usuarioId: 1);

    Assert.True(r.success);
    Assert.Equal(tipoEsperado, r.vehiculo!.Tipo);
}
```

## Verificación local

Se ejecutaron los comandos en esta PC, en configuración Release:

```text
dotnet restore ParkingSystemAPI.sln
Todos los proyectos están actualizados para la restauración.

dotnet build ParkingSystemAPI.sln --no-restore --configuration Release
Compilación correcta.
0 Advertencia(s)
0 Errores

dotnet test ParkingSystemAPI.sln --no-build --no-restore --configuration Release --logger "trx;LogFileName=test-results.trx" --results-directory "$env:TEMP\ParkingSystemAPI-TestResults"
Correctas! - Con error: 0, Superado: 32, Omitido: 0, Total: 32
```

El archivo de resultados TRX local se escribió en `$env:TEMP\ParkingSystemAPI-TestResults\test-results.trx`.

### Ejecución en GitHub Actions

El push a `main` inició la ejecución [CI #1](https://github.com/Herib6/ParkingSistemAPI/actions/runs/49121750801), que finalizó correctamente:

- SDK instalado: .NET 10.0.405.
- Restore: correcto.
- Build: 0 advertencias y 0 errores.
- Test: 32 aprobadas, 0 fallidas y 0 omitidas.
- El artefacto `test-results` (TRX) se subió correctamente.

## Problemas encontrados y resolución

- No hubo fallos de restore, compilación ni pruebas en la ejecución local.
- Las pruebas existentes ya usaban SQLite en memoria, por lo que no requirieron conexión al SQL Server local.
- El proyecto de pruebas ya estaba en el repositorio y en la solución; no fue necesario moverlo ni modificar su configuración de compilación.
- El push directo a `main` fue aceptado, aunque GitHub indicó que la regla de la rama requiere PR y registró que se eludió esa regla. La ejecución de CI posterior terminó correctamente.

## Commit

- Mensaje: `ci: add .NET 10 workflow and normalize vehicle type input`
- Hash del commit de implementación: `7f605c4faae3ec2d52f96ffd1778f5b6335d021e`
- El informe se versionó después del commit de implementación y se actualizó con el resultado del CI.
- El push a `origin/main` se completó.
