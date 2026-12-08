using Lexora.Domain.Common;

namespace Lexora.Presentation.Services;

public sealed class ErrorMessageLocalizer(ILocalizationService localizationService) : IErrorMessageLocalizer
{
    private readonly ILocalizationService _localizationService = localizationService
        ?? throw new ArgumentNullException(nameof(localizationService));

    public string GetLocalizedMessage(string errorCode)
    {
        if (string.IsNullOrWhiteSpace(errorCode))
        {
            return _localizationService.GetString(ErrorCodes.InternalUnexpectedError);
        }

        var localized = _localizationService.GetString(errorCode);
        if (string.Equals(localized, errorCode, StringComparison.Ordinal))
        {
            return _localizationService.GetString(ErrorCodes.InternalUnexpectedError);
        }

        return localized;
    }

    public string GetLocalizedMessage(AppError error)
    {
        ArgumentNullException.ThrowIfNull(error);

        var key = !string.IsNullOrWhiteSpace(error.LocalizationKey) ? error.LocalizationKey : error.Code;
        var localized = _localizationService.GetString(key);
        if (string.Equals(localized, key, StringComparison.Ordinal) && !string.Equals(key, error.Code, StringComparison.Ordinal))
        {
            localized = _localizationService.GetString(error.Code);
        }

        if (string.Equals(localized, key, StringComparison.Ordinal) || string.Equals(localized, error.Code, StringComparison.Ordinal))
        {
            return _localizationService.GetString(ErrorCodes.InternalUnexpectedError);
        }

        return localized;
    }
}
