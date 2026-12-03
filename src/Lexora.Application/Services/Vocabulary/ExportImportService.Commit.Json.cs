using Lexora.Application.Common;
using Lexora.Application.DTOs;
using Lexora.Application.Interfaces;
using Lexora.Domain.Entities;
using Lexora.Domain.Enums;

namespace Lexora.Application.Services;

public partial class ExportImportService
{
    public async Task<ImportResult> ImportFromJsonAsync(
        string jsonContent,
        ImportConflictResolution conflictResolution = ImportConflictResolution.Skip,
        CancellationToken cancellationToken = default,
        IProgress<ProgressReport>? progress = null)
    {
        int imported = 0;
        int updated = 0;
        int skipped = 0;
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(jsonContent))
        {
            return new ImportResult(0, 0, new List<string> { "JSON data is empty" }, 0);
        }

        if (jsonContent.Length > MaxImportPayloadLength)
        {
            return new ImportResult(0, 0, new List<string> { $"Payload exceeds maximum allowed size of {MaxImportPayloadLength / (1024 * 1024)} MB" }, 0);
        }

        var trimmedJson = jsonContent.Trim();
        if (trimmedJson.StartsWith("```", StringComparison.Ordinal))
        {
            var firstNl = trimmedJson.IndexOf('\n');
            if (firstNl >= 0)
            {
                trimmedJson = trimmedJson.Substring(firstNl + 1);
            }
            var lastFence = trimmedJson.LastIndexOf("```", StringComparison.Ordinal);
            if (lastFence >= 0)
            {
                trimmedJson = trimmedJson.Substring(0, lastFence);
            }
            trimmedJson = trimmedJson.Trim();
        }

        var throttler = new ProgressThrottler(progress);
        throttler.Report(5, 0, 0, "Đang phân tích cấu trúc JSON...", "Parsing JSON buffer...", force: true);

        try
        {
            var list = DeserializeWordsJson(trimmedJson);
            if (list == null || list.Count == 0)
            {
                return new ImportResult(0, 0, new List<string> { "JSON data is empty or invalid" }, 0);
            }

            int total = list.Count;
            throttler.Report(10, 0, total, $"Đã tìm thấy {total} từ vựng. Đang chuẩn bị cơ sở dữ liệu...", "Querying metadata...", force: true);

            var rawTopics = await _vocabRepo.GetAllTopicsAsync(cancellationToken);
            var allTopics = BuildTopicLookup(rawTopics);

            var rawTags = await _vocabRepo.GetAllExamTagsAsync(cancellationToken);
            var allExamTags = BuildExamTagLookup(rawTags);

            HashSet<string>? existingTermsSet = null;
            if (conflictResolution == ImportConflictResolution.Skip)
            {
                try
                {
                    existingTermsSet = await _vocabRepo.GetAllNormalizedTermsAsync(cancellationToken);
                }
                catch
                {
                    existingTermsSet = null;
                }
            }

            var seenTerms = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            await _unitOfWork.BeginTransactionAsync(cancellationToken);
            try
            {
                int current = 0;
                for (int chunkStart = 0; chunkStart < total; chunkStart += ImportBatchSize)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var chunk = list.Skip(chunkStart).Take(ImportBatchSize).ToList();

                    IReadOnlyDictionary<string, Word>? existingWordsMap = null;
                    if (conflictResolution == ImportConflictResolution.Overwrite)
                    {
                        var normalizedTerms = chunk.Select(x => x.ResolvedTerm.Trim().ToLowerInvariant()).Where(t => !string.IsNullOrEmpty(t)).Distinct().ToList();
                        try
                        {
                            existingWordsMap = await _vocabRepo.GetWordsByTermsWithDetailsAsync(normalizedTerms, cancellationToken);
                        }
                        catch
                        {
                            existingWordsMap = null;
                        }
                    }

                    foreach (var item in chunk)
                    {
                        current++;
                        string term = item.ResolvedTerm;
                        if (string.IsNullOrWhiteSpace(term))
                        {
                            skipped++;
                            continue;
                        }

                        var normalized = NormalizeTerm(term);

                        if (!seenTerms.Add(normalized))
                        {
                            skipped++;
                            continue;
                        }

                        if (conflictResolution == ImportConflictResolution.Skip && existingTermsSet != null && existingTermsSet.Contains(normalized))
                        {
                            skipped++;
                            continue;
                        }

                        Word? existing = null;
                        if (conflictResolution == ImportConflictResolution.Overwrite || existingTermsSet == null)
                        {
                            if (existingWordsMap != null)
                            {
                                existingWordsMap.TryGetValue(normalized, out existing);
                            }
                            else
                            {
                                existing = await _vocabRepo.GetByTermAsync(normalized, cancellationToken);
                            }
                        }

                        if (existing != null)
                        {
                            if (conflictResolution == ImportConflictResolution.Overwrite)
                            {
                                if (item.Level != CefrLevel.None) existing.Level = item.Level;
                                if (!string.IsNullOrWhiteSpace(item.ResolvedPhoneticUk)) existing.PhoneticUk = item.ResolvedPhoneticUk;
                                if (!string.IsNullOrWhiteSpace(item.ResolvedPhoneticUs)) existing.PhoneticUs = item.ResolvedPhoneticUs;
                                if (!string.IsNullOrWhiteSpace(item.Notes)) existing.Notes = item.Notes;
                                if (item.PrimaryPartOfSpeech != 0) existing.PrimaryPartOfSpeech = item.PrimaryPartOfSpeech;
                                existing.UpdatedAt = DateTime.UtcNow;

                                _vocabRepo.RemoveWordChildren(existing);

                                int mIdx = 0;
                                var newMeanings = new List<WordMeaning>();
                                foreach (var m in item.Meanings)
                                {
                                    var meaning = new WordMeaning
                                    {
                                        WordId = existing.Id,
                                        PartOfSpeech = m.PartOfSpeech != 0 ? m.PartOfSpeech : existing.PrimaryPartOfSpeech,
                                        DefinitionVi = m.ResolvedDefinitionVi,
                                        DefinitionEn = m.ResolvedDefinitionEn,
                                        Explanation = m.Explanation,
                                        OrderIndex = mIdx++
                                    };

                                    foreach (var ex in m.Examples)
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

                                if (existing.Meanings.Count == 0 && !string.IsNullOrWhiteSpace(item.ResolvedDefinitionVi))
                                {
                                    var meaning = new WordMeaning
                                    {
                                        WordId = existing.Id,
                                        PartOfSpeech = existing.PrimaryPartOfSpeech,
                                        DefinitionVi = item.ResolvedDefinitionVi,
                                        DefinitionEn = item.ResolvedDefinitionEn,
                                        OrderIndex = 0
                                    };
                                    newMeanings.Add(meaning);
                                    existing.Meanings.Add(meaning);
                                }

                                if (newMeanings.Count > 0)
                                {
                                    _vocabRepo.AddMeanings(newMeanings);
                                }

                                var newTopics = new List<WordTopic>();
                                foreach (var tname in item.ResolvedTopics)
                                {
                                    var lower = tname.Trim().ToLowerInvariant();
                                    if (!allTopics.TryGetValue(lower, out var topic))
                                    {
                                        topic = new Topic { Name = tname.Trim() };
                                        await _vocabRepo.AddTopicAsync(topic, cancellationToken);
                                        allTopics[lower] = topic;
                                    }
                                    if (!existing.WordTopics.Any(wt => wt.TopicId == topic.Id))
                                    {
                                        var wt = new WordTopic { WordId = existing.Id, TopicId = topic.Id };
                                        existing.WordTopics.Add(wt);
                                        newTopics.Add(wt);
                                    }
                                }
                                if (newTopics.Count > 0)
                                {
                                    _vocabRepo.AddWordTopics(newTopics);
                                }

                                var newTags = new List<WordExamTag>();
                                foreach (var etname in item.ResolvedExamTags)
                                {
                                    var lower = etname.Trim().ToLowerInvariant();
                                    if (!allExamTags.TryGetValue(lower, out var examTag))
                                    {
                                        var examType = ExamType.General;
                                        if (lower.Contains("toeic")) examType = ExamType.Toeic;
                                        else if (lower.Contains("ielts")) examType = ExamType.Ielts;
                                        else if (lower.Contains("vstep")) examType = ExamType.Vstep;

                                        examTag = new ExamTag { Name = etname.Trim(), Type = examType };
                                        await _vocabRepo.AddExamTagAsync(examTag, cancellationToken);
                                        allExamTags[lower] = examTag;
                                    }
                                    if (!existing.WordExamTags.Any(wet => wet.ExamTagId == examTag.Id))
                                    {
                                        var wet = new WordExamTag { WordId = existing.Id, ExamTagId = examTag.Id };
                                        existing.WordExamTags.Add(wet);
                                        newTags.Add(wet);
                                    }
                                }
                                if (newTags.Count > 0)
                                {
                                    _vocabRepo.AddWordExamTags(newTags);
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

                        var primaryPos = item.PrimaryPartOfSpeech != 0
                            ? item.PrimaryPartOfSpeech
                            : (item.Meanings.FirstOrDefault(m => m.PartOfSpeech != 0)?.PartOfSpeech ?? (!string.IsNullOrWhiteSpace(item.Pos) ? ParsePartOfSpeech(item.Pos) : PartOfSpeech.Noun));

                        var word = new Word
                        {
                            Term = term,
                            NormalizedTerm = normalized,
                            PhoneticUk = item.ResolvedPhoneticUk,
                            PhoneticUs = item.ResolvedPhoneticUs,
                            Level = item.Level,
                            PrimaryPartOfSpeech = primaryPos,
                            Notes = item.Notes
                        };

                        int idx = 0;
                        foreach (var m in item.Meanings)
                        {
                            var meaningPos = m.PartOfSpeech != 0 ? m.PartOfSpeech : (!string.IsNullOrWhiteSpace(m.Pos) ? ParsePartOfSpeech(m.Pos) : primaryPos);
                            var meaning = new WordMeaning
                            {
                                WordId = word.Id,
                                PartOfSpeech = meaningPos,
                                DefinitionVi = m.ResolvedDefinitionVi,
                                DefinitionEn = m.ResolvedDefinitionEn,
                                Explanation = m.Explanation,
                                OrderIndex = idx++
                            };

                            foreach (var ex in m.Examples)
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

                            word.Meanings.Add(meaning);
                        }

                        if (word.Meanings.Count == 0 && !string.IsNullOrWhiteSpace(item.ResolvedDefinitionVi))
                        {
                            word.Meanings.Add(new WordMeaning
                            {
                                WordId = word.Id,
                                PartOfSpeech = word.PrimaryPartOfSpeech,
                                DefinitionVi = item.ResolvedDefinitionVi,
                                DefinitionEn = item.ResolvedDefinitionEn,
                                OrderIndex = 0
                            });
                        }
                        else if (word.Meanings.Count == 0)
                        {
                            word.Meanings.Add(new WordMeaning
                            {
                                WordId = word.Id,
                                PartOfSpeech = word.PrimaryPartOfSpeech,
                                DefinitionVi = term,
                                OrderIndex = 0
                            });
                        }

                        foreach (var tname in item.ResolvedTopics)
                        {
                            var lower = tname.Trim().ToLowerInvariant();
                            if (!allTopics.TryGetValue(lower, out var topic))
                            {
                                topic = new Topic { Name = tname.Trim() };
                                await _vocabRepo.AddTopicAsync(topic, cancellationToken);
                                allTopics[lower] = topic;
                            }
                            word.WordTopics.Add(new WordTopic { WordId = word.Id, TopicId = topic.Id });
                        }

                        foreach (var etname in item.ResolvedExamTags)
                        {
                            var lower = etname.Trim().ToLowerInvariant();
                            if (!allExamTags.TryGetValue(lower, out var examTag))
                            {
                                var examType = ExamType.General;
                                if (lower.Contains("toeic")) examType = ExamType.Toeic;
                                else if (lower.Contains("ielts")) examType = ExamType.Ielts;
                                else if (lower.Contains("vstep")) examType = ExamType.Vstep;

                                examTag = new ExamTag { Name = etname.Trim(), Type = examType };
                                await _vocabRepo.AddExamTagAsync(examTag, cancellationToken);
                                allExamTags[lower] = examTag;
                            }
                            word.WordExamTags.Add(new WordExamTag { WordId = word.Id, ExamTagId = examTag.Id });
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

                    if (chunkStart + ImportBatchSize < total)
                    {
                        await _unitOfWork.SaveChangesAsync(cancellationToken);
                        _unitOfWork.ClearTracker();
                    }

                    int pct = (int)((double)current / total * 80) + 15;
                    throttler.Report(pct, current, total, $"Đang xử lý: {current} / {total}", chunk[^1].ResolvedTerm);
                }

                throttler.Report(95, total, total, "Đang ghi dữ liệu vào cơ sở dữ liệu...", "Committing transaction...", force: true);
                await _unitOfWork.SaveChangesAsync(cancellationToken);
                await _unitOfWork.CommitTransactionAsync(cancellationToken);
                _unitOfWork.ClearTracker();
                throttler.Report(100, total, total, "Nhập dữ liệu hoàn tất!", "Complete.", force: true);
            }
            catch (Exception)
            {
                await _unitOfWork.RollbackTransactionAsync(CancellationToken.None);
                throw;
            }
        }
        catch (Exception ex)
        {
            errors.Add($"Error parsing JSON: {ex.Message}");
        }

        return new ImportResult(imported, skipped, errors, updated);
    }
}
