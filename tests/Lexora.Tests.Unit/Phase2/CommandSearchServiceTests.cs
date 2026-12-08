using FluentAssertions;
using Lexora.Application.DTOs.Search;
using Lexora.Application.Services.Search;
using Lexora.Domain.Common;
using Lexora.Domain.Entities;
using Lexora.Domain.Entities.Phrases;
using Lexora.Domain.Enums;
using Lexora.Domain.Interfaces;
using Moq;

namespace Lexora.Tests.Unit.Phase2;

public class CommandSearchServiceTests
{
    private readonly Mock<IVocabularyRepository> _vocabRepo = new();
    private readonly Mock<IGrammarRepository> _grammarRepo = new();
    private readonly Mock<IConversationPhraseRepository> _phraseRepo = new();

    private CommandSearchService CreateSut() => new(
        _vocabRepo.Object,
        _grammarRepo.Object,
        _phraseRepo.Object);

    [Fact]
    public async Task SearchAsync_AggregatesAllSourcesAndRespectsLimit()
    {
        _vocabRepo.Setup(r => r.SearchAsync("test", null, null, null, null, null, 0, It.IsAny<int>(), null, true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Word>
            {
                new() { Id = Guid.NewGuid(), Term = "testify", Meanings = [new WordMeaning { DefinitionVi = "lam chung" }] }
            });

        _grammarRepo.Setup(r => r.GetFilteredPagedAsync(0, It.IsAny<int>(), null, null, null, "test", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<GrammarRule>
            {
                new() { Id = Guid.NewGuid(), Title = "Test Inversion", Structure = "Aux + S + V" }
            });

        _phraseRepo.Setup(r => r.GetFilteredAsync(null, null, null, "test", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ConversationPhrase>
            {
                new() { Id = Guid.NewGuid(), PromptSentence = "Put to the test", PromptTranslation = "Thu thach" }
            });

        var sut = CreateSut();
        var result = await sut.SearchAsync("test", maxResults: 5);

        result.IsSuccess.Should().BeTrue();
        result.Value.Count.Should().BeLessThanOrEqualTo(5);
        result.Value.Select(i => i.Category).Should().Contain(CommandSearchCategory.Vocabulary);
        result.Value.Select(i => i.Category).Should().Contain(CommandSearchCategory.Grammar);
        result.Value.Select(i => i.Category).Should().Contain(CommandSearchCategory.Phrase);
    }

    [Fact]
    public async Task SearchAsync_WhenCancelled_ReturnsInternalTaskCancelled()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        var sut = CreateSut();
        var result = await sut.SearchAsync("hello", cancellationToken: cts.Token);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be(ErrorCodes.InternalTaskCancelled);
    }

    [Theory]
    [InlineData("topic", "Hub_Lexicon_Topics")]
    [InlineData("homophone", "Hub_Lexicon_Homophones")]
    [InlineData("phrase", "Hub_Grammar_Phrases")]
    [InlineData("mnemonic", "Hub_Grammar_MemoryTips")]
    [InlineData("help", "Hub_Help")]
    public async Task SearchAsync_ContainsRestoredHubNavigationRoutes(string query, string expectedRoute)
    {
        _vocabRepo.Setup(r => r.SearchAsync(query, null, null, null, null, null, 0, It.IsAny<int>(), null, true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Word>());
        _grammarRepo.Setup(r => r.GetFilteredPagedAsync(0, It.IsAny<int>(), null, null, null, query, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<GrammarRule>());
        _phraseRepo.Setup(r => r.GetFilteredAsync(null, null, null, query, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<ConversationPhrase>());

        var sut = CreateSut();
        var result = await sut.SearchAsync(query, maxResults: 20);

        result.IsSuccess.Should().BeTrue();
        result.Value.Select(x => x.RouteOrActionId).Should().Contain(expectedRoute);
    }
}
