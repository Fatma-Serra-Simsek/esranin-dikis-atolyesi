using EsraAtolye.Application.Common.Paging;
using FluentValidation;

namespace EsraAtolye.UnitTests.Common;

public sealed class PagingRulesTests
{
    private sealed record PageQuery(int Page, int PageSize);

    private sealed class PageQueryValidator : AbstractValidator<PageQuery>
    {
        public PageQueryValidator()
        {
            RuleFor(x => x.Page).MustBeValidPage();
            RuleFor(x => x.PageSize).MustBeValidPageSize();
        }
    }

    private static readonly PageQueryValidator Validator = new();

    [Theory]
    [InlineData(1, 1)]
    [InlineData(1, 24)]
    [InlineData(5, 48)]
    public void Valid_page_parameters_pass(int page, int pageSize)
    {
        Assert.True(Validator.Validate(new PageQuery(page, pageSize)).IsValid);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void Page_below_one_fails_with_turkish_message(int page)
    {
        var result = Validator.Validate(new PageQuery(page, 24));

        var error = Assert.Single(result.Errors);
        Assert.Equal("Page", error.PropertyName);
        Assert.Equal("Sayfa numarası 1 veya daha büyük olmalı.", error.ErrorMessage);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(49)]
    [InlineData(-1)]
    public void PageSize_outside_range_fails_with_turkish_message(int pageSize)
    {
        var result = Validator.Validate(new PageQuery(1, pageSize));

        var error = Assert.Single(result.Errors);
        Assert.Equal("PageSize", error.PropertyName);
        Assert.Equal("Sayfa boyutu 1 ile 48 arasında olmalı.", error.ErrorMessage);
    }

    [Fact]
    public void Defaults_match_contract()
    {
        Assert.Equal(1, PagingRules.DefaultPage);
        Assert.Equal(24, PagingRules.DefaultPageSize);
        Assert.Equal(48, PagingRules.MaxPageSize);
    }

    [Fact]
    public void PagedResult_exposes_contract_fields()
    {
        var page = new PagedResult<string>(["a", "b"], 2, 24, 30);

        Assert.Equal(2, page.Items.Count);
        Assert.Equal(2, page.Page);
        Assert.Equal(24, page.PageSize);
        Assert.Equal(30, page.TotalCount);
    }
}
