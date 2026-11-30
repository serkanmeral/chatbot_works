using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

var baseUrl = (args.FirstOrDefault(arg => arg.StartsWith("http", StringComparison.OrdinalIgnoreCase))
    ?? "http://localhost:18080").TrimEnd('/');
var oraclePath = Find("docs", "eval", "live.md");
var reportPath = Path.Combine(Path.GetDirectoryName(oraclePath)!, "live-report.md");
var rows = LiveOracle.Read(oraclePath);
if (rows.Count == 0)
{
    Console.Error.WriteLine("Altın kümede satır yok.");
    return 1;
}

var json = new JsonSerializerOptions(JsonSerializerDefaults.Web);
using var http = new HttpClient { BaseAddress = new Uri(baseUrl + "/"), Timeout = TimeSpan.FromMinutes(3) };

using (var health = await http.GetAsync("health"))
{
    if (!health.IsSuccessStatusCode)
    {
        Console.Error.WriteLine($"Masa ayakta değil: {(int)health.StatusCode}");
        return 1;
    }
}

var opened = await http.PostAsJsonAsync(
    "api/conversations",
    new { name = "Altın küme", company = "Örnek Sanayi", phone = "05320000000", email = "altin@firma.test" },
    json);
opened.EnsureSuccessStatusCode();
var conversation = await opened.Content.ReadFromJsonAsync<ConversationBody>(json);
if (conversation is null)
{
    Console.Error.WriteLine("Konuşma açılmadı.");
    return 1;
}

var results = new List<RowResult>();
for (var index = 0; index < rows.Count; index++)
{
    var row = rows[index];
    Console.WriteLine($"[{index + 1}/{rows.Count}] {row.Question}");
    results.Add(await Ask(http, json, conversation.Id, row));
}

var passed = results.Count(result => result.Failures.Count == 0);
await File.WriteAllTextAsync(reportPath, Report(baseUrl, results), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
Console.WriteLine($"Geçen {passed}/{results.Count}. Rapor: {reportPath}");
return passed == results.Count ? 0 : 1;

static async Task<RowResult> Ask(HttpClient http, JsonSerializerOptions json, Guid conversationId, LiveRow row)
{
    try
    {
        var response = await http.PostAsJsonAsync(
            $"api/conversations/{conversationId}/questions",
            new { text = row.Question },
            json);
        var body = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode)
        {
            return new RowResult(row, [$"HTTP {(int)response.StatusCode}"]);
        }

        var question = JsonSerializer.Deserialize<QuestionBody>(body, json);
        if (question is null)
        {
            return new RowResult(row, ["Cevap gövdesi okunamadı."]);
        }

        return new RowResult(row, LiveOracle.Judge(row, question), question);
    }
    catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
    {
        return new RowResult(row, [ex.Message]);
    }
}

static string Report(string baseUrl, IReadOnlyList<RowResult> results)
{
    var passed = results.Count(result => result.Failures.Count == 0);
    var builder = new StringBuilder();
    builder.AppendLine("# Canlı altın küme sonucu");
    builder.AppendLine();
    builder.AppendLine($"Tarih: {DateTimeOffset.Now:yyyy-MM-dd HH:mm}");
    builder.AppendLine($"Masa: {baseUrl}");
    builder.AppendLine($"Geçen: {passed} / {results.Count}");
    builder.AppendLine();
    builder.AppendLine("## Gruplar");
    builder.AppendLine();
    builder.AppendLine("| Grup | Geçen | Toplam |");
    builder.AppendLine("| --- | --- | --- |");
    foreach (var group in results.GroupBy(result => result.Row.Group))
    {
        var groupPassed = group.Count(result => result.Failures.Count == 0);
        builder.AppendLine($"| {group.Key} | {groupPassed} | {group.Count()} |");
    }

    builder.AppendLine();
    builder.AppendLine("## Kalanlar");
    builder.AppendLine();
    var failed = results.Where(result => result.Failures.Count > 0).ToArray();
    if (failed.Length == 0)
    {
        builder.AppendLine("Kalan satır yok.");
        return builder.ToString();
    }

    foreach (var result in failed)
    {
        builder.AppendLine($"### {result.Row.Question}");
        builder.AppendLine();
        foreach (var failure in result.Failures)
        {
            builder.AppendLine($"- {failure}");
        }

        if (result.Answer is not null)
        {
            var answer = result.Answer.Length > 500 ? result.Answer[..500] + "…" : result.Answer;
            builder.AppendLine();
            builder.AppendLine("Cevap:");
            builder.AppendLine();
            builder.AppendLine(answer);
        }

        builder.AppendLine();
    }

    return builder.ToString();
}

static string Find(params string[] parts)
{
    var dir = new DirectoryInfo(AppContext.BaseDirectory);
    while (dir is not null)
    {
        var candidate = Path.Combine(new[] { dir.FullName }.Concat(parts).ToArray());
        if (File.Exists(candidate))
        {
            return candidate;
        }

        dir = dir.Parent;
    }

    throw new FileNotFoundException("Altın küme dosyası bulunamadı.");
}

internal sealed record ConversationBody(Guid Id);

internal sealed record QuestionBody(string? Topic, string? Scope, string? Answer, SourceBody[]? Sources);

internal sealed record SourceBody(string Code, string Title);

internal sealed record LiveRow(
    string Group,
    string Question,
    string Scope,
    string Topic,
    string SourceRule,
    string[] Required,
    string[] Forbidden);

internal sealed record RowResult(LiveRow Row, IReadOnlyList<string> Failures, QuestionBody? AnswerBody = null)
{
    public string? Answer => AnswerBody?.Answer;
}

internal static class LiveOracle
{
    public static IReadOnlyList<LiveRow> Read(string path)
    {
        var rows = new List<LiveRow>();
        foreach (var rawLine in File.ReadAllLines(path))
        {
            var line = rawLine.Trim();
            if (!line.StartsWith('|') || line.Contains("---", StringComparison.Ordinal))
            {
                continue;
            }

            var cells = line.Split('|', StringSplitOptions.TrimEntries);
            if (cells.Length < 8 || cells[1] == "Grup")
            {
                continue;
            }

            rows.Add(new LiveRow(
                cells[1],
                cells[2],
                cells[3],
                cells[4],
                cells[5],
                Split(cells[6]),
                Split(cells[7])));
        }

        return rows;
    }

    public static IReadOnlyList<string> Judge(LiveRow row, QuestionBody question)
    {
        var failures = new List<string>();
        if (!string.Equals(row.Scope, question.Scope, StringComparison.Ordinal))
        {
            failures.Add($"Kapsam: beklenen {row.Scope}, gelen {question.Scope ?? "boş"}.");
        }

        if (!string.Equals(row.Topic, question.Topic, StringComparison.Ordinal))
        {
            failures.Add($"Konu: beklenen {row.Topic}, gelen {question.Topic ?? "boş"}.");
        }

        var actual = (question.Sources ?? []).Select(source => source.Code).ToArray();
        failures.AddRange(JudgeSources(row.SourceRule, actual));

        var answer = question.Answer ?? "";
        foreach (var piece in row.Required)
        {
            if (!answer.Contains(piece, StringComparison.OrdinalIgnoreCase))
            {
                failures.Add($"Eksik parça: {piece}");
            }
        }

        foreach (var piece in row.Forbidden)
        {
            if (answer.Contains(piece, StringComparison.OrdinalIgnoreCase))
            {
                failures.Add($"Yasak parça: {piece}");
            }
        }

        if (!EndsCleanly(answer))
        {
            failures.Add("Cevap cümle sonunda bitmiyor.");
        }

        return failures;
    }

    private static IEnumerable<string> JudgeSources(string rule, IReadOnlyList<string> actual)
    {
        if (string.IsNullOrWhiteSpace(rule))
        {
            if (actual.Count > 0)
            {
                yield return $"Kaynak beklenmiyordu, gelen: {string.Join(", ", actual)}.";
            }

            yield break;
        }

        var exact = rule.StartsWith("tam:", StringComparison.Ordinal);
        var present = rule.StartsWith("var:", StringComparison.Ordinal);
        if (!exact && !present)
        {
            yield return $"Kaynak kuralı okunamadı: {rule}";
            yield break;
        }

        var expected = rule[(rule.IndexOf(':') + 1)..]
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (exact && !SameSet(expected, actual))
        {
            yield return $"Kaynak kümesi: beklenen {string.Join(", ", expected)}, gelen {string.Join(", ", actual)}.";
        }

        if (present)
        {
            var missing = expected.Where(code => !actual.Contains(code, StringComparer.Ordinal)).ToArray();
            if (missing.Length > 0)
            {
                yield return $"Kaynak eksik: {string.Join(", ", missing)}. Gelen: {string.Join(", ", actual)}.";
            }
        }
    }

    private static bool SameSet(IReadOnlyList<string> expected, IReadOnlyList<string> actual)
    {
        return expected.Count == actual.Count
            && expected.All(code => actual.Contains(code, StringComparer.Ordinal));
    }

    private static bool EndsCleanly(string answer)
    {
        var text = answer.Trim().TrimEnd('"', '\'', '”', '’', ')', '»');
        if (text.Length == 0)
        {
            return false;
        }

        return text[^1] is '.' or '!' or '?';
    }

    private static string[] Split(string cell)
    {
        return cell.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }
}
