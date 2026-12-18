using EsraAtolye.Domain.Ordering;

namespace EsraAtolye.UnitTests.Ordering;

public sealed class AddressTests
{
    private static Address Build(Guid userId, string title, bool isDefault) =>
        Address.Create(userId, title, "Ayşe Yılmaz", "+90 555 111 22 33", "İstanbul", "Kadıköy", "Moda Cad. No:10", isDefault);

    [Fact]
    public void First_address_is_always_default_even_when_requested_false()
    {
        var userId = Guid.NewGuid();
        var first = Build(userId, "Ev", isDefault: false);

        Address.ApplyDefaultRulesOnAdd([], first);

        Assert.True(first.IsDefault);
    }

    [Fact]
    public void Adding_default_address_clears_previous_defaults()
    {
        var userId = Guid.NewGuid();
        var first = Build(userId, "Ev", isDefault: true);
        var second = Build(userId, "İş", isDefault: true);

        Address.ApplyDefaultRulesOnAdd([first], second);

        Assert.False(first.IsDefault);
        Assert.True(second.IsDefault);
    }

    [Fact]
    public void Deleting_default_address_promotes_first_remaining_by_title()
    {
        var userId = Guid.NewGuid();
        var a1 = Build(userId, "Ev", isDefault: true);
        var a2 = Build(userId, "Yazlık", isDefault: false);
        var a3 = Build(userId, "Atölye", isDefault: false);

        Address.ApplyDefaultRulesOnDelete([a2, a3], deletedWasDefault: a1.IsDefault);

        Assert.True(a3.IsDefault);
        Assert.False(a2.IsDefault);
    }

    [Fact]
    public void Updating_default_address_to_false_keeps_exactly_one_default()
    {
        var userId = Guid.NewGuid();
        var a1 = Build(userId, "Ev", isDefault: true);
        var a2 = Build(userId, "İş", isDefault: false);

        Address.ApplyDefaultRulesOnUpdate([a1, a2], a1, requestedIsDefault: false);

        Assert.False(a1.IsDefault);
        Assert.True(a2.IsDefault);
    }
}
