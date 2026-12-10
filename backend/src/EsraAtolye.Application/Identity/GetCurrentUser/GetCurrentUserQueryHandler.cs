using EsraAtolye.Application.Common.Messaging;
using EsraAtolye.Domain.Common;

namespace EsraAtolye.Application.Identity.GetCurrentUser;

internal sealed class GetCurrentUserQueryHandler(IIdentityService identityService)
    : IQueryHandler<GetCurrentUserQuery, Result<CurrentUserDto>>
{
    public Task<Result<CurrentUserDto>> Handle(GetCurrentUserQuery query, CancellationToken cancellationToken) =>
        identityService.GetCurrentUserAsync(query.UserId, cancellationToken);
}
