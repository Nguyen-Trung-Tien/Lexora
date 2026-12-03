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
    private async Task<IReadOnlyList<GrammarRule>> GetRulesForExportAsync(IEnumerable<Guid>? ruleIds, CancellationToken cancellationToken)
    {
        var allRules = await _grammarRepo.GetAllAsync(cancellationToken);
        if (ruleIds != null)
        {
            var idSet = ruleIds.ToHashSet();
            if (idSet.Count > 0)
            {
                return allRules.Where(r => idSet.Contains(r.Id)).ToList();
            }
        }
        return allRules;
    }

    // ─────────────────────────────────────────────────────────────────────────
    // EXPORT
    // ─────────────────────────────────────────────────────────────────────────

    public async Task<string> ExportToJsonAsync(
        IEnumerable<Guid>? ruleIds = null,
        CancellationToken cancellationToken = default,
        IProgress<ProgressReport>? progress = null)
    {
        progress?.Report(new ProgressReport(10, 0, 0, "Trích xuất dữ liệu ngữ pháp...", "Querying database..."));
        var rules = await GetRulesForExportAsync(ruleIds, cancellationToken);

        progress?.Report(new ProgressReport(55, rules.Count, rules.Count, "Đang định dạng JSON...", "Serializing models..."));
        var exportData = rules.Select(r => new GrammarRuleExportModel
        {
            Title = r.Title,
            Structure = r.Structure,
            ExplanationVi = r.ExplanationVi,
            ExplanationEn = r.ExplanationEn,
            CommonMistakes = r.CommonMistakes,
            Level = r.Level.ToString(),
            ExamTarget = r.ExamTarget.ToString(),
            Topic = r.Topic,
            Examples = r.Examples.Select(e => new GrammarExampleExportModel
            {
                SentenceEn = e.SentenceEn,
                SentenceVi = e.SentenceVi,
                Note = e.Note
            }).ToList()
        }).ToList();

        progress?.Report(new ProgressReport(85, rules.Count, rules.Count, "Đang tạo tệp xuất...", "Writing JSON buffer..."));
        var json = JsonSerializer.Serialize(exportData, JsonOptions);
        progress?.Report(new ProgressReport(100, rules.Count, rules.Count, "Xuất ngữ pháp hoàn tất!", "Done."));
        return json;
    }

    public async Task<string> ExportToCsvAsync(
        IEnumerable<Guid>? ruleIds = null,
        CancellationToken cancellationToken = default,
        IProgress<ProgressReport>? progress = null)
    {
        progress?.Report(new ProgressReport(10, 0, 0, "Trích xuất dữ liệu ngữ pháp...", "Querying database..."));
        var rules = await GetRulesForExportAsync(ruleIds, cancellationToken);

        var sb = new StringBuilder();
        sb.AppendLine("Title,Structure,ExplanationVi,ExplanationEn,CommonMistakes,Level,ExamTarget,Topic,ExamplesEn,ExamplesVi");

        int current = 0;
        int total = rules.Count;
        foreach (var r in rules)
        {
            current++;
            int pct = (int)(10.0 + 80.0 * current / Math.Max(1, total));
            progress?.Report(new ProgressReport(pct, current, total, "Đang xuất quy tắc ngữ pháp...", $"Rule {current}/{total}: {r.Title}"));

            var examplesEn = string.Join(" | ", r.Examples.Select(e => e.SentenceEn));
            var examplesVi = string.Join(" | ", r.Examples.Select(e => e.SentenceVi));

            sb.AppendLine(string.Join(",", new[]
            {
                CsvQuote(r.Title),
                CsvQuote(r.Structure),
                CsvQuote(r.ExplanationVi),
                CsvQuote(r.ExplanationEn ?? string.Empty),
                CsvQuote(r.CommonMistakes ?? string.Empty),
                CsvQuote(r.Level.ToString()),
                CsvQuote(r.ExamTarget.ToString()),
                CsvQuote(r.Topic ?? string.Empty),
                CsvQuote(examplesEn),
                CsvQuote(examplesVi)
            }));
        }

        progress?.Report(new ProgressReport(100, total, total, "Xuất CSV hoàn tất!", "Done."));
        return sb.ToString();
    }

    public async Task<string> ExportToTxtAsync(
        IEnumerable<Guid>? ruleIds = null,
        CancellationToken cancellationToken = default,
        IProgress<ProgressReport>? progress = null)
    {
        progress?.Report(new ProgressReport(10, 0, 0, "Trích xuất dữ liệu ngữ pháp...", "Querying database..."));
        var rules = await GetRulesForExportAsync(ruleIds, cancellationToken);

        var sb = new StringBuilder();
        sb.AppendLine("# Lexora Grammar Export");
        sb.AppendLine($"# Generated: {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC");
        sb.AppendLine("# Note: Compatible with Markdown readers and text notes.");
        sb.AppendLine();

        int current = 0;
        int total = rules.Count;
        foreach (var r in rules)
        {
            current++;
            int pct = (int)(10.0 + 80.0 * current / Math.Max(1, total));
            progress?.Report(new ProgressReport(pct, current, total, "Đang xuất định dạng văn bản...", r.Title));

            sb.AppendLine("================================================================================");
            sb.AppendLine($"# {r.Title}");
            sb.AppendLine($"Level: {r.Level} | Target: {r.ExamTarget} | Topic: {r.Topic ?? "General"}");
            sb.AppendLine($"Structure: {r.Structure}");
            sb.AppendLine($"ExplanationVi: {r.ExplanationVi}");
            if (!string.IsNullOrWhiteSpace(r.ExplanationEn))
            {
                sb.AppendLine($"ExplanationEn: {r.ExplanationEn}");
            }
            if (!string.IsNullOrWhiteSpace(r.CommonMistakes))
            {
                sb.AppendLine($"CommonMistakes: {r.CommonMistakes}");
            }

            if (r.Examples.Count > 0)
            {
                sb.AppendLine("Examples:");
                foreach (var ex in r.Examples)
                {
                    sb.AppendLine($"- {ex.SentenceEn} => {ex.SentenceVi}");
                }
            }
            sb.AppendLine();
        }

        progress?.Report(new ProgressReport(100, total, total, "Xuất TXT hoàn tất!", "Done."));
        return sb.ToString();
    }

    public string GetSampleTemplate(string format)
    {
        var clean = format.ToLowerInvariant();
        if (clean.Contains("json"))
        {
            return """
            [
              {
                "title": "Present Perfect Tense",
                "structure": "S + have/has + V3/ed",
                "explanationVi": "Diễn tả hành động xảy ra trong quá khứ kéo dài đến hiện tại hoặc vừa mới xảy ra.",
                "explanationEn": "Used to describe an action that occurred at an indefinite time in the past or began in the past and continues to the present.",
                "commonMistakes": "Không dùng thì hiện tại hoàn thành với mốc thời gian cụ thể trong quá khứ như yesterday, in 1999.",
                "level": "B1",
                "examTarget": "General",
                "topic": "Tenses",
                "examples": [
                  {
                    "sentenceEn": "I have lived in this city for over five years.",
                    "sentenceVi": "Tôi đã sống ở thành phố này hơn năm năm rồi.",
                    "note": "Diễn tả hành động bắt đầu ở quá khứ và vẫn tiếp diễn."
                  },
                  {
                    "sentenceEn": "She has just finished her master's degree.",
                    "sentenceVi": "Cô ấy vừa mới hoàn thành bằng thạc sĩ."
                  }
                ]
              }
            ]
            """;
        }

        if (clean.Contains("csv"))
        {
            return """
            Title,Structure,ExplanationVi,ExplanationEn,CommonMistakes,Level,ExamTarget,Topic,ExamplesEn,ExamplesVi
            "First Conditional","If + S + V(s/es), S + will + V-inf","Diễn tả điều kiện có thể xảy ra ở hiện tại hoặc tương lai","Used to express real conditions in the present or future","Tránh dùng 'will' trong mệnh đề If","A2","General","Conditionals","If it rains tomorrow, we will stay at home | If you study hard, you will pass","Nếu ngày mai trời mưa, chúng ta sẽ ở nhà | Nếu bạn học chăm chỉ, bạn sẽ đỗ"
            """;
        }

        return """
        # Mẫu danh sách quy tắc ngữ pháp Lexora (Markdown / TXT)
        ================================================================================
        # First Conditional (Câu điều kiện loại 1)
        Level: A2 | Target: General | Topic: Conditionals
        Structure: If + S + V(s/es), S + will + V-inf
        ExplanationVi: Diễn tả điều kiện và kết quả có thể xảy ra ở hiện tại hoặc tương lai.
        ExplanationEn: Used to talk about things which might happen in the future.
        CommonMistakes: Không dùng 'will' trong mệnh đề If (e.g. Không dùng 'If it will rain').
        Examples:
        - If it rains tomorrow, we will stay at home. => Nếu ngày mai trời mưa, chúng tôi sẽ ở nhà.
        - If you work hard, you will achieve your dreams. => Nếu bạn làm việc chăm chỉ, bạn sẽ đạt được ước mơ.
        """;
    }
}
