namespace EStudy.Application.Common;

public interface ICommandStore
{
    Task<CommandReceipt?> LoadAsync(Guid actor, Guid key, CancellationToken ct);
    Task SaveAsync(
        Guid actor,
        Guid key,
        CommandReceipt receipt,
        CancellationToken ct
    );
    Task<DeviceLease?> DeviceAsync(Guid actor, CancellationToken ct);
    Task ReplaceAsync(Guid actor, DeviceLease? lease, CancellationToken ct);
}
