using FluentAssertions;
using Lexora.Domain.Common;

namespace Lexora.Tests.Unit.Domain;

public class ResultTests
{
    [Fact]
    public void Success_ShouldExposeValue_AndMatchOnSuccess()
    {
        var result = Result<int>.Success(42);

        result.IsSuccess.Should().BeTrue();
        result.IsFailure.Should().BeFalse();
        result.Value.Should().Be(42);
        result.Match(v => v * 2, _ => -1).Should().Be(84);
    }

    [Fact]
    public void Failure_ShouldExposeAppError_AndThrowOnValueAccess()
    {
        var error = new AppError(ErrorCodes.DbLocked, "Err_DbLocked", "SQLITE_BUSY");
        var result = Result<string>.Failure(error);

        result.IsFailure.Should().BeTrue();
        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Be(error);

        Action act = () => _ = result.Value;
        act.Should().Throw<InvalidOperationException>()
            .WithMessage($"*{ErrorCodes.DbLocked}*");
    }

    [Fact]
    public void VoidResult_ShouldSupportSuccessAndFailure()
    {
        var ok = Result.Success();
        ok.IsSuccess.Should().BeTrue();
        ok.Match(() => "ok", err => err.Code).Should().Be("ok");

        var fail = Result.Failure(new AppError(ErrorCodes.IoConfigCorrupted, "Err_ConfigCorrupted"));
        fail.IsFailure.Should().BeTrue();
        fail.Match(() => "ok", err => err.Code).Should().Be(ErrorCodes.IoConfigCorrupted);
    }
}
