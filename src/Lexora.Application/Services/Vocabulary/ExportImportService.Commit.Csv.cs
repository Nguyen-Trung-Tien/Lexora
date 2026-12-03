using Lexora.Application.Common;
using Lexora.Application.DTOs;
using Lexora.Application.Interfaces;
using Lexora.Domain.Entities;
using Lexora.Domain.Enums;

namespace Lexora.Application.Services;

public partial class ExportImportService
{
    public async Task<ImportResult> ImportFromCsvAsync(
        string csvContent,
        ImportConflictResolution conflictResolution = ImportConflictResolution.Skip,
        CancellationToken cancellationToken = default,
        IProgress<ProgressReport>? progress = null)
    {
        int imported = 0;
        int updated = 0;
        int skipped = 0;
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(csvContent))
        {
            return new ImportResult(0, 0, new List<string> { "CSV content is empty" }, 0);
        }

        if (csvContent.Length > MaxImportPayloadLength)
        {
            return new ImportResult(0, 0, new List<string> { $"Payload exceeds maximum allowed size of {MaxImportPayloadLength / (1024 * 1024)} MB" }, 0);
        }

        var throttler = new ProgressThrottler(progress);

        try
        {
            throttler.Report(5, 0, 0, "Đang phân tích cấu trúc CSV...", "Parsing CSV rows...", force: true);
            var records = ParseCsvRecords(csvContent);
            if (records.Count <= 1)
            {
                return new ImportResult(0, 0, new List<string> { "CSV content has no data rows" }, 0);
            }

            int total = records.Count - 1;
            throttler.Report(10, 0, total, $"Đã tìm thấy {total} dòng từ vựng...", "Querying metadata...", force: true);

            var rawTopics = await _vocabRepo.GetAllTopicsAsync(cancellationToken);
            var allTopics = BuildTopicLookup(rawTopics);

            var rawTags = await _vocabRepo.GetAllExamTagsAsync(cancellationToken);
            var allExamTags = BuildExamTagLookup(rawTags);

            var seenTerms = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var dataRows = records.Skip(1).ToList();

            await _unitOfWork.BeginTransactionAsync(cancellationToken);
            try
            {
                for (int chunkStart = 0; chunkStart < dataRows.Count; chunkStart += ImportBatchSize)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var chunk = dataRows.Skip(chunkStart).Take(ImportBatchSize).ToList();

                    var chunkTerms = chunk
                        .Where(cols => cols.Count > 0 && !string.IsNullOrWhiteSpace(cols[0]))
                        .Select(cols => cols[0].Trim().ToLowerInvariant())
                        .Distinct()
                        .ToList();

                    IReadOnlyDictionary<string, Word>? existingDict = null;
                    try
                    {
                        existingDict = await _vocabRepo.GetWordsByTermsWithDetailsAsync(chunkTerms, cancellationToken);
                    }
                    catch
                    {
                        existingDict = null;
                    }

                    if (existingDict == null)
                    {
                        var fallbackDict = new Dictionary<string, Word>(StringComparer.OrdinalIgnoreCase);
                        foreach (var termKey in chunkTerms)
                        {
                            var w = await _vocabRepo.GetByTermAsync(termKey, cancellationToken);
                            if (w != null) fallbackDict[termKey] = w;
                        }
                        existingDict = fallbackDict;
                    }

                    int currentCount = chunkStart;
                    foreach (var columns in chunk)
                    {
                        currentCount++;
                        if (columns.Count == 0 || string.IsNullOrWhiteSpace(columns[0]))
                        {
                            skipped++;
                            continue;
                        }

                        string term = columns[0].Trim();
                        string normalized = NormalizeTerm(term);

                        if (!seenTerms.Add(normalized))
                        {
                            skipped++;
                            continue;
                        }

                        CefrLevel level = CefrLevel.None;
                        if (columns.Count > 1)
                        {
                            level = ParseCefrLevel(columns[1].Trim(), CefrLevel.None);
                        }

                        var posList = columns.Count > 2
                            ? ParseMultiplePartsOfSpeech(columns[2].Trim(), PartOfSpeech.Noun)
                            : new List<PartOfSpeech> { PartOfSpeech.Noun };
                        var primaryPos = posList.Count > 0 ? posList[0] : PartOfSpeech.Noun;

                        string? phoneticUk = columns.Count > 3 && !string.IsNullOrWhiteSpace(columns[3]) ? columns[3].Trim() : null;
                        string? phoneticUs = columns.Count > 4 && !string.IsNullOrWhiteSpace(columns[4]) ? columns[4].Trim() : null;
                        string meaningsVi = columns.Count > 5 ? columns[5].Trim() : term;
                        string examplesText = columns.Count > 6 ? columns[6].Trim() : "";
                        string topicsText = columns.Count > 7 ? columns[7].Trim() : "";
                        string examTagsText = columns.Count > 8 ? columns[8].Trim() : "";
                        string? notes = columns.Count > 9 ? columns[9].Trim() : null;

                        if (existingDict.TryGetValue(normalized, out var existing))
                        {
                            if (conflictResolution == ImportConflictResolution.Overwrite)
                            {
                                if (level != CefrLevel.None) existing.Level = level;
                                if (!string.IsNullOrWhiteSpace(phoneticUk)) existing.PhoneticUk = phoneticUk;
                                if (!string.IsNullOrWhiteSpace(phoneticUs)) existing.PhoneticUs = phoneticUs;
                                if (!string.IsNullOrWhiteSpace(notes)) existing.Notes = notes;
                                existing.PrimaryPartOfSpeech = primaryPos;
                                existing.UpdatedAt = DateTime.UtcNow;

                                _vocabRepo.RemoveWordChildren(existing);

                                var parsedMeanings = ParseMeaningsFromCsv(term, meaningsVi, posList, primaryPos, examplesText);
                                var newMeanings = new List<WordMeaning>();
                                int mIdx = 0;
                                foreach (var pm in parsedMeanings)
                                {
                                    var meaning = new WordMeaning
                                    {
                                        WordId = existing.Id,
                                        PartOfSpeech = pm.PartOfSpeech,
                                        DefinitionVi = pm.ResolvedDefinitionVi,
                                        DefinitionEn = pm.ResolvedDefinitionEn,
                                        Explanation = pm.Explanation,
                                        OrderIndex = mIdx++
                                    };

                                    foreach (var ex in pm.Examples)
                                    {
                                        if (!string.IsNullOrWhiteSpace(ex.ResolvedSentenceEn))
                                        {
                                            meaning.Examples.Add(new ExampleSentence
                                            {
                                                WordMeaningId = meaning.Id,
                                                SentenceEn = ex.ResolvedSentenceEn,
                                                SentenceVi = ex.ResolvedSentenceVi
                                            });
                                        }
                                    }
                                    newMeanings.Add(meaning);
                                    existing.Meanings.Add(meaning);
                                }
                                if (newMeanings.Count > 0)
                                {
                                    _vocabRepo.AddMeanings(newMeanings);
                                }

                                await _vocabRepo.UpdateAsync(existing, cancellationToken);
                                updated++;
                            }
                            else
                            {
                                skipped++;
                            }
                            continue;
                        }

                        var word = new Word
                        {
                            Term = term,
                            NormalizedTerm = normalized,
                            Level = level,
                            PrimaryPartOfSpeech = primaryPos,
                            PhoneticUk = phoneticUk,
                            PhoneticUs = phoneticUs,
                            Notes = notes
                        };

                        var generatedMeanings = ParseMeaningsFromCsv(term, meaningsVi, posList, primaryPos, examplesText);
                        foreach (var gm in generatedMeanings)
                        {
                            var meaning = new WordMeaning
                            {
                                WordId = word.Id,
                                PartOfSpeech = gm.PartOfSpeech,
                                DefinitionVi = gm.DefinitionVi,
                                DefinitionEn = gm.DefinitionEn,
                                Explanation = gm.Explanation,
                                OrderIndex = word.Meanings.Count
                            };
                            foreach (var ex in gm.Examples)
                            {
                                meaning.Examples.Add(new ExampleSentence
                                {
                                    WordMeaningId = meaning.Id,
                                    SentenceEn = ex.SentenceEn,
                                    SentenceVi = ex.SentenceVi
                                });
                            }
                            word.Meanings.Add(meaning);
                        }

                        if (!string.IsNullOrWhiteSpace(topicsText))
                        {
                            var topicTokens = topicsText.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                            foreach (var tname in topicTokens)
                            {
                                if (allTopics.TryGetValue(tname.ToLowerInvariant(), out var topic))
                                {
                                    word.WordTopics.Add(new WordTopic { WordId = word.Id, TopicId = topic.Id });
                                }
                            }
                        }

                        if (!string.IsNullOrWhiteSpace(examTagsText))
                        {
                            var tagTokens = examTagsText.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                            foreach (var etname in tagTokens)
                            {
                                if (allExamTags.TryGetValue(etname.ToLowerInvariant(), out var examTag))
                                {
                                    word.WordExamTags.Add(new WordExamTag { WordId = word.Id, ExamTagId = examTag.Id });
                                }
                            }
                        }

                        word.ReviewCard = new ReviewCard
                        {
                            WordId = word.Id,
                            Status = LearningStatus.New,
                            NextReviewAt = DateTime.UtcNow
                        };

                        await _vocabRepo.AddAsync(word, cancellationToken);
                        imported++;
                    }

                    if (chunkStart + ImportBatchSize < dataRows.Count)
                    {
                        await _unitOfWork.SaveChangesAsync(cancellationToken);
                        _unitOfWork.ClearTracker();
                    }

                    int pct = (int)((double)Math.Min(currentCount, total) / total * 75) + 15;
                    throttler.Report(pct, currentCount, total, $"Đang xử lý CSV: {currentCount} / {total}", chunk[^1].Count > 0 ? chunk[^1][0] : null);
                }

                throttler.Report(95, total, total, "Đang ghi dữ liệu vào cơ sở dữ liệu...", "Committing transaction...", force: true);
                await _unitOfWork.SaveChangesAsync(cancellationToken);
                await _unitOfWork.CommitTransactionAsync(cancellationToken);
                _unitOfWork.ClearTracker();
                throttler.Report(100, total, total, "Nhập CSV hoàn tất!", "Complete.", force: true);
            }
            catch (Exception)
            {
                await _unitOfWork.RollbackTransactionAsync(CancellationToken.None);
                throw;
            }
        }
        catch (Exception ex)
        {
            errors.Add($"Error parsing CSV: {ex.Message}");
        }

        return new ImportResult(imported, skipped, errors, updated);
    }
}
