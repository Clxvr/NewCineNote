using CineNote.Models;
using CineNote.Services;
using CineNote.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace CineNote.Tests;

/// <summary>
/// Продвинутый сценарный таймлайн (день 13): сдвиг, вставка и дублирование сцен
/// с автоматической перенумерацией. Работает на SQLite в памяти.
/// </summary>
public class SceneServiceOrderingTests : IAsyncLifetime
{
    private SqliteTestContextFactory _factory = null!;
    private SceneService _service = null!;
    private int _projectId;

    public async Task InitializeAsync()
    {
        _factory = new SqliteTestContextFactory();
        _service = new SceneService(_factory);

        var owner = await TestData.SeedUserAsync(_factory);
        var project = await TestData.SeedProjectAsync(_factory, owner.Id);
        _projectId = project.Id;
    }

    public Task DisposeAsync()
    {
        _factory.Dispose();
        return Task.CompletedTask;
    }

    [Fact]
    public async Task CreateScene_AppendsAtTheEnd()
    {
        await TestData.SeedScenesAsync(_factory, _projectId, (1, MovieAct.Act1), (2, MovieAct.Act1));

        var created = await _service.CreateSceneAsync(new Scene
        {
            MovieProjectId = _projectId,
            Title = "Финал"
        });

        Assert.Equal(3, created.SceneNumber);
        Assert.Equal(new[] { 1, 2, 3 }, await TestData.ReadSceneNumbersAsync(_factory, _projectId));
    }

    [Fact]
    public async Task MoveSceneUp_FirstSceneInAct_IsNotMoved()
    {
        var scenes = await TestData.SeedScenesAsync(
            _factory, _projectId,
            (1, MovieAct.Act1), (2, MovieAct.Act1), (3, MovieAct.Act1));

        bool moved = await _service.MoveSceneUpAsync(scenes[0].Id);

        Assert.False(moved);
        Assert.Equal(new[] { 1, 2, 3 }, await TestData.ReadSceneNumbersAsync(_factory, _projectId));
    }

    [Fact]
    public async Task MoveSceneUp_AtActBoundary_DoesNotCrossIntoPreviousAct()
    {
        var scenes = await TestData.SeedScenesAsync(
            _factory, _projectId,
            (1, MovieAct.Act1), (2, MovieAct.Act2));

        bool moved = await _service.MoveSceneUpAsync(scenes[1].Id);

        Assert.False(moved);
        var ordered = await TestData.ReadScenesAsync(_factory, _projectId);
        Assert.Equal(new[] { MovieAct.Act1, MovieAct.Act2 }, ordered.Select(s => s.Act));
    }

    [Fact]
    public async Task MoveSceneDown_SwapsWithNextSceneInSameAct()
    {
        var scenes = await TestData.SeedScenesAsync(
            _factory, _projectId,
            (1, MovieAct.Act1), (2, MovieAct.Act1), (3, MovieAct.Act1));

        bool moved = await _service.MoveSceneDownAsync(scenes[0].Id);

        Assert.True(moved);
        var ordered = await TestData.ReadScenesAsync(_factory, _projectId);
        Assert.Equal(new[] { "Сцена 2", "Сцена 1", "Сцена 3" }, ordered.Select(s => s.Title));
        Assert.Equal(new[] { 1, 2, 3 }, ordered.Select(s => s.SceneNumber));
    }

    [Fact]
    public async Task MoveSceneToAct_PlacesSceneAtEndOfTargetAct()
    {
        var scenes = await TestData.SeedScenesAsync(
            _factory, _projectId,
            (1, MovieAct.Act1), (2, MovieAct.Act1), (3, MovieAct.Act2));

        bool moved = await _service.MoveSceneToActAsync(scenes[0].Id, MovieAct.Act2);

        Assert.True(moved);
        var ordered = await TestData.ReadScenesAsync(_factory, _projectId);
        Assert.Equal(new[] { "Сцена 2", "Сцена 3", "Сцена 1" }, ordered.Select(s => s.Title));
        Assert.Equal(new[] { MovieAct.Act1, MovieAct.Act2, MovieAct.Act2 }, ordered.Select(s => s.Act));
        Assert.Equal(new[] { 1, 2, 3 }, ordered.Select(s => s.SceneNumber));
    }

    [Fact]
    public async Task InsertSceneAfter_ShiftsSubsequentNumbers()
    {
        await TestData.SeedScenesAsync(
            _factory, _projectId,
            (1, MovieAct.Act1), (2, MovieAct.Act1), (3, MovieAct.Act1));

        var inserted = await _service.InsertSceneAfterAsync(_projectId, 2, new Scene
        {
            Title = "Новая сцена",
            LocationName = "Улица"
        });

        Assert.Equal(3, inserted.SceneNumber);

        var ordered = await TestData.ReadScenesAsync(_factory, _projectId);
        Assert.Equal(new[] { 1, 2, 3, 4 }, ordered.Select(s => s.SceneNumber));
        Assert.Equal(
            new[] { "Сцена 1", "Сцена 2", "Новая сцена", "Сцена 3" },
            ordered.Select(s => s.Title));
    }

    [Fact]
    public async Task DuplicateScene_CopiesCharactersAndProps_AndShiftsNumbers()
    {
        var scenes = await TestData.SeedScenesAsync(
            _factory, _projectId,
            (1, MovieAct.Act1), (2, MovieAct.Act1), (3, MovieAct.Act1));

        Scene original = scenes[1]; // «Сцена 2»

        var hero = await TestData.AddCharacterAsync(_factory, _projectId, "Герой");
        var friend = await TestData.AddCharacterAsync(_factory, _projectId, "Друг");
        await TestData.LinkCharacterAsync(_factory, original.Id, hero.Id);
        await TestData.LinkCharacterAsync(_factory, original.Id, friend.Id);
        await TestData.AddPropAsync(_factory, original.Id, "Револьвер", quantity: 2);

        var copy = await _service.DuplicateSceneAsync(original.Id);

        Assert.NotNull(copy);
        Assert.Equal(3, copy!.SceneNumber);
        Assert.Equal("Сцена 2 (Копия)", copy.Title);
        Assert.Equal(new[] { 1, 2, 3, 4 }, await TestData.ReadSceneNumbersAsync(_factory, _projectId));

        await using var db = _factory.CreateDbContext();
        var savedCopy = await db.Scenes
            .Include(s => s.SceneCharacters)
            .Include(s => s.SceneProps)
            .SingleAsync(s => s.Id == copy.Id);

        Assert.Equal(2, savedCopy.SceneCharacters.Count);
        var prop = Assert.Single(savedCopy.SceneProps);
        Assert.Equal("Револьвер", prop.Name);
        Assert.Equal(2, prop.Quantity);
    }

    [Fact]
    public async Task DuplicateScene_WithoutTitle_GetsDefaultName()
    {
        var scenes = await TestData.SeedScenesAsync(_factory, _projectId, (1, MovieAct.Act1));

        await using (var db = _factory.CreateDbContext())
        {
            var scene = await db.Scenes.SingleAsync(s => s.Id == scenes[0].Id);
            scene.Title = string.Empty;
            await db.SaveChangesAsync();
        }

        var copy = await _service.DuplicateSceneAsync(scenes[0].Id);

        Assert.NotNull(copy);
        Assert.Equal(string.Empty, copy!.Title);
        Assert.Equal(2, copy.SceneNumber);
    }

    [Fact]
    public async Task RenumberScenes_ClosesGaps()
    {
        await TestData.SeedScenesAsync(
            _factory, _projectId,
            (1, MovieAct.Act1), (5, MovieAct.Act1), (9, MovieAct.Act1));

        await _service.RenumberScenesAsync(_projectId);

        var ordered = await TestData.ReadScenesAsync(_factory, _projectId);
        Assert.Equal(new[] { 1, 2, 3 }, ordered.Select(s => s.SceneNumber));
        Assert.Equal(new[] { "Сцена 1", "Сцена 5", "Сцена 9" }, ordered.Select(s => s.Title));
    }
}
