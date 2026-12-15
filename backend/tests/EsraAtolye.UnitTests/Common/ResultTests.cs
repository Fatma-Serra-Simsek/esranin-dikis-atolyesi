using EsraAtolye.Domain.Common;

namespace EsraAtolye.UnitTests.Common;

public sealed class ResultTests
{
    [Fact]
    public void Success_sets_IsSuccess_true_and_Error_None()
    {
        var result = Result.Success();

        Assert.True(result.IsSuccess);
        Assert.False(result.IsFailure);
        Assert.Equal(Error.None, result.Error);
    }

    [Fact]
    public void Failure_sets_IsFailure_true_and_preserves_error()
    {
        var error = Error.Conflict("Identity.EmailAlreadyExists", "Bu e-posta zaten kayıtlı.");

        var result = Result.Failure(error);

        Assert.False(result.IsSuccess);
        Assert.True(result.IsFailure);
        Assert.Equal(error, result.Error);
    }

    [Fact]
    public void Failure_with_Error_None_throws_ArgumentException()
    {
        Assert.Throws<ArgumentException>(() => Result.Failure(Error.None));
    }

    [Fact]
    public void Failure_with_ErrorType_None_throws_ArgumentException()
    {
        var invalidError = new Error("Common.Invalid", "Geçersiz hata tipi.", ErrorType.None);

        Assert.Throws<ArgumentException>(() => Result.Failure(invalidError));
    }

    [Fact]
    public void Generic_Success_exposes_Value()
    {
        var result = Result.Success(42);

        Assert.True(result.IsSuccess);
        Assert.False(result.IsFailure);
        Assert.Equal(Error.None, result.Error);
        Assert.Equal(42, result.Value);
    }

    [Fact]
    public void Generic_Failure_throws_InvalidOperationException_when_accessing_Value()
    {
        var error = Error.NotFound("Catalog.ProductNotFound", "Ürün bulunamadı.");
        var result = Result.Failure<string>(error);

        Assert.True(result.IsFailure);
        Assert.Equal(error, result.Error);
        Assert.Throws<InvalidOperationException>(() => _ = result.Value);
    }

    [Fact]
    public void Generic_Failure_with_Error_None_throws_ArgumentException()
    {
        Assert.Throws<ArgumentException>(() => Result.Failure<int>(Error.None));
    }

    [Fact]
    public void Implicit_conversion_from_value_creates_successful_Result()
    {
        Result<string> result = "Keten Kumaş";

        Assert.True(result.IsSuccess);
        Assert.Equal(Error.None, result.Error);
        Assert.Equal("Keten Kumaş", result.Value);
    }

    [Fact]
    public void Generic_static_Success_on_Result_of_T_exposes_Value()
    {
        var result = Result<string>.Success("Pamuklu Kumaş");

        Assert.True(result.IsSuccess);
        Assert.Equal(Error.None, result.Error);
        Assert.Equal("Pamuklu Kumaş", result.Value);
    }

    [Fact]
    public void Generic_static_Failure_on_Result_of_T_preserves_error()
    {
        var error = Error.Validation("Catalog.InvalidPrice", "Fiyat geçersiz.");

        var result = Result<decimal>.Failure(error);

        Assert.True(result.IsFailure);
        Assert.Equal(error, result.Error);
        Assert.Throws<InvalidOperationException>(() => _ = result.Value);
    }

    [Fact]
    public void Generic_static_Failure_on_Result_of_T_with_Error_None_throws_ArgumentException()
    {
        Assert.Throws<ArgumentException>(() => Result<string>.Failure(Error.None));
    }

    [Fact]
    public void Failure_with_null_error_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => Result.Failure(null!));
        Assert.Throws<ArgumentNullException>(() => Result.Failure<int>(null!));
    }

    [Fact]
    public void Generic_Success_allows_null_value_for_nullable_type()
    {
        var result = Result.Success<string?>(null);

        Assert.True(result.IsSuccess);
        Assert.Null(result.Value);
    }
}
