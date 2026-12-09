using CineNote.Data;
using CineNote.Models;
using Microsoft.EntityFrameworkCore;

namespace CineNote.Tests.Infrastructure;

/// <summary>Короткие помощники для подготовки данных в тестах.</summary>
internal static class TestData
{
    public static async Task<User> SeedUserAsync(
        IDbContextFactory<ApplicationDbContext> factory,
        string email = "author@cinenote.test",
        string role = UserRole.Screenwriter)
    {
        await using var db = factory.CreateDbContext();

        var user = new User
        {
            Name = "Тестовый сценарист",
            Email = email,
            Password = "Test1234", // в тестах логики авторизации хэш не проверяется
            GlobalRole = role,
            IsEmailConfirmed = true
        };

        db.Users.Add(user);
        await db.SaveChangesAsync();
        return user;
    }

    public static async Task<MovieProject> SeedProjectAsync(
        IDbContextFactory<ApplicationDbContext> factory,
        int ownerId,
        string title = "Тестовый фильм")
    {
        await using var db = factory.CreateDbContext();

        var project = new MovieProject
        {
            Title = title,
            UserId = ownerId,
            Genre = Genre.Drama
        };

        db.MovieProjects.Add(project);
        await db.SaveChangesAsync();
        return project;
    }

    /// <summary>Добавляет сцены с заданными номерами и актами.</summary>
    public static async Task<List<Scene>> SeedScenesAsync(
        IDbContextFactory<ApplicationDbContext> factory,
        int projectId,
        params (int Number, MovieAct Act)[] specs)
    {
        await using var db = factory.CreateDbContext();

        var scenes = specs.Select(spec => new Scene
        {
            MovieProjectId = projectId,
            SceneNumber = spec.Number,
            Act = spec.Act,
            Title = $"Сцена {spec.Number}",
            LocationName = "Квартира"
        }).ToList();

        db.Scenes.AddRange(scenes);
        await db.SaveChangesAsync();
        return scenes;
    }

    public static async Task<Character> AddCharacterAsync(
        IDbContextFactory<ApplicationDbContext> factory,
        int projectId,
        string name)
    {
        await using var db = factory.CreateDbContext();

        var character = new Character
        {
            MovieProjectId = projectId,
            Name = name,
            Role = CharacterRole.Protagonist
        };

        db.Characters.Add(character);
        await db.SaveChangesAsync();
        return character;
    }

    public static async Task LinkCharacterAsync(
        IDbContextFactory<ApplicationDbContext> factory,
        int sceneId,
        int characterId)
    {
        await using var db = factory.CreateDbContext();

        db.SceneCharacters.Add(new SceneCharacter { SceneId = sceneId, CharacterId = characterId });
        await db.SaveChangesAsync();
    }

    public static async Task AddPropAsync(
        IDbContextFactory<ApplicationDbContext> factory,
        int sceneId,
        string name,
        int quantity = 1)
    {
        await using var db = factory.CreateDbContext();

        db.SceneProps.Add(new SceneProp
        {
            SceneId = sceneId,
            Name = name,
            Category = PropCategory.Props,
            Quantity = quantity
        });
        await db.SaveChangesAsync();
    }

    /// <summary>Сцены в том порядке, в котором их показывает интерфейс: акт, затем номер.</summary>
    public static async Task<List<Scene>> ReadScenesAsync(
        IDbContextFactory<ApplicationDbContext> factory,
        int projectId)
    {
        await using var db = factory.CreateDbContext();

        return await db.Scenes
            .AsNoTracking()
            .Where(s => s.MovieProjectId == projectId)
            .OrderBy(s => s.Act)
            .ThenBy(s => s.SceneNumber)
            .ToListAsync();
    }

    public static async Task<List<int>> ReadSceneNumbersAsync(
        IDbContextFactory<ApplicationDbContext> factory,
        int projectId)
    {
        var scenes = await ReadScenesAsync(factory, projectId);
        return scenes.Select(s => s.SceneNumber).ToList();
    }
}
