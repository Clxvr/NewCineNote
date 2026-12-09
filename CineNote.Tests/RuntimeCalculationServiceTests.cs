using CineNote.Models;
using CineNote.Services;

namespace CineNote.Tests;

/// <summary>
/// Расчёты хронометража и объёма сценария (день 19) — чистая логика без базы данных.
/// </summary>
public class RuntimeCalculationServiceTests
{
    private const int WordsPerMinute = 150;
    private const int WordsPerPage = 250;

    private readonly RuntimeCalculationService _service = new();

    private static Scene SceneWithWords(
        int words,
        MovieAct act = MovieAct.Act1,
        SceneStatus status = SceneStatus.Draft,
        int number = 1)
    {
        return new Scene
        {
            SceneNumber = number,
            Act = act,
            Status = status,
            ActionDescription = string.Join(" ", Enumerable.Repeat("слово", words))
        };
    }

    [Fact]
    public void EmptyScenario_ProducesZeroSummary()
    {
        var summary = _service.CalculateProjectRuntime(Array.Empty<Scene>());

        Assert.Equal(0, summary.TotalScenes);
        Assert.Equal(0, summary.TotalWords);
        Assert.Equal(0d, summary.TotalMinutes);
        Assert.Equal(0, summary.EstimatedPages);
        Assert.Equal(0, summary.ReadinessPercent);
        Assert.Empty(summary.SceneItems);
    }

    [Fact]
    public void ThreeHundredWords_IsTwoMinutesAndTwoPages()
    {
        var summary = _service.CalculateProjectRuntime(new[] { SceneWithWords(300) });

        Assert.Equal(300, summary.TotalWords);
        Assert.Equal(300d / WordsPerMinute, summary.TotalMinutes);
        Assert.Equal(2, summary.EstimatedPages);
    }

    [Fact]
    public void Pages_CeilToWholePage()
    {
        // 251 слово = начатая третья страница, поэтому 2 страницы
        var summary = _service.CalculateProjectRuntime(new[] { SceneWithWords(251) });

        Assert.Equal(2, summary.EstimatedPages);
        Assert.Equal(Math.Round(251d / WordsPerMinute, 2), summary.TotalMinutes);
    }

    [Fact]
    public void ReadinessPercent_DependsOnReadyStatuses()
    {
        var scenes = new[]
        {
            SceneWithWords(10, status: SceneStatus.Ready, number: 1),
            SceneWithWords(10, status: SceneStatus.Ready, number: 2),
            SceneWithWords(10, status: SceneStatus.Draft, number: 3),
            SceneWithWords(10, status: SceneStatus.InProgress, number: 4)
        };

        var summary = _service.CalculateProjectRuntime(scenes);

        Assert.Equal(4, summary.TotalScenes);
        Assert.Equal(2, summary.ReadyScenes);
        Assert.Equal(50, summary.ReadinessPercent);
    }

    [Fact]
    public void MinutesAreSummedPerAct()
    {
        var scenes = new[]
        {
            SceneWithWords(150, MovieAct.Act1, number: 1),
            SceneWithWords(300, MovieAct.Act2, number: 2),
            SceneWithWords(450, MovieAct.Act3, number: 3)
        };

        var summary = _service.CalculateProjectRuntime(scenes);

        Assert.Equal(1d, summary.Act1Minutes);
        Assert.Equal(2d, summary.Act2Minutes);
        Assert.Equal(3d, summary.Act3Minutes);
        Assert.Equal(6d, summary.TotalMinutes);
    }

    [Fact]
    public void HtmlTags_AreRemovedBeforeCountingWords()
    {
        var scene = new Scene
        {
            SceneNumber = 1,
            ActionDescription = "<p>Привет</p> <b>мир</b> &amp; тишина"
        };

        var summary = _service.CalculateProjectRuntime(new[] { scene });

        // «Привет мир & тишина» — 4 слова
        Assert.Equal(4, summary.TotalWords);
        Assert.Equal("Привет мир & тишина", summary.SceneItems[0].PlainText);
    }

    [Fact]
    public void SceneItems_AreOrderedByActThenNumber()
    {
        var scenes = new[]
        {
            SceneWithWords(10, MovieAct.Act2, number: 3),
            SceneWithWords(10, MovieAct.Act1, number: 2),
            SceneWithWords(10, MovieAct.Act1, number: 1)
        };

        var summary = _service.CalculateProjectRuntime(scenes);

        Assert.Equal(new[] { 1, 2, 3 }, summary.SceneItems.Select(i => i.Scene.SceneNumber));
    }

    [Theory]
    [InlineData(0d, "0 мин")]
    [InlineData(0.4d, "24 сек")]
    [InlineData(45d, "45 мин")]
    [InlineData(90d, "1 ч 30 мин")]
    public void FormatMinutes_ProducesReadableText(double minutes, string expected)
    {
        Assert.Equal(expected, RuntimeCalculationService.FormatMinutes(minutes));
    }

    [Theory]
    [InlineData(0d, "0 сек")]
    [InlineData(0.01d, "1 сек")]
    [InlineData(0.5d, "30 сек")]
    [InlineData(2d, "2 мин")]
    public void FormatSceneDuration_UsesSecondsForShortScenes(double minutes, string expected)
    {
        Assert.Equal(expected, RuntimeCalculationService.FormatSceneDuration(minutes));
    }
}
