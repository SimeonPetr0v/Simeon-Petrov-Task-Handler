using TaskHandler.Services.Common;
using TaskHandler.Services.Timer.Models;

namespace TaskHandler.Services.Timer.Contracts;

public interface ITimerService
{
    Task<RunningTimerModel?> GetRunningAsync(CurrentUser user, CancellationToken cancellationToken = default);

    Task<ServiceResult> StartAsync(TimerStartModel model, CurrentUser user, CancellationToken cancellationToken = default);

    Task<ServiceResult<int>> StopAsync(CurrentUser user, CancellationToken cancellationToken = default);

    Task<ServiceResult> DiscardAsync(CurrentUser user, CancellationToken cancellationToken = default);
}
