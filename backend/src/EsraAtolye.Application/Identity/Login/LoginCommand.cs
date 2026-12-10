using EsraAtolye.Application.Common.Messaging;
using EsraAtolye.Domain.Common;

namespace EsraAtolye.Application.Identity.Login;

public sealed record LoginCommand(string Email, string Password) : ICommand<Result<AuthResultDto>>;
