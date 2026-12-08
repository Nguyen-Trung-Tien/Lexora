using System.Reflection;
using System.Xml.Linq;
using Lexora.Domain.Common;

namespace Lexora.Tests.Unit.Localization;

public sealed class ReswErrorCodeParityTests
{
    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "Lexora.slnx")))
        {
            dir = dir.Parent;
        }

        Assert.NotNull(dir);
        return dir!.FullName;
    }

    private static Dictionary<string, string> LoadResw(string path)
    {
        Assert.True(File.Exists(path), $"Missing .resw file at {path}");
        var doc = XDocument.Load(path);
        var dict = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var data in doc.Root?.Elements("data") ?? Enumerable.Empty<XElement>())
        {
            var name = data.Attribute("name")?.Value;
            var value = data.Element("value")?.Value;
            if (!string.IsNullOrWhiteSpace(name))
            {
                dict[name] = value ?? string.Empty;
            }
        }
        return dict;
    }

    [Fact]
    public void ReswFiles_ShouldHaveExactKeyParity_AndNonEmptyValues()
    {
        var root = FindRepoRoot();
        var vi = LoadResw(Path.Combine(root, "src", "Lexora.Presentation", "Strings", "vi-VN", "Resources.resw"));
        var en = LoadResw(Path.Combine(root, "src", "Lexora.Presentation", "Strings", "en-US", "Resources.resw"));

        Assert.NotEmpty(vi);
        Assert.Equal(vi.Keys.OrderBy(k => k), en.Keys.OrderBy(k => k));

        foreach (var (key, val) in vi)
        {
            Assert.False(string.IsNullOrWhiteSpace(val), $"vi-VN key '{key}' has empty value.");
        }
        foreach (var (key, val) in en)
        {
            Assert.False(string.IsNullOrWhiteSpace(val), $"en-US key '{key}' has empty value.");
        }
    }

    [Fact]
    public void AllErrorCodes_ShouldBeLocalizedInBothReswDictionaries()
    {
        var root = FindRepoRoot();
        var vi = LoadResw(Path.Combine(root, "src", "Lexora.Presentation", "Strings", "vi-VN", "Resources.resw"));
        var en = LoadResw(Path.Combine(root, "src", "Lexora.Presentation", "Strings", "en-US", "Resources.resw"));

        var errorCodes = typeof(ErrorCodes)
            .GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)
            .Where(f => f.IsLiteral && !f.IsInitOnly && f.FieldType == typeof(string))
            .Select(f => (string)f.GetRawConstantValue()!)
            .ToList();

        Assert.NotEmpty(errorCodes);
        foreach (var code in errorCodes)
        {
            Assert.True(vi.ContainsKey(code), $"ErrorCode '{code}' is missing in vi-VN Resources.resw.");
            Assert.True(en.ContainsKey(code), $"ErrorCode '{code}' is missing in en-US Resources.resw.");
        }
    }
}
