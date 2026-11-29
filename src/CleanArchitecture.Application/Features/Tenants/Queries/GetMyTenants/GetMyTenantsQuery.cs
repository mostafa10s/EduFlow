using CleanArchitecture.Application.Common.Exceptions;
using CleanArchitecture.Application.Common.Models;
using CleanArchitecture.Application.Interfaces;
using CleanArchitecture.Domain.Entities;
using MediatR;


namespace CleanArchitecture.Application.Features.Tenants.Queries.GetMyTenants;

public record GetMyTenantsQuery
    : IRequest<OperationResult<IList<Tenant>>>;


public class GetMyTenantsQueryHandler
    : IRequestHandler<GetMyTenantsQuery, OperationResult<IList<Tenant>>>
{
    private readonly ICurrentUserService _currentUser;
    private readonly ITenantService _tenantService;

    public GetMyTenantsQueryHandler(
        ICurrentUserService currentUser,
        ITenantService tenantService)
    {
        _currentUser = currentUser;
        _tenantService = tenantService;
    }

    public async Task<OperationResult<IList<Tenant>>> Handle(
        GetMyTenantsQuery request,
        CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAuthenticated ||
            string.IsNullOrWhiteSpace(_currentUser.UserId))
        {
            throw new UnauthorizedException("User is not authenticated.");
        }

        var tenants = await _tenantService.GetMyTenantsAsync(
            _currentUser.UserId,
            cancellationToken);

        return OperationResult<IList<Tenant>>.SuccessOperation(
            tenants,
            200,
            "Tenants retrieved successfully.");
    }
}