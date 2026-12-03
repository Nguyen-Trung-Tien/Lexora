using Lexora.Application.Common;
using Lexora.Application.DTOs;
using Lexora.Application.Interfaces;
using Lexora.Domain.Entities;
using Lexora.Domain.Enums;

namespace Lexora.Application.Services;

public partial class ExportImportService
{
    public async Task<ImportResult> ImportSmartAsync(
        string content,
        string? fileNameHint = null,
        ImportConflictResolution conflictResolution = ImportConflictResolution.Skip,
        CancellationToken cancellationToken = default,
        IProgress<ProgressReport>? progress = null)
    {
        ArgumentNullException.ThrowIfNull(content);

        if (content.Length > MaxImportPayloadLength)
        {
            return new ImportResult(0, 0, new List<string> { $"Payload exceeds maximum allowed size of {MaxImportPayloadLength / (1024 * 1024)} MB" }, 0);
        }

        var format = SmartContentDetector.DetectFormat(content, fileNameHint);
        return format switch
        {
            DataFormat.Json => await ImportFromJsonAsync(content, conflictResolution, cancellationToken, progress),
            DataFormat.Csv => await ImportFromCsvAsync(content, conflictResolution, cancellationToken, progress),
            _ => await ImportFromTxtAsync(content, conflictResolution, cancellationToken, progress)
        };
    }

    public async Task<SmartImportCommitResultDto> CommitSmartImportAsync(
        SmartImportCommitRequestDto request,
        CancellationToken cancellationToken = default,
        IProgress<ProgressReport>? progress = null)
    {
        int imported = 0;
        int updated = 0;
        int skipped = 0;
        var errors = new List<string>();

        var selectedItems = request.Items.Where(i => i.IsSelected && i.IsValid).ToList();
        if (selectedItems.Count == 0)
        {
            return new SmartImportCommitResultDto(0, 0, 0, new List<string> { "Không có mục hợp lệ nào được chọn / No valid items selected." });
        }

        var throttler = new ProgressThrottler(progress);
        throttler.Report(5, 0, selectedItems.Count, "Chuẩn bị giao dịch nhập dữ liệu...", "Preparing transaction...", force: true);

        // 1. In-batch de-duplication
        var processedItems = new List<SmartImportItemDto>();
        var seenInBatch = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var item in selectedItems)
        {
            var norm = NormalizeTerm(item.Term);
            if (string.IsNullOrEmpty(norm)) continue;

            if (request.ConflictResolution == ImportConflictResolution.Skip)
            {
                if (seenInBatch.Add(norm))
                {
                    processedItems.Add(item);
                }
                else
                {
                    skipped++;
                }
            }
            else // Overwrite
            {
                var existingIdx = processedItems.FindIndex(p => NormalizeTerm(p.Term) == norm);
                if (existingIdx >= 0)
                {
                    var existingItem = processedItems[existingIdx];
                    var combinedMeanings = new List<WordMeaningCreateDto>();
                    if (existingItem.RichMeanings != null) combinedMeanings.AddRange(existingItem.RichMeanings);
                    else
                    {
                        combinedMeanings.Add(new WordMeaningCreateDto(
                            existingItem.PartOfSpeech != 0 ? existingItem.PartOfSpeech : PartOfSpeech.Noun,
                            existingItem.DefinitionVi,
                            existingItem.DefinitionEn,
                            null,
                            !string.IsNullOrWhiteSpace(existingItem.Examples)
                                ? [new ExampleSentenceCreateDto(existingItem.Examples, string.Empty, null)]
                                : []));
                    }

                    if (item.RichMeanings != null) combinedMeanings.AddRange(item.RichMeanings);
                    else
                    {
                        combinedMeanings.Add(new WordMeaningCreateDto(
                            item.PartOfSpeech != 0 ? item.PartOfSpeech : PartOfSpeech.Noun,
                            item.DefinitionVi,
                            item.DefinitionEn,
                            null,
                            !string.IsNullOrWhiteSpace(item.Examples)
                                ? [new ExampleSentenceCreateDto(item.Examples, string.Empty, null)]
                                : []));
                    }

                    var allPos = combinedMeanings.Select(m => m.PartOfSpeech).Distinct().ToList();

                    processedItems[existingIdx] = existingItem with
                    {
                        Level = item.Level != CefrLevel.None ? item.Level : existingItem.Level,
                        PhoneticUk = item.PhoneticUk ?? existingItem.PhoneticUk,
                        PhoneticUs = item.PhoneticUs ?? existingItem.PhoneticUs,
                        Examples = string.Join("; ", new[] { existingItem.Examples, item.Examples }.Where(s => !string.IsNullOrWhiteSpace(s))),
                        Topics = string.Join("; ", new[] { existingItem.Topics, item.Topics }.Where(s => !string.IsNullOrWhiteSpace(s))),
                        ExamTags = string.Join("; ", new[] { existingItem.ExamTags, item.ExamTags }.Where(s => !string.IsNullOrWhiteSpace(s))),
                        RichMeanings = combinedMeanings,
                        AllPartsOfSpeech = allPos
                    };
                    updated++;
                }
                else
                {
                    seenInBatch.Add(norm);
                    processedItems.Add(item);
                }
            }
        }

        int total = processedItems.Count;
        if (total == 0)
        {
            return new SmartImportCommitResultDto(0, 0, skipped, errors);
        }

        // 2. Pre-fetch existing words from SQLite DB for all distinct terms in batch
        var distinctTerms = processedItems.Select(p => NormalizeTerm(p.Term)).Distinct().ToList();
        IReadOnlyDictionary<string, Word>? existingWordsMap = null;
        try
        {
            existingWordsMap = await _vocabRepo.GetWordsByTermsWithDetailsAsync(distinctTerms, cancellationToken);
        }
        catch
        {
            existingWordsMap = null;
        }

        // 3. Pre-fetch topics & exam tags (resilient lookup against duplicate DB records)
        var rawTopics = await _vocabRepo.GetAllTopicsAsync(cancellationToken);
        var allTopics = BuildTopicLookup(rawTopics);

        var rawTags = await _vocabRepo.GetAllExamTagsAsync(cancellationToken);
        var allExamTags = BuildExamTagLookup(rawTags);

        // 4. Begin single atomic transaction
        await _unitOfWork.BeginTransactionAsync(cancellationToken);

        try
        {
            int current = 0;
            foreach (var item in processedItems)
            {
                current++;
                cancellationToken.ThrowIfCancellationRequested();
                var norm = NormalizeTerm(item.Term);

                Word? existing = null;
                if (existingWordsMap != null)
                {
                    existingWordsMap.TryGetValue(norm, out existing);
                }
                else
                {
                    existing = await _vocabRepo.GetByTermAsync(item.Term, cancellationToken);
                }

                if (existing != null)
                {
                    if (request.ConflictResolution == ImportConflictResolution.Overwrite)
                    {
                        if (item.Level != CefrLevel.None) existing.Level = item.Level;
                        if (!string.IsNullOrWhiteSpace(item.PhoneticUk)) existing.PhoneticUk = SafeTruncateNullable(item.PhoneticUk, 100);
                        if (!string.IsNullOrWhiteSpace(item.PhoneticUs)) existing.PhoneticUs = SafeTruncateNullable(item.PhoneticUs, 100);
                        if (!string.IsNullOrWhiteSpace(item.Notes)) existing.Notes = SafeTruncateNullable(item.Notes, 2000);
                        if (item.PartOfSpeech != 0) existing.PrimaryPartOfSpeech = item.PartOfSpeech;
                        existing.UpdatedAt = DateTime.UtcNow;

                        _vocabRepo.RemoveWordChildren(existing);

                        var newMeanings = BuildWordMeanings(existing.Id, item);
                        foreach (var m in newMeanings)
                        {
                            existing.Meanings.Add(m);
                        }
                        if (newMeanings.Count > 0)
                        {
                            _vocabRepo.AddMeanings(newMeanings);
                        }

                        if (!string.IsNullOrWhiteSpace(item.Topics))
                        {
                            var tTokens = item.Topics.Split(new[] { ';', ',' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                            var newTopics = new List<WordTopic>();
                            foreach (var tname in tTokens)
                            {
                                var tlower = tname.ToLowerInvariant();
                                if (!allTopics.TryGetValue(tlower, out var top))
                                {
                                    top = new Topic { Name = SafeTruncate(tname, 100) };
                                    await _vocabRepo.AddTopicAsync(top, cancellationToken);
                                    allTopics[tlower] = top;
                                }
                                if (!existing.WordTopics.Any(wt => wt.TopicId == top.Id))
                                {
                                    var wt = new WordTopic { WordId = existing.Id, TopicId = top.Id };
                                    existing.WordTopics.Add(wt);
                                    newTopics.Add(wt);
                                }
                            }
                            if (newTopics.Count > 0)
                            {
                                _vocabRepo.AddWordTopics(newTopics);
                            }
                        }

                        if (!string.IsNullOrWhiteSpace(item.ExamTags))
                        {
                            var etTokens = item.ExamTags.Split(new[] { ';', ',' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                            var newTags = new List<WordExamTag>();
                            foreach (var etname in etTokens)
                            {
                                var etlower = etname.ToLowerInvariant();
                                if (!allExamTags.TryGetValue(etlower, out var et))
                                {
                                    var examType = ExamType.General;
                                    if (etlower.Contains("toeic")) examType = ExamType.Toeic;
                                    else if (etlower.Contains("ielts")) examType = ExamType.Ielts;
                                    else if (etlower.Contains("vstep")) examType = ExamType.Vstep;

                                    et = new ExamTag { Name = SafeTruncate(etname, 100), Type = examType };
                                    await _vocabRepo.AddExamTagAsync(et, cancellationToken);
                                    allExamTags[etlower] = et;
                                }
                                if (!existing.WordExamTags.Any(wet => wet.ExamTagId == et.Id))
                                {
                                    var wet = new WordExamTag { WordId = existing.Id, ExamTagId = et.Id };
                                    existing.WordExamTags.Add(wet);
                                    newTags.Add(wet);
                                }
                            }
                            if (newTags.Count > 0)
                            {
                                _vocabRepo.AddWordExamTags(newTags);
                            }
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
                    Term = SafeTruncate(item.Term, 150),
                    NormalizedTerm = norm,
                    PhoneticUk = SafeTruncateNullable(item.PhoneticUk, 100),
                    PhoneticUs = SafeTruncateNullable(item.PhoneticUs, 100),
                    Level = item.Level,
                    PrimaryPartOfSpeech = item.PartOfSpeech != 0 ? item.PartOfSpeech : PartOfSpeech.Noun,
                    Notes = SafeTruncateNullable(item.Notes, 2000),
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };

                var meanings = BuildWordMeanings(word.Id, item);
                foreach (var m in meanings)
                {
                    word.Meanings.Add(m);
                }

                if (!string.IsNullOrWhiteSpace(item.Topics))
                {
                    var tTokens = item.Topics.Split(new[] { ';', ',' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                    foreach (var tname in tTokens)
                    {
                        var tlower = tname.ToLowerInvariant();
                        if (!allTopics.TryGetValue(tlower, out var top))
                        {
                            top = new Topic { Name = SafeTruncate(tname, 100) };
                            await _vocabRepo.AddTopicAsync(top, cancellationToken);
                            allTopics[tlower] = top;
                        }
                        if (!word.WordTopics.Any(wt => wt.TopicId == top.Id))
                        {
                            word.WordTopics.Add(new WordTopic { WordId = word.Id, TopicId = top.Id });
                        }
                    }
                }

                if (!string.IsNullOrWhiteSpace(item.ExamTags))
                {
                    var etTokens = item.ExamTags.Split(new[] { ';', ',' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                    foreach (var etname in etTokens)
                    {
                        var etlower = etname.ToLowerInvariant();
                        if (!allExamTags.TryGetValue(etlower, out var et))
                        {
                            var examType = ExamType.General;
                            if (etlower.Contains("toeic")) examType = ExamType.Toeic;
                            else if (etlower.Contains("ielts")) examType = ExamType.Ielts;
                            else if (etlower.Contains("vstep")) examType = ExamType.Vstep;

                            et = new ExamTag { Name = SafeTruncate(etname, 100), Type = examType };
                            await _vocabRepo.AddExamTagAsync(et, cancellationToken);
                            allExamTags[etlower] = et;
                        }
                        if (!word.WordExamTags.Any(wet => wet.ExamTagId == et.Id))
                        {
                            word.WordExamTags.Add(new WordExamTag { WordId = word.Id, ExamTagId = et.Id });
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

                int pct = (int)((double)current / total * 85) + 10;
                throttler.Report(pct, current, total, $"Đang nhập: {current} / {total}", item.Term);
            }

            throttler.Report(95, total, total, "Đang lưu thay đổi vào cơ sở dữ liệu...", "Saving transaction...", force: true);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            await _unitOfWork.CommitTransactionAsync(cancellationToken);
            _unitOfWork.ClearTracker();
            throttler.Report(100, total, total, "Hoàn tất nhập dữ liệu!", "Import complete.", force: true);
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync(CancellationToken.None);
            throw;
        }

        return new SmartImportCommitResultDto(imported, updated, skipped, errors);
    }
}
