using EsraAtolye.Application.Common.Messaging;
using EsraAtolye.Domain.Assistant;
using EsraAtolye.Domain.Common;
using FluentValidation;

namespace EsraAtolye.Application.Assistant;

/// <summary>Ziyaretçinin asistana sorusu (chatWithAssistant). Sonuç, yanıt parçalarının akışıdır.</summary>
public sealed record ChatWithAssistantCommand(string? Message, IReadOnlyList<ChatHistoryMessage>? History)
    : ICommand<Result<IAsyncEnumerable<AssistantChunk>>>
{
    public const int MaxMessageLength = 1000;
    public const int MaxHistoryCount = 20;
}

internal sealed class ChatWithAssistantCommandValidator : AbstractValidator<ChatWithAssistantCommand>
{
    public ChatWithAssistantCommandValidator()
    {
        RuleFor(x => x.Message)
            .Must(m => !string.IsNullOrWhiteSpace(m)).WithMessage("Mesaj boş olamaz.")
            .MaximumLength(ChatWithAssistantCommand.MaxMessageLength)
            .WithMessage($"Mesaj en fazla {ChatWithAssistantCommand.MaxMessageLength} karakter olabilir.");

        RuleFor(x => x.History)
            .Must(h => h is null || h.Count <= ChatWithAssistantCommand.MaxHistoryCount)
            .WithMessage($"Geçmiş en fazla {ChatWithAssistantCommand.MaxHistoryCount} mesaj olabilir.");

        RuleForEach(x => x.History).ChildRules(message =>
        {
            message.RuleFor(m => m.Role)
                .Must(r => r is ChatHistoryMessage.UserRole or ChatHistoryMessage.AssistantRole)
                .WithMessage("Mesajın rolü user ya da assistant olmalıdır.");
            message.RuleFor(m => m.Content)
                .NotNull().WithMessage("Mesaj içeriği boş olamaz.");
        });
    }
}

internal sealed class ChatWithAssistantCommandHandler(
    IAssistantSettings settings,
    IFaqReader faqReader,
    IAssistantClient assistantClient)
    : ICommandHandler<ChatWithAssistantCommand, Result<IAsyncEnumerable<AssistantChunk>>>
{
    public async Task<Result<IAsyncEnumerable<AssistantChunk>>> Handle(
        ChatWithAssistantCommand command,
        CancellationToken cancellationToken)
    {
        if (!settings.Enabled)
        {
            return Result.Failure<IAsyncEnumerable<AssistantChunk>>(AssistantErrors.Disabled);
        }

        var faqs = await faqReader.GetActiveAsync(cancellationToken);
        var stream = assistantClient.StreamAsync(
            command.Message!.Trim(),
            command.History ?? [],
            faqs,
            cancellationToken);
        return Result.Success(stream);
    }
}
