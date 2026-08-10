using MediatR;
using Microsoft.Extensions.Logging;
using PGMS.Application.Common.Interfaces;
using PGMS.Shared.Exceptions;

namespace PGMS.Application.Common.Behaviors;

/// <summary>
/// MediatR pipeline behavior that enforces RBAC authorization before the handler runs.
/// Handlers that require specific roles should use the [RequireRole] attribute.
/// If the user lacks the required role, <see cref="ForbiddenException"/> is thrown.
/// </summary>
public sealed class AuthorizationBehavior<TRequest, TResponse>(
    ICurrentUserService currentUserService,
    ILogger<AuthorizationBehavior<TRequest, TResponse>> logger)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        var requireRoleAttributes = request.GetType()
            .GetCustomAttributes(typeof(RequireRoleAttribute), true)
            .Cast<RequireRoleAttribute>()
            .ToArray();

        if (requireRoleAttributes.Length == 0)
            return await next(cancellationToken);

        if (!currentUserService.IsAuthenticated)
        {
            logger.LogWarning("Unauthorized access attempt to {RequestType}", typeof(TRequest).Name);
            throw new UnauthorizedException();
        }

        var hasAnyRole = requireRoleAttributes.Any(attr =>
            attr.Roles.Any(r => currentUserService.IsInRole(r)));

        if (!hasAnyRole)
        {
            logger.LogWarning(
                "User {UserId} attempted to access {RequestType} without required role.",
                currentUserService.UserId, typeof(TRequest).Name);

            throw new ForbiddenException();
        }

        return await next(cancellationToken);
    }
}

/// <summary>
/// Decorates command/query classes to enforce role-based access.
/// Usage: [RequireRole(Roles.SuperAdmin, Roles.PgOwner)]
/// </summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
public sealed class RequireRoleAttribute(params string[] roles) : Attribute
{
    public string[] Roles { get; } = roles;
}
