using System.Net;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;
using CineNote.Models;

namespace CineNote.Services
{
    public class ScriptExportService
    {
        public string GenerateFountain(MovieProject project, IEnumerable<Scene> scenes)
        {
            var sb = new StringBuilder();

            sb.AppendLine($"Title: {project.Title}");
            sb.AppendLine("Credit: Сценарий");
            sb.AppendLine($"Author: {project.User?.Name ?? "Автор CineNote"}");
            sb.AppendLine($"Genre: {project.Genre.ToDisplayName()}");
            sb.AppendLine($"Draft date: {DateTime.Now:dd.MM.yyyy}");
            if (!string.IsNullOrWhiteSpace(project.Logline))
            {
                sb.AppendLine($"Notes: {project.Logline.Replace("\r", " ").Replace("\n", " ")}");
            }
            sb.AppendLine();
            sb.AppendLine("===");
            sb.AppendLine();

            var ordered = scenes
                .OrderBy(s => s.Act)
                .ThenBy(s => s.SceneNumber)
                .ToList();

            foreach (var scene in ordered)
            {
                string slugline = scene.Slugline.Trim();
                if (!slugline.StartsWith("ИНТ") && !slugline.StartsWith("НАТ") &&
                    !slugline.StartsWith("INT") && !slugline.StartsWith("EXT"))
                {
                    slugline = $".{slugline}";
                }
                else
                {
                    slugline = $".{slugline}";
                }

                sb.AppendLine($"{slugline} #{scene.SceneNumber}#");
                if (!string.IsNullOrWhiteSpace(scene.Title))
                {
                    sb.AppendLine($"[[Сцена {scene.SceneNumber}: {scene.Title}]]");
                }
                sb.AppendLine();

                var lines = ConvertHtmlToScreenplayLines(scene.ActionDescription);
                foreach (var line in lines)
                {
                    switch (line.Kind)
                    {
                        case ScreenplayLineKind.Character:
                            sb.AppendLine(line.Text.ToUpperInvariant());
                            break;
                        case ScreenplayLineKind.Parenthetical:
                            string paren = line.Text.StartsWith("(") ? line.Text : $"({line.Text})";
                            sb.AppendLine(paren);
                            break;
                        case ScreenplayLineKind.Dialogue:
                            sb.AppendLine(line.Text);
                            sb.AppendLine();
                            break;
                        case ScreenplayLineKind.SceneHeading:
                            sb.AppendLine($".{line.Text.ToUpperInvariant()}");
                            sb.AppendLine();
                            break;
                        default:
                            sb.AppendLine(line.Text);
                            sb.AppendLine();
                            break;
                    }
                }

                sb.AppendLine();
            }

            return sb.ToString();
        }

        public string GenerateJsonStructure(
            MovieProject project,
            IEnumerable<Scene> scenes,
            IEnumerable<Character> characters)
        {
            var payload = new
            {
                exportFormat = "CineNote-Structure-v1",
                exportedAt = DateTime.UtcNow,
                project = new
                {
                    id = project.Id,
                    title = project.Title,
                    genre = project.Genre.ToDisplayName(),
                    logline = project.Logline,
                    author = project.User?.Name ?? string.Empty
                },
                characters = characters.Select(c => new
                {
                    id = c.Id,
                    name = c.Name,
                    role = c.Role.ToDisplayName(),
                    description = c.Description
                }),
                scenes = scenes
                    .OrderBy(s => s.Act)
                    .ThenBy(s => s.SceneNumber)
                    .Select(s => new
                    {
                        number = s.SceneNumber,
                        act = s.Act.ToDisplayName(),
                        title = s.Title,
                        slugline = s.Slugline,
                        locationType = s.LocationType.ToDisplayName(),
                        locationName = s.LocationName,
                        timeOfDay = s.TimeOfDay.ToDisplayName(),
                        status = s.Status.ToDisplayName(),
                        dramaticStructure = s.DramaticStructure.ToDisplayName(),
                        characters = s.SceneCharacters.Select(sc => sc.Character?.Name).Where(n => n != null),
                        props = s.SceneProps.Select(sp => new
                        {
                            name = sp.Name,
                            category = sp.Category.ToDisplayName(),
                            quantity = sp.Quantity
                        }),
                        contentLines = ConvertHtmlToScreenplayLines(s.ActionDescription)
                            .Select(l => new { kind = l.Kind.ToString(), text = l.Text })
                    })
            };

            return JsonSerializer.Serialize(payload, new JsonSerializerOptions
            {
                WriteIndented = true,
                Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
            });
        }

        public List<ScreenplayLine> ConvertHtmlToScreenplayLines(string? html)
        {
            var result = new List<ScreenplayLine>();
            if (string.IsNullOrWhiteSpace(html))
                return result;

            var matches = Regex.Matches(html, @"<(h1|h2|h3|h4|p|li)[^>]*>(.*?)</\1>", RegexOptions.IgnoreCase | RegexOptions.Singleline);
            if (matches.Count == 0)
            {
                string plain = CleanText(html);
                if (!string.IsNullOrWhiteSpace(plain))
                {
                    result.Add(new ScreenplayLine(ScreenplayLineKind.Action, plain));
                }
                return result;
            }

            foreach (Match match in matches)
            {
                string tag = match.Groups[1].Value.ToLowerInvariant();
                string text = CleanText(match.Groups[2].Value);
                if (string.IsNullOrWhiteSpace(text))
                    continue;

                var kind = tag switch
                {
                    "h1" => ScreenplayLineKind.SceneHeading,
                    "h2" => ScreenplayLineKind.Character,
                    "h3" => ScreenplayLineKind.Parenthetical,
                    "h4" => ScreenplayLineKind.Dialogue,
                    _ => ScreenplayLineKind.Action
                };

                result.Add(new ScreenplayLine(kind, text));
            }

            return result;
        }

        private static string CleanText(string raw)
        {
            string noTags = Regex.Replace(raw, "<[^>]+>", " ");
            string decoded = WebUtility.HtmlDecode(noTags);
            return Regex.Replace(decoded, @"\s+", " ").Trim();
        }
    }

    public enum ScreenplayLineKind
    {
        Action,
        SceneHeading,
        Character,
        Parenthetical,
        Dialogue
    }

    public record ScreenplayLine(ScreenplayLineKind Kind, string Text);
}
