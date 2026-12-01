using System.Net;
using System.Text.RegularExpressions;
using CineNote.Models;

namespace CineNote.Services
{
    public class RuntimeCalculationService
    {
        private const double WordsPerMinute = 150.0;
        private const double BaseSceneMinutes = 0.5;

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
                double minutes = words == 0
                    ? BaseSceneMinutes
                    : Math.Round(BaseSceneMinutes + (words / WordsPerMinute), 1);

                return new SceneRuntimeItem
                {
                    Scene = scene,
                    WordCount = words,
                    EstimatedMinutes = minutes,
                    PlainText = plain
                };
            }).ToList();

            double totalMinutes = Math.Round(items.Sum(i => i.EstimatedMinutes), 1);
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
                EstimatedPages = totalMinutes,
                Act1Minutes = Math.Round(items.Where(i => i.Scene.Act == MovieAct.Act1).Sum(i => i.EstimatedMinutes), 1),
                Act2Minutes = Math.Round(items.Where(i => i.Scene.Act == MovieAct.Act2).Sum(i => i.EstimatedMinutes), 1),
                Act3Minutes = Math.Round(items.Where(i => i.Scene.Act == MovieAct.Act3).Sum(i => i.EstimatedMinutes), 1),
                SceneItems = items
            };
        }

        public static string FormatMinutes(double minutes)
        {
            int rounded = (int)Math.Round(minutes);
            if (rounded < 60)
                return $"{minutes:0.#} мин";

            int hours = rounded / 60;
            int rem = rounded % 60;
            return $"{hours} ч {rem} мин";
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
        public double EstimatedPages { get; set; }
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
