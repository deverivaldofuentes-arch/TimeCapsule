using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace TimeCapsule.Data;

/// <summary>
/// Construye el contexto de datos en tiempo de diseño para comandos de Entity Framework Core.
/// Obtiene la conexión de configuración, variables de entorno o secretos locales y usa PostgreSQL.
/// </summary>
public sealed class TimeCapsuleDbContextFactory : IDesignTimeDbContextFactory<ApplicationDbContext>
{
    /// <summary>
    /// Crea un contexto para herramientas de EF Core sin depender del arranque del servidor web.
    /// Falla explícitamente si no se configuró la cadena de conexión predeterminada.
    /// </summary>
    public ApplicationDbContext CreateDbContext(string[] args)
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: true)
            .AddJsonFile("appsettings.Development.json", optional: true)
            .AddEnvironmentVariables()
            .AddUserSecrets<TimeCapsuleDbContextFactory>(optional: true)
            .Build();

        var connectionString = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Configure ConnectionStrings:DefaultConnection mediante user-secrets o una variable de entorno.");
        }

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        return new ApplicationDbContext(options);
    }
}
