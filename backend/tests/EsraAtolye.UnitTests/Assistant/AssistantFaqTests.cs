using EsraAtolye.Domain.Assistant;

namespace EsraAtolye.UnitTests.Assistant;

public sealed class AssistantFaqTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 27, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Create_trims_fields_and_sets_update_time()
    {
        var result = AssistantFaq.Create("  Keten nasıl yıkanır? ", " 30 derecede yıkayın. ", "  ", true, Now);

        Assert.True(result.IsSuccess);
        Assert.Equal("Keten nasıl yıkanır?", result.Value.Question);
        Assert.Equal("30 derecede yıkayın.", result.Value.Answer);
        Assert.Null(result.Value.Category);
        Assert.True(result.Value.IsActive);
        Assert.Equal(Now, result.Value.UpdatedAt);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_rejects_empty_question(string? question)
    {
        var result = AssistantFaq.Create(question, "Yanıt", null, true, Now);

        Assert.Equal(AssistantErrors.InvalidQuestion, result.Error);
    }

    [Fact]
    public void Create_accepts_300_and_rejects_301_character_question()
    {
        Assert.True(AssistantFaq.Create(new string('s', 300), "Yanıt", null, true, Now).IsSuccess);
        Assert.Equal(
            AssistantErrors.InvalidQuestion,
            AssistantFaq.Create(new string('s', 301), "Yanıt", null, true, Now).Error);
    }

    [Fact]
    public void Create_accepts_2000_and_rejects_2001_character_answer()
    {
        Assert.True(AssistantFaq.Create("Soru", new string('y', 2000), null, true, Now).IsSuccess);
        Assert.Equal(
            AssistantErrors.InvalidAnswer,
            AssistantFaq.Create("Soru", new string('y', 2001), null, true, Now).Error);
        Assert.Equal(AssistantErrors.InvalidAnswer, AssistantFaq.Create("Soru", " ", null, true, Now).Error);
    }

    [Fact]
    public void Update_keeps_old_values_when_rule_fails()
    {
        var faq = AssistantFaq.Create("Soru", "Yanıt", "Kargo", true, Now).Value;

        var result = faq.Update("Yeni soru", new string('y', 2001), "Kargo", false, Now.AddDays(1));

        Assert.True(result.IsFailure);
        Assert.Equal("Soru", faq.Question);
        Assert.True(faq.IsActive);
        Assert.Equal(Now, faq.UpdatedAt);
    }

    [Fact]
    public void Update_changes_fields_and_time()
    {
        var faq = AssistantFaq.Create("Soru", "Yanıt", "Kargo", true, Now).Value;

        var result = faq.Update("Yeni soru", "Yeni yanıt", "Ödeme", false, Now.AddDays(1));

        Assert.True(result.IsSuccess);
        Assert.Equal(("Yeni soru", "Yeni yanıt", "Ödeme", false), (faq.Question, faq.Answer, faq.Category, faq.IsActive));
        Assert.Equal(Now.AddDays(1), faq.UpdatedAt);
    }
}
