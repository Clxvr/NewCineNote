using Microsoft.EntityFrameworkCore;
using CineNote.Models;

namespace CineNote.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<MovieProject> MovieProjects { get; set; }
        public DbSet<Character> Characters { get; set; }
        public DbSet<Scene> Scenes { get; set; }
        public DbSet<User> Users { get; set; }
        public DbSet<ProjectShare> ProjectShares { get; set; }
        public DbSet<ProjectInvitation> ProjectInvitations { get; set; }
        public DbSet<SceneCharacter> SceneCharacters { get; set; }
        public DbSet<SceneProp> SceneProps { get; set; }
        public DbSet<CharacterArcStep> CharacterArcSteps { get; set; }
        public DbSet<ContactFeedback> ContactFeedbacks { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<User>().ToTable("users");
            modelBuilder.Entity<MovieProject>().ToTable("movie_projects");
            modelBuilder.Entity<Character>().ToTable("characters");
            modelBuilder.Entity<Scene>().ToTable("scenes");
            modelBuilder.Entity<SceneCharacter>().ToTable("scene_characters");
            modelBuilder.Entity<SceneProp>().ToTable("scene_props");
            modelBuilder.Entity<CharacterArcStep>().ToTable("character_arc_steps");
            modelBuilder.Entity<ProjectShare>().ToTable("project_shares");
            modelBuilder.Entity<ProjectInvitation>().ToTable("project_invitations");
            modelBuilder.Entity<ContactFeedback>().ToTable("contact_feedbacks");

            modelBuilder.Entity<ProjectShare>()
                .HasOne(ps => ps.SharedWithUser)
                .WithMany(u => u.ProjectShares)
                .HasForeignKey(ps => ps.SharedWithUserId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ProjectInvitation>()
                .HasOne(pi => pi.MovieProject)
                .WithMany()
                .HasForeignKey(pi => pi.MovieProjectId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<ProjectInvitation>()
                .HasOne(pi => pi.InvitedUser)
                .WithMany()
                .HasForeignKey(pi => pi.InvitedUserId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ProjectInvitation>()
                .HasOne(pi => pi.InvitedByUser)
                .WithMany()
                .HasForeignKey(pi => pi.InvitedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<SceneCharacter>()
                .HasOne(sc => sc.Scene)
                .WithMany(s => s.SceneCharacters)
                .HasForeignKey(sc => sc.SceneId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<SceneCharacter>()
                .HasOne(sc => sc.Character)
                .WithMany(c => c.SceneCharacters)
                .HasForeignKey(sc => sc.CharacterId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<SceneProp>()
                .HasOne(sp => sp.Scene)
                .WithMany(s => s.SceneProps)
                .HasForeignKey(sp => sp.SceneId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<CharacterArcStep>()
                .HasOne(a => a.Character)
                .WithMany(c => c.ArcSteps)
                .HasForeignKey(a => a.CharacterId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<CharacterArcStep>()
                .HasOne(a => a.Scene)
                .WithMany()
                .HasForeignKey(a => a.SceneId)
                .OnDelete(DeleteBehavior.NoAction);
        }
    }
}
