using Lexora.Domain.Common;

namespace Lexora.Presentation.Services;

/// <summary>
/// Maps standardized <see cref="ErrorCodes"/> and <see cref="AppError"/> instances
/// 1-to-1 to localized user-facing messages in the active culture (vi-VN / en-US).
/// </summary>
public interface IErrorMessageLocalizer
{
    string GetLocalizedMessage(string errorCode);
    string GetLocalizedMessage(AppError error);
}
