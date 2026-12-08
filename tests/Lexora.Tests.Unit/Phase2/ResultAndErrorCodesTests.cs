using System.Reflection;
using FluentAssertions;
using Lexora.Domain.Common;

namespace Lexora.Tests.Unit.Phase2;

public class ResultAndErrorCodesTests
{
    [Fact]
    public void ResultGeneric_WhenSuccess_ExposesValueAndMatchesOnSuccess()
    {
        var result = Result<int, AppError>.Success(42);

        result.IsSuccess.Should().BeTrue();
        result.IsFailure.Should().BeFalse();
        result.Value.Should().Be(42);
        result.Map(x => x * 2).Value.Should().Be(84);
        result.Match(v => v.ToString(), _ => "err").Should().Be("42");
    }

    [Fact]
    public void ResultGeneric_WhenFailure_ExposesErrorAndCorrelationId()
    {
        var details = new Dictionary<string, object?> { ["maxBytes"] = 20_971_520L };
        var error = AppError.Create(ErrorCodes.IoPayloadTooLarge, "corr-123", details);
        var result = Result<string, AppError>.Failure(error);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be(ErrorCodes.IoPayloadTooLarge);
        result.Error.CorrelationId.Should().Be("corr-123");
        result.Error.Details.Should().ContainKey("maxBytes");
        result.Match(_ => "ok", e => e.Code).Should().Be(ErrorCodes.IoPayloadTooLarge);
    }

    [Fact]
    public void ErrorCodes_AllConstants_AreUniqueAndContainNoProse()
    {
        var fields = typeof(ErrorCodes)
            .GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)
            .Where(f => f.IsLiteral && !f.IsInitOnly && f.FieldType == typeof(string))
            .Select(f => (Name: f.Name, Value: (string)f.GetRawConstantValue()!))
            .ToList();

        fields.Should().NotBeEmpty();
        fields.Select(f => f.Value).Should().OnlyHaveUniqueItems();

        foreach (var (_, value) in fields)
        {
            value.Should().NotBeNullOrWhiteSpace();
            value.Should().NotContain(" ");
            value.Should().MatchRegex("^[A-Z0-9_]+$");
        }
    }
}
