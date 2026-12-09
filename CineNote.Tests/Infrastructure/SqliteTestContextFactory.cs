using CineNote.Data;
using CineNote.Models;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace CineNote.Tests.Infrastructure;

/// <summary>
/// Тестовая фабрика контекстов: вместо SQL Server тесты работают с SQLite в памяти.
/// Сервисы приложения принимают <see cref="IDbContextFactory{TContext}"/>,
/// поэтому подмена провайдера не требует изменений в самом приложении.
/// </summary>
public sealed class SqliteTestContextFactory : IDbContextFactory<ApplicationDbContext>, IDisposable
{
    private readonly SqliteConnection _keepAlive;
    private readonly DbContextOptions<ApplicationDbContext> _options;

    public SqliteTestContextFactory()
    {
        // Имя уникально для каждого экземпляра, поэтому тесты не видят данные друг друга.
        string databaseName = $"cinenote_test_{Guid.NewGuid():N}";
        string connectionString =
            $"Data Source={databaseName};Mode=Memory;Cache=Shared;Pooling=False;Foreign Keys=True";

        // Дежурное соединение держит базу в памяти, пока идёт тест.
        _keepAlive = new SqliteConnection(connectionString);
        _keepAlive.Open();

        _options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(connectionString)
            .Options;

        // Схема строится из модели EF (миграции SQL Server в тестах не применяются).
        using var context = new SqliteTestDbContext(_options);
        context.Database.EnsureCreated();
    }

    public ApplicationDbContext CreateDbContext() => new SqliteTestDbContext(_options);

    public Task<ApplicationDbContext> CreateDbContextAsync(CancellationToken cancellationToken = default)
        => Task.FromResult(CreateDbContext());

    public void Dispose()
    {
        _keepAlive.Dispose();
    }

    /// <summary>
    /// Контекст для тестов: единственное отличие от рабочего — сброшенный тип
    /// колонки <c>synopsis</c>. В модели он объявлен как <c>nvarchar(max)</c>
    /// (тип SQL Server), а SQLite такого объявления не принимает.
    /// </summary>
    private sealed class SqliteTestDbContext : ApplicationDbContext
    {
        public SqliteTestDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<MovieProject>()
                .Property(p => p.Synopsis)
                .HasColumnType(null);
        }
    }
}
