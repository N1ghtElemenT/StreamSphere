using StreamSphere.Application.Abstractions.Persistence;
using StreamSphere.Domain.Channels;
using StreamSphere.Domain.Comments;
using StreamSphere.Domain.Playlists;
using StreamSphere.Domain.Subscriptions;
using StreamSphere.Domain.Users;
using StreamSphere.Domain.Videos;

namespace StreamSphere.Infrastructure.Persistence;

// ============================================================================
// Точка доступа к БД (EF Core). Одна сессия = один HTTP-запрос (Scoped):
// контекст отслеживает изменения и при SaveChangesAsync отправляет SQL.
// Реализует IUnitOfWork, поэтому Application не знает про DbContext.
//
// КТО ЧТО ДЕЛАЕТ (см. docs/persistence-and-ef-core.md):
//   Application  -> IUnitOfWork.SaveChangesAsync(ct)     «сохрани всё разом»
//   AppDbContext -> DbContext.SaveChangesAsync            «одна транзакция SQL»
//   Repository   -> db.Videos.AddAsync / SingleOrDefault  «какие строки затронуты»
//
// МАКЕТ: пакет EF Core не устанавливается, поэтому класс пока не наследует
// DbContext. При подключении EF Core (пакеты — только в Infrastructure!)
// класс станет:
//
//   public sealed class AppDbContext(DbContextOptions<AppDbContext> options)
//       : DbContext(options), IUnitOfWork
//   {
//       public DbSet<Video> Videos => Set<Video>();
//       public DbSet<Channel> Channels => Set<Channel>();
//       public DbSet<User> Users => Set<User>();
//       public DbSet<Comment> Comments => Set<Comment>();
//       public DbSet<Playlist> Playlists => Set<Playlist>();
//       public DbSet<Subscription> Subscriptions => Set<Subscription>();
//
//       protected override void OnModelCreating(ModelBuilder modelBuilder)
//       {
//           base.OnModelCreating(modelBuilder);
//           // Подключает ВСЕ IEntityTypeConfiguration<T> из этой сборки
//           // (файлы в Configurations/) — конфигурации не нужно перечислять руками.
//           modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
//       }
//
//       public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
//       {
//           // Точка расширения: здесь собираются доменные события сущностей
//           // (VideoPublished и др.) и применяются аудит-поля (UpdatedAtUtc).
//           return base.SaveChangesAsync(cancellationToken);
//       }
//   }
//
// Регистрация в DI (Infrastructure/DependencyInjection.cs):
//   services.AddDbContext<AppDbContext>(o => o.UseNpgsql(configuration.GetConnectionString("Main")));
// ============================================================================
public sealed class AppDbContext : IUnitOfWork
{
    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        // МАКЕТ: после подключения EF Core делегируется в DbContext.SaveChangesAsync.
        // Именно здесь отслеживаемые сущности превращаются в INSERT/UPDATE/DELETE,
        // а несколько изменений фиксируются ОДНОЙ транзакцией.
        throw new NotImplementedException(
            "SaveChangesAsync заработает после подключения EF Core (см. DependencyInjection.AddInfrastructure).");
    }
}
