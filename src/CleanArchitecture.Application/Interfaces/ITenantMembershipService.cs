namespace CleanArchitecture.Application.Interfaces;

public interface ITenantMembershipService
{
    Task<string?> GetActiveTenantRoleAsync(
        string userId,
        long tenantId,
        CancellationToken cancellationToken);
}