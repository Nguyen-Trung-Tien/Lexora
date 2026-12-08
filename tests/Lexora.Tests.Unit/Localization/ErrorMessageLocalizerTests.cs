using System.Reflection;
using FluentAssertions;
using Lexora.Domain.Common;
using Lexora.Presentation.Services;

namespace Lexora.Tests.Unit.Localization;

public class ErrorMessageLocalizerTests
{
    [Theory]
    [InlineData("vi-VN")]
    [InlineData("en-US")]
    public void Localize_AllErrorCodes_ShouldReturnNonEmptyLocalizedMessage(string language)
    {
        var localization = new LocalizationService();
        localization.SetLanguage(language);
        var localizer = new ErrorMessageLocalizer(localization);

        var errorCodes = typeof(ErrorCodes)
            .GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)
            .Where(f => f.IsLiteral && !f.IsInitOnly && f.FieldType == typeof(string))
            .Select(f => (string)f.GetRawConstantValue()!)
            .ToList();

        errorCodes.Should().NotBeEmpty();

        foreach (var code in errorCodes)
        {
            var message = localizer.GetLocalizedMessage(AppError.Create(code));
            message.Should().NotBeNullOrWhiteSpace($"ErrorCode '{code}' must localize in '{language}'.");
            message.Should().NotBe(code, $"ErrorCode '{code}' should have a human-readable translation in '{language}'.");
        }
    }
}
