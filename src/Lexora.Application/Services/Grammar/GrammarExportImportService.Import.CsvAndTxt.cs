using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Lexora.Application.DTOs;
using Lexora.Application.Interfaces;
using Lexora.Domain.Entities;
using Lexora.Domain.Enums;
using Lexora.Domain.Interfaces;

namespace Lexora.Application.Services;

public partial class GrammarExportImportService
{
    public async Task<ImportResult> ImportFromCsvAsync(
        string csvContent,
        ImportConflictResolution conflictResolution = ImportConflictResolution.Skip,
        CancellationToken cancellationToken = default,
        IProgress<ProgressReport>? progress = null)
    {
        int imported = 0, updated = 0, skipped = 0;
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(csvContent))
            return new ImportResult(0, 0, ["CSV content is empty."], 0);

        if (csvContent.Length > MaxImportPayloadLength)
            return new ImportResult(0, 0, [$"Payload exceeds maximum allowed size of {MaxImportPayloadLength / 1_048_576} MB."], 0);

        var records = ParseCsvRecords(csvContent);
        if (records.Count < 2)
            return new ImportResult(0, 0, ["CSV content has no data rows."], 0);

        var throttler = new ProgressThrottler(progress);
        throttler.Report(5, 0, records.Count - 1, "Đang phân tích CSV...", "Parsing header...", force: true);

        var header = records[0];
        int idxTitle = header.FindIndex(h => h.Equals("Title", StringComparison.OrdinalIgnoreCase));
        int idxStructure = header.FindIndex(h => h.Equals("Structure", StringComparison.OrdinalIgnoreCase));
        int idxExplVi = header.FindIndex(h => h.Equals("ExplanationVi", StringComparison.OrdinalIgnoreCase));
        int idxExplEn = header.FindIndex(h => h.Equals("ExplanationEn", StringComparison.OrdinalIgnoreCase));
        int idxMistakes = header.FindIndex(h => h.Equals("CommonMistakes", StringComparison.OrdinalIgnoreCase));
        int idxLevel = header.FindIndex(h => h.Equals("Level", StringComparison.OrdinalIgnoreCase));
        int idxExam = header.FindIndex(h => h.Equals("ExamTarget", StringComparison.OrdinalIgnoreCase));
        int idxTopic = header.FindIndex(h => h.Equals("Topic", StringComparison.OrdinalIgnoreCase));
        int idxExamplesEn = header.FindIndex(h => h.Equals("ExamplesEn", StringComparison.OrdinalIgnoreCase));
        int idxExamplesVi = header.FindIndex(h => h.Equals("ExamplesVi", StringComparison.OrdinalIgnoreCase));

        if (idxTitle < 0)
            return new ImportResult(0, 0, ["CSV missing required 'Title' column."], 0);

        Dictionary<string, GrammarRule> existingDict;
        try
        {
            var existing = await _grammarRepo.GetAllAsync(cancellationToken);
            existingDict = existing != null
                ? existing.GroupBy(r => r.Title.Trim().ToLowerInvariant()).ToDictionary(g => g.Key, g => g.First())
                : new Dictionary<string, GrammarRule>();
        }
        catch
        {
            existingDict = new Dictionary<string, GrammarRule>();
        }

        var dataRows = records.Skip(1).ToList();
        int dataLines = dataRows.Count;
        var newRules = new List<GrammarRule>();

        await _unitOfWork.BeginTransactionAsync(cancellationToken);
        try
        {
            for (int chunkStart = 0; chunkStart < dataLines; chunkStart += ImportBatchSize)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var chunk = dataRows.Skip(chunkStart).Take(ImportBatchSize).ToList();
                var chunkNewRules = new List<GrammarRule>();

                for (int i = 0; i < chunk.Count; i++)
                {
                    int globalIdx = chunkStart + i;
                    var cols = chunk[i];

                    string title = idxTitle < cols.Count ? cols[idxTitle].Trim() : string.Empty;
                    if (string.IsNullOrWhiteSpace(title))
                    {
                        skipped++;
                        errors.Add($"Row {globalIdx + 2}: Title is empty — skipped.");
                        continue;
                    }

                    string structure = idxStructure >= 0 && idxStructure < cols.Count ? cols[idxStructure].Trim() : string.Empty;
                    string explVi = idxExplVi >= 0 && idxExplVi < cols.Count ? cols[idxExplVi].Trim() : string.Empty;
                    string explEn = idxExplEn >= 0 && idxExplEn < cols.Count ? cols[idxExplEn].Trim() : string.Empty;
                    string mistakes = idxMistakes >= 0 && idxMistakes < cols.Count ? cols[idxMistakes].Trim() : string.Empty;
                    string levelStr = idxLevel >= 0 && idxLevel < cols.Count ? cols[idxLevel].Trim() : string.Empty;
                    string examStr = idxExam >= 0 && idxExam < cols.Count ? cols[idxExam].Trim() : string.Empty;
                    string topic = idxTopic >= 0 && idxTopic < cols.Count ? cols[idxTopic].Trim() : string.Empty;
                    string examplesEn = idxExamplesEn >= 0 && idxExamplesEn < cols.Count ? cols[idxExamplesEn].Trim() : string.Empty;
                    string examplesVi = idxExamplesVi >= 0 && idxExamplesVi < cols.Count ? cols[idxExamplesVi].Trim() : string.Empty;

                    var level = ParseCefrLevel(levelStr, CefrLevel.B1);
                    var examTarget = ParseExamType(examStr, ExamType.General);

                    var titleKey = title.ToLowerInvariant();
                    if (existingDict.TryGetValue(titleKey, out var existingRule))
                    {
                        if (conflictResolution == ImportConflictResolution.Overwrite)
                        {
                            if (!string.IsNullOrWhiteSpace(structure)) existingRule.Structure = structure;
                            if (!string.IsNullOrWhiteSpace(explVi)) existingRule.ExplanationVi = explVi;
                            if (!string.IsNullOrWhiteSpace(explEn)) existingRule.ExplanationEn = explEn;
                            if (!string.IsNullOrWhiteSpace(mistakes)) existingRule.CommonMistakes = mistakes;
                            if (!string.IsNullOrWhiteSpace(topic)) existingRule.Topic = topic;
                            existingRule.Level = level;
                            existingRule.ExamTarget = examTarget;

                            var enPartsExisting = examplesEn.Split('|', StringSplitOptions.RemoveEmptyEntries);
                            var viPartsExisting = examplesVi.Split('|', StringSplitOptions.RemoveEmptyEntries);
                            for (int j = 0; j < enPartsExisting.Length; j++)
                            {
                                var sentEn = enPartsExisting[j].Trim();
                                if (!string.IsNullOrWhiteSpace(sentEn) &&
                                    !existingRule.Examples.Any(e => e.SentenceEn.Trim().Equals(sentEn, StringComparison.OrdinalIgnoreCase)))
                                {
                                    existingRule.Examples.Add(new GrammarExample
                                    {
                                        GrammarRuleId = existingRule.Id,
                                        SentenceEn = sentEn,
                                        SentenceVi = j < viPartsExisting.Length ? viPartsExisting[j].Trim() : string.Empty
                                    });
                                }
                            }

                            await _grammarRepo.UpdateAsync(existingRule, cancellationToken);
                            updated++;
                        }
                        else
                        {
                            skipped++;
                        }
                        continue;
                    }

                    var rule = new GrammarRule
                    {
                        Title = title,
                        Structure = structure,
                        ExplanationVi = explVi,
                        ExplanationEn = string.IsNullOrWhiteSpace(explEn) ? null : explEn,
                        CommonMistakes = string.IsNullOrWhiteSpace(mistakes) ? null : mistakes,
                        Level = level,
                        ExamTarget = examTarget,
                        Topic = string.IsNullOrWhiteSpace(topic) ? null : topic
                    };

                    var enParts = examplesEn.Split('|', StringSplitOptions.RemoveEmptyEntries);
                    var viParts = examplesVi.Split('|', StringSplitOptions.RemoveEmptyEntries);
                    for (int j = 0; j < enParts.Length; j++)
                    {
                        var sentEn = enParts[j].Trim();
                        if (string.IsNullOrWhiteSpace(sentEn)) continue;
                        rule.Examples.Add(new GrammarExample
                        {
                            SentenceEn = sentEn,
                            SentenceVi = j < viParts.Length ? viParts[j].Trim() : string.Empty
                        });
                    }

                    chunkNewRules.Add(rule);
                    existingDict[titleKey] = rule;
                    imported++;
                }

                if (chunkNewRules.Count > 0)
                {
                    await _grammarRepo.AddRangeAsync(chunkNewRules, cancellationToken);
                    newRules.AddRange(chunkNewRules);
                }

                if (chunkStart + ImportBatchSize < dataLines)
                {
                    await _unitOfWork.SaveChangesAsync(cancellationToken);
                    _unitOfWork.ClearTracker();
                }

                int processedCount = Math.Min(chunkStart + chunk.Count, dataLines);
                int pct = (int)(10.0 + 80.0 * processedCount / Math.Max(1, dataLines));
                throttler.Report(pct, processedCount, dataLines, "Đang nhập ngữ pháp...", $"Processed: {chunk[^1][idxTitle]}");
            }

            if (newRules.Count > 0 || updated > 0)
            {
                throttler.Report(92, imported + updated, dataLines, "Đang lưu vào cơ sở dữ liệu...", "Committing transaction...", force: true);
                await _unitOfWork.SaveChangesAsync(cancellationToken);
                await _unitOfWork.CommitTransactionAsync(cancellationToken);
                _unitOfWork.ClearTracker();
            }
            else
            {
                await _unitOfWork.CommitTransactionAsync(cancellationToken);
            }

            throttler.Report(100, imported + updated, dataLines, "Nhập CSV hoàn tất!", "Complete.", force: true);
        }
        catch (Exception ex)
        {
            await _unitOfWork.RollbackTransactionAsync(CancellationToken.None);
            errors.Add($"Error importing grammar CSV: {ex.Message}");
        }

        return new ImportResult(imported, skipped, errors, updated);
    }

    public async Task<ImportResult> ImportFromTxtAsync(
        string txtContent,
        ImportConflictResolution conflictResolution = ImportConflictResolution.Skip,
        CancellationToken cancellationToken = default,
        IProgress<ProgressReport>? progress = null)
    {
        int imported = 0, updated = 0, skipped = 0;
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(txtContent))
            return new ImportResult(0, 0, ["TXT content is empty."], 0);

        if (txtContent.Length > MaxImportPayloadLength)
            return new ImportResult(0, 0, [$"Payload exceeds maximum allowed size of {MaxImportPayloadLength / 1_048_576} MB."], 0);

        var throttler = new ProgressThrottler(progress);
        throttler.Report(5, 0, 0, "Đang phân tích định dạng văn bản...", "Parsing blocks...", force: true);

        Dictionary<string, GrammarRule> existingDict;
        try
        {
            var existing = await _grammarRepo.GetAllAsync(cancellationToken);
            existingDict = existing != null
                ? existing.GroupBy(r => r.Title.Trim().ToLowerInvariant()).ToDictionary(g => g.Key, g => g.First())
                : new Dictionary<string, GrammarRule>();
        }
        catch
        {
            existingDict = new Dictionary<string, GrammarRule>();
        }

        var lines = txtContent.Split(new[] { '\r', '\n' }, StringSplitOptions.None);
        var blocks = new List<List<string>>();
        var currentBlock = new List<string>();

        foreach (var rawLine in lines)
        {
            var l = rawLine.Trim();
            if (l.StartsWith("===") || l.StartsWith("---"))
            {
                if (currentBlock.Count > 0)
                {
                    blocks.Add(currentBlock);
                    currentBlock = new List<string>();
                }
                continue;
            }

            if (l.StartsWith('#') && !l.StartsWith("##") && !l.StartsWith("# Lexora") && currentBlock.Count > 0)
            {
                blocks.Add(currentBlock);
                currentBlock = new List<string>();
            }

            if (!string.IsNullOrWhiteSpace(l) && !l.StartsWith("# Lexora") && !l.StartsWith("# Generated") && !l.StartsWith("# Note"))
            {
                currentBlock.Add(l);
            }
        }
        if (currentBlock.Count > 0)
        {
            blocks.Add(currentBlock);
        }

        var newRules = new List<GrammarRule>();
        int total = blocks.Count;

        await _unitOfWork.BeginTransactionAsync(cancellationToken);
        try
        {
            for (int chunkStart = 0; chunkStart < blocks.Count; chunkStart += ImportBatchSize)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var chunk = blocks.Skip(chunkStart).Take(ImportBatchSize).ToList();
                var chunkNewRules = new List<GrammarRule>();

                for (int b = 0; b < chunk.Count; b++)
                {
                    var block = chunk[b];
                    string title = "";
                    string structure = "";
                    string explanationVi = "";
                    string? explanationEn = null;
                    string? mistakes = null;
                    string? topic = null;
                    CefrLevel level = CefrLevel.B1;
                    ExamType examTarget = ExamType.General;
                    var examples = new List<(string en, string vi)>();

                    foreach (var line in block)
                    {
                        if (line.StartsWith('#'))
                        {
                            title = line.TrimStart('#', ' ').Trim();
                        }
                        else if (line.StartsWith("Title:", StringComparison.OrdinalIgnoreCase))
                        {
                            title = line.Substring(6).Trim();
                        }
                        else if (line.StartsWith("Structure:", StringComparison.OrdinalIgnoreCase))
                        {
                            structure = line.Substring(10).Trim();
                        }
                        else if (line.StartsWith("ExplanationVi:", StringComparison.OrdinalIgnoreCase))
                        {
                            explanationVi = line.Substring(14).Trim();
                        }
                        else if (line.StartsWith("ExplanationEn:", StringComparison.OrdinalIgnoreCase))
                        {
                            explanationEn = line.Substring(14).Trim();
                        }
                        else if (line.StartsWith("CommonMistakes:", StringComparison.OrdinalIgnoreCase))
                        {
                            mistakes = line.Substring(15).Trim();
                        }
                        else if (line.StartsWith("Level:", StringComparison.OrdinalIgnoreCase))
                        {
                            var segs = line.Split('|');
                            foreach (var seg in segs)
                            {
                                var parts = seg.Split(':');
                                if (parts.Length == 2)
                                {
                                    var key = parts[0].Trim().ToLowerInvariant();
                                    var val = parts[1].Trim();
                                    if (key == "level") level = ParseCefrLevel(val, CefrLevel.B1);
                                    else if (key == "target") examTarget = ParseExamType(val, ExamType.General);
                                    else if (key == "topic") topic = val;
                                }
                            }
                        }
                        else if (line.StartsWith("- ") || line.StartsWith("* "))
                        {
                            var exText = line.Substring(2).Trim();
                            var arrowIdx = exText.IndexOf("=>", StringComparison.Ordinal);
                            if (arrowIdx > 0)
                            {
                                var en = exText.Substring(0, arrowIdx).Trim();
                                var vi = exText.Substring(arrowIdx + 2).Trim();
                                examples.Add((en, vi));
                            }
                            else
                            {
                                examples.Add((exText, ""));
                            }
                        }
                    }

                    if (string.IsNullOrWhiteSpace(title))
                    {
                        skipped++;
                        continue;
                    }

                    var titleKey = title.ToLowerInvariant();
                    if (existingDict.TryGetValue(titleKey, out var existingRule))
                    {
                        if (conflictResolution == ImportConflictResolution.Overwrite)
                        {
                            if (!string.IsNullOrWhiteSpace(structure)) existingRule.Structure = structure;
                            if (!string.IsNullOrWhiteSpace(explanationVi)) existingRule.ExplanationVi = explanationVi;
                            if (!string.IsNullOrWhiteSpace(explanationEn)) existingRule.ExplanationEn = explanationEn;
                            if (!string.IsNullOrWhiteSpace(mistakes)) existingRule.CommonMistakes = mistakes;
                            if (!string.IsNullOrWhiteSpace(topic)) existingRule.Topic = topic;
                            existingRule.Level = level;
                            existingRule.ExamTarget = examTarget;

                            foreach (var (en, vi) in examples)
                            {
                                if (!existingRule.Examples.Any(e => e.SentenceEn.Trim().Equals(en.Trim(), StringComparison.OrdinalIgnoreCase)))
                                {
                                    existingRule.Examples.Add(new GrammarExample
                                    {
                                        GrammarRuleId = existingRule.Id,
                                        SentenceEn = en,
                                        SentenceVi = vi
                                    });
                                }
                            }

                            await _grammarRepo.UpdateAsync(existingRule, cancellationToken);
                            updated++;
                        }
                        else
                        {
                            skipped++;
                        }
                        continue;
                    }

                    var rule = new GrammarRule
                    {
                        Title = title,
                        Structure = structure,
                        ExplanationVi = string.IsNullOrWhiteSpace(explanationVi) ? title : explanationVi,
                        ExplanationEn = explanationEn,
                        CommonMistakes = mistakes,
                        Level = level,
                        ExamTarget = examTarget,
                        Topic = topic
                    };

                    foreach (var (en, vi) in examples)
                    {
                        rule.Examples.Add(new GrammarExample
                        {
                            SentenceEn = en,
                            SentenceVi = vi
                        });
                    }

                    chunkNewRules.Add(rule);
                    existingDict[titleKey] = rule;
                    imported++;
                }

                if (chunkNewRules.Count > 0)
                {
                    await _grammarRepo.AddRangeAsync(chunkNewRules, cancellationToken);
                    newRules.AddRange(chunkNewRules);
                }

                if (chunkStart + ImportBatchSize < blocks.Count)
                {
                    await _unitOfWork.SaveChangesAsync(cancellationToken);
                    _unitOfWork.ClearTracker();
                }

                int processedCount = Math.Min(chunkStart + chunk.Count, total);
                int pct = (int)(10.0 + 80.0 * processedCount / Math.Max(1, total));
                throttler.Report(pct, processedCount, total, "Đang xử lý...", $"Block {processedCount}/{total}");
            }

            if (newRules.Count > 0 || updated > 0)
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
        catch (Exception ex)
        {
            await _unitOfWork.RollbackTransactionAsync(CancellationToken.None);
            errors.Add($"Error importing grammar TXT: {ex.Message}");
        }

        return new ImportResult(imported, skipped, errors, updated);
    }
}
