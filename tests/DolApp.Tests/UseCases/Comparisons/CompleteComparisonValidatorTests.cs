using DolApp.Application.UseCases.Comparisons.CompleteComparison;
using DolApp.Core.Errors;

namespace DolApp.Tests.UseCases.Comparisons;

/// complete gövdesi: decision boşsa required_fields, "liked" / "not_liked" dışındaysa invalid_request; id 0 olamaz.

public class CompleteComparisonValidatorTests
{
    private readonly CompleteComparisonValidator _validator = new();

    [Theory]
    [InlineData("liked")]
    [InlineData("not_liked")]
    public void Validate_AcceptsLikedAndNotLiked(string decision)
    {
        var result = _validator.Validate(new CompleteComparisonRequest { ComparisonId = 5, Decision = decision });

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Validate_MissingDecision_ReturnsRequiredFields(string? decision)
    {
        var result = _validator.Validate(new CompleteComparisonRequest { ComparisonId = 5, Decision = decision });

        var error = Assert.Single(result.Errors);
        Assert.Equal(ErrorCodes.RequiredFields, error.ErrorCode);
    }

    [Theory]
    [InlineData("LIKED")]
    [InlineData("maybe")]
    public void Validate_UnknownDecision_ReturnsInvalidRequest(string decision)
    {
        var result = _validator.Validate(new CompleteComparisonRequest { ComparisonId = 5, Decision = decision });

        var error = Assert.Single(result.Errors);
        Assert.Equal(ErrorCodes.InvalidRequest, error.ErrorCode);
    }

    [Fact]
    public void Validate_ZeroComparisonId_ReturnsInvalidId()
    {
        var result = _validator.Validate(new CompleteComparisonRequest { ComparisonId = 0, Decision = "liked" });

        var error = Assert.Single(result.Errors);
        Assert.Equal(ErrorCodes.InvalidId, error.ErrorCode);
    }
}