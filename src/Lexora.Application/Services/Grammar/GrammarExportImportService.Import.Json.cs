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
    // ─────────────────────────────────────────────────────────────────────────
    // IMPORT
    // ─────────────────────────────────────────────────────────────────────────

    public async Task<ImportResult> ImportSmartAsync(
        string content,
        string? fileNameHint = null,
        ImportConflictResolution conflictResolution = ImportConflictResolution.Skip,
        CancellationToken cancellationToken = default,
        IProgress<ProgressReport>? progress = null)
    {
        if (string.IsNullOrWhiteSpace(content))
            return new ImportResult(0, 0, ["Import content is empty."], 0);

        if (content.Length > MaxImportPayloadLength)
            return new ImportResult(0, 0, [$"Payload exceeds maximum allowed size of {MaxImportPayloadLength / 1_048_576} MB."], 0);

        var format = SmartContentDetector.DetectFormat(content, fileNameHint);
        return format switch
        {
            DataFormat.Json => await ImportFromJsonAsync(content, conflictResolution, cancellationToken, progress),
            DataFormat.Csv => await ImportFromCsvAsync(content, conflictResolution, cancellationToken, progress),
            _ => await ImportFromTxtAsync(content, conflictResolution, cancellationToken, progress)
        };
    }

    public async Task<ImportResult> ImportFromJsonAsync(
        string jsonContent,
        ImportConflictResolution conflictResolution = ImportConflictResolution.Skip,
        CancellationToken cancellationToken = default,
        IProgress<ProgressReport>? progress = null)
    {
        int imported = 0, updated = 0, skipped = 0;
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(jsonContent))
            return new ImportResult(0, 0, ["JSON content is empty."], 0);

        if (jsonContent.Length > MaxImportPayloadLength)
            return new ImportResult(0, 0, [$"Payload exceeds maximum allowed size of {MaxImportPayloadLength / 1_048_576} MB."], 0);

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

        List<GrammarRuleExportModel>? list;
        try
        {
            list = JsonSerializer.Deserialize<List<GrammarRuleExportModel>>(trimmedJson, JsonOptions);
        }
        catch (JsonException ex)
        {
            return new ImportResult(0, 0, [$"Invalid JSON: {ex.Message}"], 0);
        }

        if (list == null || list.Count == 0)
            return new ImportResult(0, 0, ["JSON data is empty or invalid."], 0);

        var throttler = new ProgressThrottler(progress);
        throttler.Report(5, 0, list.Count, "Đang phân tích dữ liệu JSON...", "Parsing...", force: true);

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

        int total = list.Count;
        var newRules = new List<GrammarRule>();

        await _unitOfWork.BeginTransactionAsync(cancellationToken);
        try
        {
            for (int chunkStart = 0; chunkStart < list.Count; chunkStart += ImportBatchSize)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var chunk = list.Skip(chunkStart).Take(ImportBatchSize).ToList();
                var chunkNewRules = new List<GrammarRule>();

                for (int i = 0; i < chunk.Count; i++)
                {
                    int globalIdx = chunkStart + i;
                    var model = chunk[i];

                    if (string.IsNullOrWhiteSpace(model.Title))
                    {
                        skipped++;
                        errors.Add($"Row {globalIdx + 1}: Title is required — skipped.");
                        continue;
                    }

                    var titleKey = model.Title.Trim().ToLowerInvariant();
                    if (existingDict.TryGetValue(titleKey, out var existingRule))
                    {
                        if (conflictResolution == ImportConflictResolution.Overwrite)
                        {
                            if (!string.IsNullOrWhiteSpace(model.Structure)) existingRule.Structure = model.Structure.Trim();
                            if (!string.IsNullOrWhiteSpace(model.ExplanationVi)) existingRule.ExplanationVi = model.ExplanationVi.Trim();
                            if (!string.IsNullOrWhiteSpace(model.ExplanationEn)) existingRule.ExplanationEn = model.ExplanationEn.Trim();
                            if (!string.IsNullOrWhiteSpace(model.CommonMistakes)) existingRule.CommonMistakes = model.CommonMistakes.Trim();
                            if (!string.IsNullOrWhiteSpace(model.Topic)) existingRule.Topic = model.Topic.Trim();
                            if (Enum.TryParse<CefrLevel>(model.Level, ignoreCase: true, out var lvl)) existingRule.Level = lvl;
                            if (Enum.TryParse<ExamType>(model.ExamTarget, ignoreCase: true, out var examTgt)) existingRule.ExamTarget = examTgt;

                            if (model.Examples != null)
                            {
                                foreach (var ex in model.Examples)
                                {
                                    if (!string.IsNullOrWhiteSpace(ex.SentenceEn) &&
                                        !existingRule.Examples.Any(e => e.SentenceEn.Trim().Equals(ex.SentenceEn.Trim(), StringComparison.OrdinalIgnoreCase)))
                                    {
                                        existingRule.Examples.Add(new GrammarExample
                                        {
                                            GrammarRuleId = existingRule.Id,
                                            SentenceEn = ex.SentenceEn.Trim(),
                                            SentenceVi = (ex.SentenceVi ?? string.Empty).Trim(),
                                            Note = ex.Note?.Trim()
                                        });
                                    }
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

                    if (!Enum.TryParse<CefrLevel>(model.Level, ignoreCase: true, out var level))
                        level = CefrLevel.B1;
                    if (!Enum.TryParse<ExamType>(model.ExamTarget, ignoreCase: true, out var examTarget))
                        examTarget = ExamType.General;

                    var rule = new GrammarRule
                    {
                        Title = model.Title.Trim(),
                        Structure = (model.Structure ?? string.Empty).Trim(),
                        ExplanationVi = (model.ExplanationVi ?? string.Empty).Trim(),
                        ExplanationEn = model.ExplanationEn?.Trim(),
                        CommonMistakes = model.CommonMistakes?.Trim(),
                        Level = level,
                        ExamTarget = examTarget,
                        Topic = model.Topic?.Trim()
                    };

                    if (model.Examples != null)
                    {
                        foreach (var ex in model.Examples)
                        {
                            if (!string.IsNullOrWhiteSpace(ex.SentenceEn))
                            {
                                rule.Examples.Add(new GrammarExample
                                {
                                    SentenceEn = ex.SentenceEn.Trim(),
                                    SentenceVi = (ex.SentenceVi ?? string.Empty).Trim(),
                                    Note = ex.Note?.Trim()
                                });
                            }
                        }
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

                if (chunkStart + ImportBatchSize < list.Count)
                {
                    await _unitOfWork.SaveChangesAsync(cancellationToken);
                    _unitOfWork.ClearTracker();
                }

                int processedCount = Math.Min(chunkStart + chunk.Count, total);
                int pct = (int)(10.0 + 80.0 * processedCount / Math.Max(1, total));
                throttler.Report(pct, processedCount, total, "Đang nhập ngữ pháp...", $"Processed: {chunk[^1].Title}");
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

            throttler.Report(100, imported + updated, total, "Nhập ngữ pháp hoàn tất!", "Complete.", force: true);
        }
        catch (Exception ex)
        {
            await _unitOfWork.RollbackTransactionAsync(CancellationToken.None);
            errors.Add($"Error importing grammar JSON: {ex.Message}");
        }

        return new ImportResult(imported, skipped, errors, updated);
    }

}
