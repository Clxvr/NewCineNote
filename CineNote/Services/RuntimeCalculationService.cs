using System.Net;
using System.Text.RegularExpressions;
using CineNote.Models;

namespace CineNote.Services
{
    public class RuntimeCalculationService
    {
        private const double WordsPerMinute = 150.0;
        private const double WordsPerPage = 250.0;

        public ProjectRuntimeSummary CalculateProjectRuntime(IEnumerable<Scene> scenes)
        {
            var ordered = scenes
                .OrderBy(s => s.Act)
                .ThenBy(s => s.SceneNumber)
                .ToList();

            var items = ordered.Select(scene =>
            {
                string plain = StripHtml(scene.ActionDescription);
                int words = CountWords(plain);
                double minutes = words / WordsPerMinute;

                return new SceneRuntimeItem
                {
                    Scene = scene,
                    WordCount = words,
                    EstimatedMinutes = minutes,
                    PlainText = plain
                };
            }).ToList();

            double totalMinutes = Math.Round(items.Sum(i => i.EstimatedMinutes), 2);
            int totalScenes = items.Count;
            int readyScenes = items.Count(i => i.Scene.Status == SceneStatus.Ready);
            int readinessPercent = totalScenes > 0
                ? (int)Math.Round((double)readyScenes / totalScenes * 100)
                : 0;

            return new ProjectRuntimeSummary
            {
                TotalScenes = totalScenes,
                ReadyScenes = readyScenes,
                ReadinessPercent = readinessPercent,
                TotalWords = items.Sum(i => i.WordCount),
                TotalMinutes = totalMinutes,
                EstimatedPages = EstimatePages(items.Sum(i => i.WordCount)),
                Act1Minutes = Math.Round(items.Where(i => i.Scene.Act == MovieAct.Act1).Sum(i => i.EstimatedMinutes), 2),
                Act2Minutes = Math.Round(items.Where(i => i.Scene.Act == MovieAct.Act2).Sum(i => i.EstimatedMinutes), 2),
                Act3Minutes = Math.Round(items.Where(i => i.Scene.Act == MovieAct.Act3).Sum(i => i.EstimatedMinutes), 2),
                SceneItems = items
            };
        }

        public static string FormatMinutes(double minutes)
        {
            if (minutes <= 0)
                return "0 мин";

            if (minutes < 1)
            {
                int seconds = (int)Math.Round(minutes * 60);
                return seconds < 1 ? "0 мин" : $"{seconds} сек";
            }

            int rounded = (int)Math.Round(minutes);
            if (rounded < 60)
                return $"{minutes:0.#} мин";

            int hours = rounded / 60;
            int rem = rounded % 60;
            return $"{hours} ч {rem} мин";
        }

        public static string FormatSceneDuration(double minutes)
        {
            if (minutes <= 0)
                return "0 сек";

            double seconds = minutes * 60;
            if (seconds < 60)
                return $"{Math.Max(1, (int)Math.Round(seconds))} сек";

            return $"{minutes:0.#} мин";
        }

        private static int EstimatePages(int words)
        {
            if (words <= 0)
                return 0;

            // Страница А4 ≈ 250 слов: начатая страница считается целой
            return (int)Math.Ceiling(words / WordsPerPage);
        }

        private static string StripHtml(string? html)
        {
            if (string.IsNullOrWhiteSpace(html))
                return string.Empty;

            string text = Regex.Replace(html, "<[^>]+>", " ");
            text = WebUtility.HtmlDecode(text);
            return Regex.Replace(text, @"\s+", " ").Trim();
        }

        private static int CountWords(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return 0;

            return text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;
        }
    }

    public class ProjectRuntimeSummary
    {
        public int TotalScenes { get; set; }
        public int ReadyScenes { get; set; }
        public int ReadinessPercent { get; set; }
        public int TotalWords { get; set; }
        public double TotalMinutes { get; set; }
        public int EstimatedPages { get; set; }
        public double Act1Minutes { get; set; }
        public double Act2Minutes { get; set; }
        public double Act3Minutes { get; set; }
        public List<SceneRuntimeItem> SceneItems { get; set; } = new();
    }

    public class SceneRuntimeItem
    {
        public Scene Scene { get; set; } = default!;
        public int WordCount { get; set; }
        public double EstimatedMinutes { get; set; }
        public string PlainText { get; set; } = string.Empty;
    }
}
