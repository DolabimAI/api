using DolApp.Application.UseCases.Comparisons.SwapItem;
using DolApp.Core.Errors;

namespace DolApp.Tests.UseCases.Comparisons;

/// swap gövdesi (C8, karar 3): categoryId ya da accessoryId'den tam olarak biri; accessoryId ile action zorunlu ve
/// "change" / "remove"; categoryId ile action olmaz; id'ler 0'dan büyük. Uygulamaya ilk hata döner.

public class SwapItemValidatorTests
{
    private readonly SwapItemValidator _validator = new();

    [Fact]
    public void Validate_AcceptsCategoryOnly()
    {
        var result = _validator.Validate(new SwapItemRequest { ComparisonId = 5, CategoryId = 1 });

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData("change")]
    [InlineData("remove")]
    public void Validate_AcceptsAccessoryWithAction(string action)
    {
        var result = _validator.Validate(new SwapItemRequest { ComparisonId = 5, AccessoryId = 40, Action = action });

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_NeitherCategoryNorAccessory_ReturnsRequiredFields()
    {
        var result = _validator.Validate(new SwapItemRequest { ComparisonId = 5 });

        var error = Assert.Single(result.Errors);
        Assert.Equal(ErrorCodes.RequiredFields, error.ErrorCode);
    }

    [Fact]
    public void Validate_BothCategoryAndAccessory_ReturnsRequiredFields()
    {
        var result = _validator.Validate(
            new SwapItemRequest { ComparisonId = 5, CategoryId = 1, AccessoryId = 40, Action = "change" });

        var error = Assert.Single(result.Errors);
        Assert.Equal(ErrorCodes.RequiredFields, error.ErrorCode);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Validate_AccessoryWithoutAction_ReturnsRequiredFields(string? action)
    {
        var result = _validator.Validate(new SwapItemRequest { ComparisonId = 5, AccessoryId = 40, Action = action });

        var error = Assert.Single(result.Errors);
        Assert.Equal(ErrorCodes.RequiredFields, error.ErrorCode);
    }

    [Theory]
    [InlineData("CHANGE")]
    [InlineData("delete")]
    public void Validate_AccessoryWithUnknownAction_ReturnsInvalidRequest(string action)
    {
        var result = _validator.Validate(new SwapItemRequest { ComparisonId = 5, AccessoryId = 40, Action = action });

        var error = Assert.Single(result.Errors);
        Assert.Equal(ErrorCodes.InvalidRequest, error.ErrorCode);
    }

    [Fact]
    public void Validate_CategoryWithAction_ReturnsInvalidRequest()
    {
        var result = _validator.Validate(new SwapItemRequest { ComparisonId = 5, CategoryId = 1, Action = "change" });

        var error = Assert.Single(result.Errors);
        Assert.Equal(ErrorCodes.InvalidRequest, error.ErrorCode);
    }

    [Fact]
    public void Validate_ZeroIds_ReturnInvalidId()
    {
        var categoryResult = _validator.Validate(new SwapItemRequest { ComparisonId = 5, CategoryId = 0 });
        var accessoryResult = _validator.Validate(
            new SwapItemRequest { ComparisonId = 5, AccessoryId = 0, Action = "remove" });
        var comparisonResult = _validator.Validate(new SwapItemRequest { ComparisonId = 0, CategoryId = 1 });

        Assert.Equal(ErrorCodes.InvalidId, Assert.Single(categoryResult.Errors).ErrorCode);
        Assert.Equal(ErrorCodes.InvalidId, Assert.Single(accessoryResult.Errors).ErrorCode);
        Assert.Equal(ErrorCodes.InvalidId, Assert.Single(comparisonResult.Errors).ErrorCode);
    }
}