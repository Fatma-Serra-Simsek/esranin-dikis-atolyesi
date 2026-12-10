using EsraAtolye.Application.Common.Messaging;
using EsraAtolye.Domain.Common;

namespace EsraAtolye.Application.Identity.GetCurrentUser;

public sealed record GetCurrentUserQuery(Guid UserId) : IQuery<Result<CurrentUserDto>>;
