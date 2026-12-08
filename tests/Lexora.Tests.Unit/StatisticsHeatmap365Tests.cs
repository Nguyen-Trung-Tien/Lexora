using FluentAssertions;
using Lexora.Application.Services;
using Lexora.Domain.Entities;
using Lexora.Domain.Enums;
using Lexora.Domain.Interfaces;
using Moq;
using Xunit;

namespace Lexora.Tests.Unit;

public class StatisticsHeatmap365Tests
{
    [Fact]
    public async Task GetActivityHeatmapAsync_Returns365SequentialDays_AndMapsLevels()
    {
        var vocabRepo = new Mock<IVocabularyRepository>();
        var reviewRepo = new Mock<IReviewRepository>();

        var nowUtc = DateTime.UtcNow;
        var logs = new List<StudyLog>();
        for (int i = 0; i < 12; i++)
        {
            logs.Add(new StudyLog
            {
                Id = Guid.NewGuid(),
                ReviewCardId = Guid.NewGuid(),
                Rating = ReviewRating.Good,
                CreatedAt = nowUtc
            });
        }

        reviewRepo.Setup(r => r.GetRecentLogsAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(logs);

        var service = new StatisticsService(vocabRepo.Object, reviewRepo.Object);

        var result = await service.GetActivityHeatmapAsync(365);

        result.Should().HaveCount(365);
        result[0].Date.Should().Be(DateOnly.FromDateTime(DateTime.Now).AddDays(-364));
        result[^1].Date.Should().Be(DateOnly.FromDateTime(DateTime.Now));
        result[^1].ReviewsCount.Should().Be(12);
        result[^1].CorrectCount.Should().Be(12);
        result[^1].HeatmapLevel.Should().Be(3); // >= 10 reviews -> level 3
    }
}
