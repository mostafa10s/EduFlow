using CleanArchitecture.Application.Interfaces;
using CleanArchitecture.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CleanArchitecture.Infrastructure.Services;

public class TenantMembershipService : ITenantMembershipService
{
    private readonly ApplicationDbContext _context;

    public TenantMembershipService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<string?> GetActiveTenantRoleAsync(
        string userId,
        long tenantId,
        CancellationToken cancellationToken)
    {
        return await _context.TenantMembers
            .AsNoTracking()
            .Where(x =>
                x.UserId == userId &&
                x.TenantId == tenantId &&
                x.IsActive)
            .Join(
                _context.Tenants.Where(x => x.IsActive),
                member => member.TenantId,
                tenant => tenant.Id,
                (member, tenant) => member.Role)
            .Select(role => role.ToString())
            .FirstOrDefaultAsync(cancellationToken);
    }
}