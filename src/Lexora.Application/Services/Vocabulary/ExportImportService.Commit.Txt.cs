using Lexora.Application.Common;
using Lexora.Application.DTOs;
using Lexora.Application.Interfaces;
using Lexora.Domain.Entities;
using Lexora.Domain.Enums;

namespace Lexora.Application.Services;

public partial class ExportImportService
{
    public async Task<ImportResult> ImportFromTxtAsync(
        string txtContent,
        ImportConflictResolution conflictResolution = ImportConflictResolution.Skip,
        CancellationToken cancellationToken = default,
        IProgress<ProgressReport>? progress = null)
    {
        int imported = 0;
        int updated = 0;
        int skipped = 0;
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(txtContent))
        {
            return new ImportResult(0, 0, new List<string> { "TXT content is empty" }, 0);
        }

        if (txtContent.Length > MaxImportPayloadLength)
        {
            return new ImportResult(0, 0, new List<string> { $"Payload exceeds maximum allowed size of {MaxImportPayloadLength / (1024 * 1024)} MB" }, 0);
        }

        var throttler = new ProgressThrottler(progress);

        try
        {
            throttler.Report(5, 0, 0, "Đang phân tích cấu trúc văn bản TXT...", "Parsing TXT lines...", force: true);
            using var reader = new StringReader(txtContent);
            var seenTerms = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var parsedRows = new List<(string Term, string Normalized, CefrLevel Level, PartOfSpeech Pos, string? Uk, string? Us, string Definition, string? ExamplesStr)>();
            string? line;
            int lineNumber = 0;

            while ((line = await reader.ReadLineAsync(cancellationToken)) != null)
            {
                lineNumber++;
                var trimmed = line.Trim();

                if (string.IsNullOrWhiteSpace(trimmed) || trimmed.StartsWith('#') || trimmed.StartsWith("//"))
                {
                    continue;
                }

                trimmed = trimmed.TrimStart('-', '*', '•', ' ').Trim();
                if (string.IsNullOrWhiteSpace(trimmed))
                {
                    continue;
                }

                string term = "";
                string definition = "";
                string? posStr = null;
                string? levelStr = null;
                string? phoneticUk = null;
                string? phoneticUs = null;
                string? examplesStr = null;

                if (trimmed.Contains('\t'))
                {
                    var parts = trimmed.Split('\t');
                    term = parts[0].Trim();
                    if (parts.Length > 1) definition = parts[1].Trim();
                    if (parts.Length > 2) posStr = parts[2].Trim();
                    if (parts.Length > 3) levelStr = parts[3].Trim();
                    if (parts.Length > 4) phoneticUk = parts[4].Trim();
                    if (parts.Length > 5) phoneticUs = parts[5].Trim();
                    if (parts.Length > 6) examplesStr = parts[6].Trim();
                }
                else
                {
                    string[] delimiters = { " -> ", " => ", " : ", " - ", " | ", " = " };
                    int foundDelimIdx = -1;
                    string matchedDelim = "";

                    foreach (var delim in delimiters)
                    {
                        var idx = trimmed.IndexOf(delim, StringComparison.Ordinal);
                        if (idx > 0 && (foundDelimIdx == -1 || idx < foundDelimIdx))
                        {
                            foundDelimIdx = idx;
                            matchedDelim = delim;
                        }
                    }

                    if (foundDelimIdx > 0)
                    {
                        term = trimmed.Substring(0, foundDelimIdx).Trim();
                        definition = trimmed.Substring(foundDelimIdx + matchedDelim.Length).Trim();
                    }
                    else if (trimmed.Contains(':'))
                    {
                        var idx = trimmed.IndexOf(':');
                        term = trimmed.Substring(0, idx).Trim();
                        definition = trimmed.Substring(idx + 1).Trim();
                    }
                    else if (trimmed.Contains('-'))
                    {
                        var idx = trimmed.IndexOf('-');
                        term = trimmed.Substring(0, idx).Trim();
                        definition = trimmed.Substring(idx + 1).Trim();
                    }
                    else
                    {
                        term = trimmed;
                        definition = trimmed;
                    }
                }

                if (term.StartsWith("**") && term.EndsWith("**") && term.Length > 4)
                {
                    term = term.Substring(2, term.Length - 4).Trim();
                }

                if (string.IsNullOrWhiteSpace(term))
                {
                    skipped++;
                    continue;
                }

                if (term.Contains('/') && phoneticUk == null)
                {
                    var slashStart = term.IndexOf('/');
                    var slashEnd = term.LastIndexOf('/');
                    if (slashEnd > slashStart)
                    {
                        phoneticUk = term.Substring(slashStart, slashEnd - slashStart + 1).Trim();
                        phoneticUs = phoneticUk;
                        term = term.Substring(0, slashStart).Trim().TrimEnd('(', '[').Trim();
                    }
                }

                if (posStr == null && term.EndsWith(')') && term.Contains('('))
                {
                    var openIdx = term.LastIndexOf('(');
                    var candidatePos = term.Substring(openIdx + 1, term.Length - openIdx - 2).Trim();
                    if (candidatePos.Length <= 4)
                    {
                        posStr = candidatePos;
                        term = term.Substring(0, openIdx).Trim();
                    }
                }

                var normalized = NormalizeTerm(term);

                if (!seenTerms.Add(normalized))
                {
                    skipped++;
                    continue;
                }

                var pos = ParsePartOfSpeech(posStr, PartOfSpeech.Noun);
                var level = ParseCefrLevel(levelStr, CefrLevel.None);

                parsedRows.Add((term, normalized, level, pos, phoneticUk, phoneticUs, definition, examplesStr));
            }

            int total = parsedRows.Count;
            await _unitOfWork.BeginTransactionAsync(cancellationToken);
            try
            {
                for (int chunkStart = 0; chunkStart < total; chunkStart += ImportBatchSize)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var chunk = parsedRows.Skip(chunkStart).Take(ImportBatchSize).ToList();
                    var chunkTerms = chunk.Select(r => r.Normalized).Distinct().ToList();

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
                    foreach (var row in chunk)
                    {
                        currentCount++;
                        if (existingDict.TryGetValue(row.Normalized, out var existing))
                        {
                            if (conflictResolution == ImportConflictResolution.Overwrite)
                            {
                                if (row.Level != CefrLevel.None) existing.Level = row.Level;
                                if (!string.IsNullOrWhiteSpace(row.Uk)) existing.PhoneticUk = row.Uk;
                                if (!string.IsNullOrWhiteSpace(row.Us)) existing.PhoneticUs = row.Us;
                                existing.PrimaryPartOfSpeech = row.Pos;
                                existing.UpdatedAt = DateTime.UtcNow;

                                _vocabRepo.RemoveWordChildren(existing);

                                if (!string.IsNullOrWhiteSpace(row.Definition))
                                {
                                    var meaning = new WordMeaning
                                    {
                                        WordId = existing.Id,
                                        PartOfSpeech = row.Pos,
                                        DefinitionVi = row.Definition,
                                        OrderIndex = 0
                                    };
                                    existing.Meanings.Add(meaning);
                                    _vocabRepo.AddMeanings(new[] { meaning });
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
                            Term = row.Term,
                            NormalizedTerm = row.Normalized,
                            Level = row.Level,
                            PrimaryPartOfSpeech = row.Pos,
                            PhoneticUk = !string.IsNullOrWhiteSpace(row.Uk) ? row.Uk : null,
                            PhoneticUs = !string.IsNullOrWhiteSpace(row.Us) ? row.Us : null
                        };

                        var primaryMeaning = new WordMeaning
                        {
                            WordId = word.Id,
                            PartOfSpeech = row.Pos,
                            DefinitionVi = !string.IsNullOrWhiteSpace(row.Definition) ? row.Definition : row.Term,
                            OrderIndex = 0
                        };

                        if (!string.IsNullOrWhiteSpace(row.ExamplesStr))
                        {
                            var exampleTokens = row.ExamplesStr.Split(new[] { " | " }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                            foreach (var exToken in exampleTokens)
                            {
                                var arrowIdx = exToken.IndexOf("=>", StringComparison.Ordinal);
                                string en = arrowIdx >= 0 ? exToken.Substring(0, arrowIdx).Trim() : exToken.Trim();
                                string vi = arrowIdx >= 0 ? exToken.Substring(arrowIdx + 2).Trim() : "";
                                if (!string.IsNullOrWhiteSpace(en))
                                {
                                    primaryMeaning.Examples.Add(new ExampleSentence
                                    {
                                        WordMeaningId = primaryMeaning.Id,
                                        SentenceEn = en,
                                        SentenceVi = vi
                                    });
                                }
                            }
                        }

                        word.Meanings.Add(primaryMeaning);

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

                    int pct = total > 0 ? (int)((double)Math.Min(currentCount, total) / total * 75) + 15 : 90;
                    throttler.Report(pct, currentCount, total, $"Đang xử lý TXT: {currentCount} / {total}", chunk[^1].Term);
                }

                if (imported > 0 || updated > 0)
                {
                    throttler.Report(95, imported + updated, total, "Đang lưu vào cơ sở dữ liệu...", "Committing transaction...", force: true);
                    await _unitOfWork.SaveChangesAsync(cancellationToken);
                    await _unitOfWork.CommitTransactionAsync(cancellationToken);
                    _unitOfWork.ClearTracker();
                }
                else
                {
                    await _unitOfWork.CommitTransactionAsync(cancellationToken);
                }
                throttler.Report(100, imported + updated, total, "Nhập TXT hoàn tất!", "Complete.", force: true);
            }
            catch (Exception)
            {
                await _unitOfWork.RollbackTransactionAsync(CancellationToken.None);
                throw;
            }
        }
        catch (Exception ex)
        {
            errors.Add($"Error parsing TXT: {ex.Message}");
        }

        return new ImportResult(imported, skipped, errors, updated);
    }
}
