using CineNote.Data;
using CineNote.Models;
using Microsoft.EntityFrameworkCore;

namespace CineNote.Services
{
    public partial class SceneService
    {
        private readonly IDbContextFactory<ApplicationDbContext> _contextFactory;

        public SceneService(IDbContextFactory<ApplicationDbContext> contextFactory)
        {
            _contextFactory = contextFactory;
        }

        public async Task<Scene> CreateSceneAsync(Scene scene)
        {
            using var context = await _contextFactory.CreateDbContextAsync();

            int maxOrderNumber = await context.Scenes
                .Where(s => s.MovieProjectId == scene.MovieProjectId)
                .Select(s => (int?)s.SceneNumber)
                .MaxAsync() ?? 0;

            scene.SceneNumber = maxOrderNumber + 1;
            context.Scenes.Add(scene);
            await context.SaveChangesAsync();
            await RenumberScenesAsync(scene.MovieProjectId);
            return scene;
        }

        public async Task<List<Scene>> GetScenesByProjectIdAsync(int projectId)
        {
            using var context = await _contextFactory.CreateDbContextAsync();

            return await context.Scenes
                .AsNoTracking()
                .Include(s => s.SceneCharacters).ThenInclude(sc => sc.Character)
                .Include(s => s.SceneProps)
                .Where(s => s.MovieProjectId == projectId)
                .OrderBy(s => s.Act)
                .ThenBy(s => s.SceneNumber)
                .ToListAsync();
        }

        public async Task UpdateSceneAsync(Scene scene)
        {
            using var context = await _contextFactory.CreateDbContextAsync();
            context.Scenes.Update(scene);
            await context.SaveChangesAsync();
            await RenumberScenesAsync(scene.MovieProjectId);
        }

        public async Task DeleteSceneAsync(int id)
        {
            using var context = await _contextFactory.CreateDbContextAsync();

            var scene = await context.Scenes
                .Include(s => s.SceneCharacters)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (scene != null)
            {
                int projectId = scene.MovieProjectId;

                var arcRefs = await context.CharacterArcSteps
                    .Where(a => a.SceneId == id)
                    .ToListAsync();

                foreach (var arcRef in arcRefs)
                {
                    arcRef.SceneId = null;
                }

                if (scene.SceneCharacters.Any())
                {
                    context.SceneCharacters.RemoveRange(scene.SceneCharacters);
                }

                context.Scenes.Remove(scene);
                await context.SaveChangesAsync();

                await RenumberScenesAsync(projectId);
            }
        }

        public async Task<bool> UpdateSceneStatusAsync(int sceneId, SceneStatus newStatus)
        {
            using var context = await _contextFactory.CreateDbContextAsync();
            var scene = await context.Scenes.FindAsync(sceneId);
            if (scene == null) return false;

            scene.Status = newStatus;
            await context.SaveChangesAsync();
            return true;
        }

        public async Task<Scene?> GetSceneByIdAsync(int sceneId)
        {
            using var context = await _contextFactory.CreateDbContextAsync();
            return await context.Scenes
                .AsNoTracking()
                .Include(s => s.SceneCharacters).ThenInclude(sc => sc.Character)
                .Include(s => s.SceneProps)
                .FirstOrDefaultAsync(s => s.Id == sceneId);
        }

        public async Task UpdateSceneCharactersAsync(int sceneId, List<int> selectedCharacterIds)
        {
            using var context = await _contextFactory.CreateDbContextAsync();

            var existingLinks = context.SceneCharacters.Where(sc => sc.SceneId == sceneId);
            context.SceneCharacters.RemoveRange(existingLinks);

            foreach (var charId in selectedCharacterIds)
            {
                context.SceneCharacters.Add(new SceneCharacter
                {
                    SceneId = sceneId,
                    CharacterId = charId
                });
            }

            await context.SaveChangesAsync();
        }

        public async Task UpdateScenePropsAsync(int sceneId, List<SceneProp> props)
        {
            using var context = await _contextFactory.CreateDbContextAsync();

            var existingProps = context.SceneProps.Where(sp => sp.SceneId == sceneId);
            context.SceneProps.RemoveRange(existingProps);

            foreach (var prop in props.Where(p => !string.IsNullOrWhiteSpace(p.Name)))
            {
                context.SceneProps.Add(new SceneProp
                {
                    SceneId = sceneId,
                    Name = prop.Name.Trim(),
                    Category = prop.Category,
                    Quantity = prop.Quantity < 1 ? 1 : prop.Quantity,
                    Notes = prop.Notes?.Trim() ?? string.Empty
                });
            }

            await context.SaveChangesAsync();
        }

        public async Task SaveSceneWithCharactersAsync(Scene scene, List<int> selectedCharacterIds)
        {
            await SaveSceneFullAsync(scene, selectedCharacterIds, new List<SceneProp>());
        }

        public async Task SaveSceneFullAsync(Scene scene, List<int> selectedCharacterIds, List<SceneProp> props)
        {
            using var context = await _contextFactory.CreateDbContextAsync();

            if (scene.Id == 0)
            {
                int maxOrderNumber = await context.Scenes
                    .Where(s => s.MovieProjectId == scene.MovieProjectId)
                    .Select(s => (int?)s.SceneNumber)
                    .MaxAsync() ?? 0;

                scene.SceneNumber = maxOrderNumber + 1;
                scene.SceneCharacters = new List<SceneCharacter>();
                scene.SceneProps = new List<SceneProp>();
                context.Scenes.Add(scene);
                await context.SaveChangesAsync();
            }
            else
            {
                scene.SceneCharacters = new List<SceneCharacter>();
                scene.SceneProps = new List<SceneProp>();
                context.Scenes.Update(scene);

                var existingLinks = context.SceneCharacters.Where(sc => sc.SceneId == scene.Id);
                context.SceneCharacters.RemoveRange(existingLinks);

                var existingProps = context.SceneProps.Where(sp => sp.SceneId == scene.Id);
                context.SceneProps.RemoveRange(existingProps);
            }

            foreach (var charId in selectedCharacterIds)
            {
                context.SceneCharacters.Add(new SceneCharacter
                {
                    SceneId = scene.Id,
                    CharacterId = charId
                });
            }

            foreach (var prop in props.Where(p => !string.IsNullOrWhiteSpace(p.Name)))
            {
                context.SceneProps.Add(new SceneProp
                {
                    SceneId = scene.Id,
                    Name = prop.Name.Trim(),
                    Category = prop.Category,
                    Quantity = prop.Quantity < 1 ? 1 : prop.Quantity,
                    Notes = prop.Notes?.Trim() ?? string.Empty
                });
            }

            await context.SaveChangesAsync();
            await RenumberScenesAsync(scene.MovieProjectId);
        }
    }
}
