using System.Net;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;
using CineNote.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace CineNote.Services
{
    public class ScriptExportService
    {
        static ScriptExportService()
        {
            QuestPDF.Settings.License = LicenseType.Community;
            QuestPDF.Settings.UseSystemFonts = true;
            QuestPDF.Settings.ThrowOnMissingFontFamilies = false;
        }

        public byte[] GeneratePdf(
            MovieProject project,
            IEnumerable<Scene> scenes,
            bool includeTitlePage = true,
            ProjectRuntimeSummary? runtime = null)
        {
            var ordered = scenes
                .OrderBy(s => s.Act)
                .ThenBy(s => s.SceneNumber)
                .ToList();

            var document = Document.Create(container =>
            {
                if (includeTitlePage)
                {
                    container.Page(page =>
                    {
                        page.Size(PageSizes.A4);
                        page.MarginLeft(3.5f, Unit.Centimetre);
                        page.MarginRight(2.0f, Unit.Centimetre);
                        page.MarginTop(2.5f, Unit.Centimetre);
                        page.MarginBottom(2.5f, Unit.Centimetre);
                        page.DefaultTextStyle(x => x.FontFamily("Courier New").FontSize(12).FontColor(Colors.Black));

                        page.Content().Column(col =>
                        {
                            col.Item().PaddingTop(6.5f, Unit.Centimetre).AlignCenter()
                                .Text(project.Title.ToUpperInvariant()).FontSize(18).Bold();

                            col.Item().PaddingTop(14).AlignCenter()
                                .Text($"Жанр: {project.Genre.ToDisplayName()}");

                            col.Item().PaddingTop(28).AlignCenter()
                                .Text("Автор сценария:");

                            col.Item().PaddingTop(4).AlignCenter()
                                .Text(project.User?.Name ?? "Автор CineNote").Bold();

                            if (!string.IsNullOrWhiteSpace(project.Logline))
                            {
                                col.Item().PaddingTop(36).PaddingHorizontal(1.0f, Unit.Centimetre)
                                    .AlignCenter().Text(project.Logline).FontSize(11);
                            }
                        });

                        page.Footer().Column(col =>
                        {
                            col.Item().LineHorizontal(0.5f).LineColor(Colors.Grey.Lighten1);
                            col.Item().PaddingTop(6).Text($"Редакция: {DateTime.Now:dd.MM.yyyy}").FontSize(11);
                            if (runtime != null)
                            {
                                col.Item().Text($"Хронометраж: ~{RuntimeCalculationService.FormatMinutes(runtime.TotalMinutes)} (~{runtime.EstimatedPages:0.#} стр.)").FontSize(11);
                            }
                            col.Item().Text("Подготовлено в системе CineNote").FontSize(11);
                        });
                    });
                }

                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.MarginLeft(3.5f, Unit.Centimetre);
                    page.MarginRight(2.0f, Unit.Centimetre);
                    page.MarginTop(2.5f, Unit.Centimetre);
                    page.MarginBottom(2.5f, Unit.Centimetre);
                    page.DefaultTextStyle(x => x.FontFamily("Courier New").FontSize(12).LineHeight(1.25f).FontColor(Colors.Black));

                    page.Footer().AlignCenter().Text(text =>
                    {
                        text.CurrentPageNumber().FontSize(11);
                        text.Span(".").FontSize(11);
                    });

                    page.Content().Column(col =>
                    {
                        foreach (var scene in ordered)
                        {
                            RenderSceneToPdfColumn(col, scene);
                            col.Item().PaddingBottom(14);
                        }
                    });
                });
            });

            return document.GeneratePdf();
        }

        public byte[] GenerateSingleScenePdf(string projectTitle, Scene scene)
        {
            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.MarginLeft(3.5f, Unit.Centimetre);
                    page.MarginRight(2.0f, Unit.Centimetre);
                    page.MarginTop(2.5f, Unit.Centimetre);
                    page.MarginBottom(2.5f, Unit.Centimetre);
                    page.DefaultTextStyle(x => x.FontFamily("Courier New").FontSize(12).LineHeight(1.25f).FontColor(Colors.Black));

                    page.Header().PaddingBottom(8).Row(row =>
                    {
                        row.RelativeItem().Text(projectTitle.ToUpperInvariant()).FontSize(10).FontColor(Colors.Grey.Darken1);
                        row.ConstantItem(120).AlignRight().Text($"Сцена №{scene.SceneNumber}").FontSize(10).FontColor(Colors.Grey.Darken1);
                    });

                    page.Footer().AlignCenter().Text(text =>
                    {
                        text.CurrentPageNumber().FontSize(11);
                        text.Span(".").FontSize(11);
                    });

                    page.Content().Column(col => RenderSceneToPdfColumn(col, scene));
                });
            });

            return document.GeneratePdf();
        }

        private void RenderSceneToPdfColumn(ColumnDescriptor col, Scene scene)
        {
            col.Item().PaddingBottom(8).Text($"{scene.SceneNumber}. {scene.Slugline}".ToUpperInvariant());

            var lines = ConvertHtmlToScreenplayLines(scene.ActionDescription);
            if (!lines.Any())
            {
                col.Item().PaddingBottom(8).Text("Описание сцены отсутствует.").FontColor(Colors.Grey.Medium);
                return;
            }

            foreach (var line in lines)
            {
                switch (line.Kind)
                {
                    case ScreenplayLineKind.Character:
                        col.Item().PaddingTop(8).PaddingLeft(5.5f, Unit.Centimetre)
                            .Text(line.Text.ToUpperInvariant());
                        break;
                    case ScreenplayLineKind.Parenthetical:
                        string paren = line.Text.StartsWith("(") ? line.Text : $"({line.Text})";
                        col.Item().PaddingLeft(4.0f, Unit.Centimetre).PaddingRight(3.5f, Unit.Centimetre)
                            .Text(paren);
                        break;
                    case ScreenplayLineKind.Dialogue:
                        col.Item().PaddingLeft(2.5f, Unit.Centimetre).PaddingRight(2.5f, Unit.Centimetre)
                            .PaddingBottom(8).Text(line.Text);
                        break;
                    case ScreenplayLineKind.SceneHeading:
                        col.Item().PaddingTop(10).PaddingBottom(6).Text(line.Text.ToUpperInvariant());
                        break;
                    default:
                        col.Item().PaddingBottom(8).Text(line.Text);
                        break;
                }
            }
        }

        public string BuildPrintableHtml(MovieProject project, IEnumerable<Scene> scenes, bool includeTitlePage = true, ProjectRuntimeSummary? runtime = null)
        {
            var sb = new StringBuilder();
            if (includeTitlePage)
            {
                sb.Append("<div class='title-page'>");
                sb.Append("<div></div>");
                sb.Append("<div class='title-center'>");
                sb.Append($"<div class='title-main'>{WebUtility.HtmlEncode(project.Title.ToUpperInvariant())}</div>");
                sb.Append($"<div class='title-meta'>Жанр: {WebUtility.HtmlEncode(project.Genre.ToDisplayName())}</div>");
                sb.Append("<div class='title-meta' style='margin-top:24px;'>Автор сценария:</div>");
                sb.Append($"<div class='title-meta'><strong>{WebUtility.HtmlEncode(project.User?.Name ?? "Автор CineNote")}</strong></div>");
                if (!string.IsNullOrWhiteSpace(project.Logline))
                {
                    sb.Append($"<div class='title-logline'>{WebUtility.HtmlEncode(project.Logline)}</div>");
                }
                sb.Append("</div>");
                sb.Append("<div class='title-footer'>");
                sb.Append($"<div>Редакция: {DateTime.Now:dd.MM.yyyy}</div>");
                if (runtime != null)
                {
                    sb.Append($"<div>Хронометраж: ~{WebUtility.HtmlEncode(RuntimeCalculationService.FormatMinutes(runtime.TotalMinutes))} (~{runtime.EstimatedPages:0.#} стр.)</div>");
                }
                sb.Append("<div>Подготовлено в системе CineNote</div>");
                sb.Append("</div></div>");
            }

            foreach (var scene in scenes.OrderBy(s => s.Act).ThenBy(s => s.SceneNumber))
            {
                sb.Append(BuildSingleScenePrintableHtml(scene));
            }

            return sb.ToString();
        }

        public string BuildSingleScenePrintableHtml(Scene scene)
        {
            var sb = new StringBuilder();
            sb.Append("<div class='scene-block'>");
            sb.Append($"<div class='slugline'>{scene.SceneNumber}. {WebUtility.HtmlEncode(scene.Slugline)}</div>");

            var lines = ConvertHtmlToScreenplayLines(scene.ActionDescription);
            if (!lines.Any())
            {
                sb.Append("<div class='action'>Описание сцены отсутствует.</div>");
            }
            else
            {
                foreach (var line in lines)
                {
                    string encoded = WebUtility.HtmlEncode(line.Text);
                    switch (line.Kind)
                    {
                        case ScreenplayLineKind.Character:
                            sb.Append($"<div class='character'>{encoded.ToUpperInvariant()}</div>");
                            break;
                        case ScreenplayLineKind.Parenthetical:
                            string paren = line.Text.StartsWith("(") ? encoded : $"({encoded})";
                            sb.Append($"<div class='parenthetical'>{paren}</div>");
                            break;
                        case ScreenplayLineKind.Dialogue:
                            sb.Append($"<div class='dialogue'>{encoded}</div>");
                            break;
                        case ScreenplayLineKind.SceneHeading:
                            sb.Append($"<div class='slugline'>{encoded.ToUpperInvariant()}</div>");
                            break;
                        default:
                            sb.Append($"<div class='action'>{encoded}</div>");
                            break;
                    }
                }
            }

            sb.Append("</div>");
            return sb.ToString();
        }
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
