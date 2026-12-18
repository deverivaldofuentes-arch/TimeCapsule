using TimeCapsule.Models.ViewModels.Dashboard;

namespace TimeCapsule.Services.Dashboard;

/// <summary>
/// Interfaz que define el contrato público de operaciones y resultados del componente, incluyendo estados de éxito, validación, conflicto, ausencia y autorización.
/// </summary>
public interface IDashboardService
{
    Task<DashboardViewModel> GetAsync(Guid userId, CancellationToken cancellationToken = default);
}
