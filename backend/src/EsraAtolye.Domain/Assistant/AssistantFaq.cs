using EsraAtolye.Domain.Common;

namespace EsraAtolye.Domain.Assistant;

/// <summary>Asistanın dayandığı sık sorulan soru kaydı (assistant.assistant_faqs, FR-9.2).</summary>
public sealed class AssistantFaq : Entity<Guid>
{
    public const int MaxQuestionLength = 300;
    public const int MaxAnswerLength = 2000;

    private AssistantFaq()
    {
    }

    private AssistantFaq(Guid id) : base(id)
    {
    }

    public string Question { get; private set; } = string.Empty;

    public string Answer { get; private set; } = string.Empty;

    public string? Category { get; private set; }

    public bool IsActive { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public static Result<AssistantFaq> Create(
        string? question,
        string? answer,
        string? category,
        bool isActive,
        DateTimeOffset now,
        Guid? id = null)
    {
        var faq = new AssistantFaq(id.HasValue ? Guard.AgainstNullOrEmpty(id.Value) : Guid.NewGuid());
        var result = faq.Update(question, answer, category, isActive, now);
        return result.IsSuccess ? Result.Success(faq) : Result.Failure<AssistantFaq>(result.Error);
    }

    public Result Update(string? question, string? answer, string? category, bool isActive, DateTimeOffset now)
    {
        var trimmedQuestion = question?.Trim();
        if (string.IsNullOrEmpty(trimmedQuestion) || trimmedQuestion.Length > MaxQuestionLength)
        {
            return Result.Failure(AssistantErrors.InvalidQuestion);
        }

        var trimmedAnswer = answer?.Trim();
        if (string.IsNullOrEmpty(trimmedAnswer) || trimmedAnswer.Length > MaxAnswerLength)
        {
            return Result.Failure(AssistantErrors.InvalidAnswer);
        }

        var trimmedCategory = string.IsNullOrWhiteSpace(category) ? null : category.Trim();

        Question = trimmedQuestion;
        Answer = trimmedAnswer;
        Category = trimmedCategory;
        IsActive = isActive;
        UpdatedAt = now;
        return Result.Success();
    }
}
