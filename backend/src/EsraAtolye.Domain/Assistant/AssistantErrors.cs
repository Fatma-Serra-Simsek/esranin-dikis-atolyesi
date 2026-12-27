using EsraAtolye.Domain.Common;

namespace EsraAtolye.Domain.Assistant;

public static class AssistantErrors
{
    public static readonly Error InvalidQuestion = Error.Validation(
        "Assistant.InvalidQuestion",
        $"Soru boş olamaz ve en fazla {AssistantFaq.MaxQuestionLength} karakter olabilir.");

    public static readonly Error InvalidAnswer = Error.Validation(
        "Assistant.InvalidAnswer",
        $"Yanıt boş olamaz ve en fazla {AssistantFaq.MaxAnswerLength} karakter olabilir.");

    public static readonly Error Disabled = Error.Unavailable("Assistant.Disabled", "Asistan şu an kapalı.");
}
