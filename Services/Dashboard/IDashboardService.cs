using TimeCapsule.Models.ViewModels.Dashboard;

namespace TimeCapsule.Services.Dashboard;

public interface IDashboardService
{
    Task<DashboardViewModel> GetAsync(Guid userId, CancellationToken cancellationToken = default);
}
