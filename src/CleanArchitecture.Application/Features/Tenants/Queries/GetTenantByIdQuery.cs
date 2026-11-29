
using CleanArchitecture.Application.Common.Exceptions;
using CleanArchitecture.Application.Common.Models;
using CleanArchitecture.Application.Interfaces;
using CleanArchitecture.Domain.Entities;
using FluentValidation;
using MediatR;

namespace CleanArchitecture.Application.Features.Tenants.Queries.GetTenantById;

public record GetTenantByIdQuery(long TenantId)
    : IRequest<OperationResult<Tenant>>;

public class GetTenantByIdQueryHandler
    : IRequestHandler<GetTenantByIdQuery, OperationResult<Tenant>>
{
    private readonly ITenantService _tenantService;
    private readonly ICurrentUserService _currentUser;

    public GetTenantByIdQueryHandler(
        ITenantService tenantService,
        ICurrentUserService currentUser)
    {
        _tenantService = tenantService;
        _currentUser = currentUser;
    }

    public async Task<OperationResult<Tenant>> Handle(
        GetTenantByIdQuery request,
        CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAuthenticated ||
            string.IsNullOrWhiteSpace(_currentUser.UserId))
        {
            throw new UnauthorizedException("User is not authenticated.");
        }

        var tenant = await _tenantService.GetTenantByIdAsync(
            request.TenantId,
            _currentUser.UserId,
            cancellationToken);

        if (tenant is null)
            throw new NotFoundException("Tenant not found.");

        return OperationResult<Tenant>.SuccessOperation(
            tenant,200
           ,
            "Tenant retrieved successfully.");
    }
}

public class GetTenantByIdQueryValidator
    : AbstractValidator<GetTenantByIdQuery>
{
    public GetTenantByIdQueryValidator()
    {
        RuleFor(x => x.TenantId)
            .GreaterThan(0);
    }
}
