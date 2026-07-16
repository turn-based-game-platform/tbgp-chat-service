using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TurnBasedGame.ChatService.Domain.Repositories;

namespace TurnBasedGame.ChatService.Application;

public sealed class InviteExpirationService(
    IInviteRepository inviteRepo,
    ILogger<InviteExpirationService> logger)
    : IHostedService, IDisposable
{
    private PeriodicTimer? _timer;
    private CancellationTokenSource? _cts;

    public Task StartAsync(CancellationToken ct)
    {
        _cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        _timer = new PeriodicTimer(TimeSpan.FromSeconds(30));
        _ = ProcessExpiredInvitesAsync(_cts.Token);
        return Task.CompletedTask;
    }

    private async Task ProcessExpiredInvitesAsync(CancellationToken ct)
    {
        while (_timer is not null && await _timer.WaitForNextTickAsync(ct))
        {
            try
            {
                var expiredInvites = await inviteRepo.GetExpiredPendingAsync(ct);
                foreach (var invite in expiredInvites)
                {
                    invite.Expire();
                    logger.LogInformation("Invite {InviteId} expired", invite.Id);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Error processing expired invites");
            }
        }
    }

    public Task StopAsync(CancellationToken ct)
    {
        _cts?.Cancel();
        _timer?.Dispose();
        return Task.CompletedTask;
    }

    public void Dispose()
    {
        _timer?.Dispose();
        _cts?.Dispose();
    }
}