# Clase 12 - Resultados de pruebas

## Estado inicial

Compilación inicial: exitosa, 1 advertencia NU1902 en el proyecto principal.

Pruebas iniciales: 61 aprobadas, 0 fallidas, 0 omitidas. Resultado histórico con advertencias NU1902/NU1903.

## Estado después de las correcciones

La compilación posterior a las correcciones fue exitosa, con una advertencia NU1902 de vulnerabilidad conocida.

Ejecución limpia final: **62 pruebas aprobadas, 0 fallidas, 0 omitidas**, ejecutadas en 14.7910 segundos.

Ejecutar antes del cierre:

```powershell
dotnet clean TimeCapsule.Tests/TimeCapsule.Tests.csproj
dotnet test TimeCapsule.Tests/TimeCapsule.Tests.csproj --configuration Debug --logger "trx"
dotnet list TimeCapsule.csproj package --vulnerable --include-transitive
```

La prueba nueva de participante directo quedó agregada en `DataIsolationTests.cs`; el número final debe obtenerse al ejecutar la suite, no suponerse.
