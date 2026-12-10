using EsraAtolye.Application.Common.Messaging;
using EsraAtolye.Domain.Common;

namespace EsraAtolye.Application.Identity.Register;

public sealed record RegisterCommand(
    string Email,
    string Password,
    string FullName,
    string? Phone) : ICommand<Result<AuthResultDto>>;
