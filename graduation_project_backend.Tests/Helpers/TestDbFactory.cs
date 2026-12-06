using System.Text.Json;
using graduation_project_backend.Data;
using graduation_project_backend.Models.Community;
using graduation_project_backend.Models.Profile;
using graduation_project_backend.Models.User;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace graduation_project_backend.Tests.Helpers;

internal static class TestDbFactory
{
    public static SqliteTestDatabase CreateRelationalDb()
    {
        var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        connection.CreateFunction<string?, int?>("LEN", value => value?.Length, isDeterministic: true);
        connection.CreateFunction<string?, int>("ISJSON", value =>
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return 0;
            }

            try
            {
                using var _ = JsonDocument.Parse(value);
                return 1;
            }
            catch (JsonException)
            {
                return 0;
            }
        }, isDeterministic: true);

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(connection)
            .Options;

        var dbContext = new ApplicationDbContext(options);
        dbContext.Database.EnsureCreated();
        return new SqliteTestDatabase(connection, dbContext);
    }

    public static ApplicationDbContext CreateDbContext(string? dbName = null)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(dbName ?? $"areatk-test-{Guid.NewGuid():N}")
            .ConfigureWarnings(warnings => warnings.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        var dbContext = new ApplicationDbContext(options);
        dbContext.Database.EnsureCreated();
        return dbContext;
    }

    public static ApplicationUser CreateUser(
        string userName,
        string? displayName = null,
        bool isActive = true,
        bool isDeleted = false,
        Guid? avatarMediaId = null)
    {
        var id = Guid.NewGuid();
        var now = DateTime.UtcNow;

        return new ApplicationUser
        {
            Id = id,
            UserName = userName,
            NormalizedUserName = userName.ToUpperInvariant(),
            Email = $"{userName}@example.com",
            NormalizedEmail = $"{userName}@example.com".ToUpperInvariant(),
            DisplayName = displayName ?? userName,
            AvatarMediaId = avatarMediaId,
            IsActive = isActive,
            IsDeleted = isDeleted,
            DeletedAtUtc = isDeleted ? now : null,
            CreatedAtUtc = now,
            SecurityStamp = Guid.NewGuid().ToString("N"),
            StudyProfile = new UserStudyProfile
            {
                UserId = id,
                JoinedAtUtc = now
            },
            CommunityProfile = new UserCommunityProfile
            {
                UserId = id,
                JoinedAtUtc = now
            }
        };
    }

    public static Community CreateCommunity(
        string nameEn,
        bool isGeneral = false,
        bool isActive = true)
    {
        return new Community
        {
            Id = Guid.NewGuid(),
            NameAr = nameEn,
            NameEn = nameEn,
            DescriptionAr = $"{nameEn} description",
            DescriptionEn = $"{nameEn} description",
            Color = "#123456",
            IsGeneral = isGeneral,
            IsActive = isActive,
            CreatedAtUtc = DateTime.UtcNow
        };
    }

    public static Branch CreateBranch(
        Guid communityId,
        string nameEn,
        bool isActive = true)
    {
        return new Branch
        {
            Id = Guid.NewGuid(),
            CommunityId = communityId,
            NameAr = nameEn,
            NameEn = nameEn,
            DescriptionAr = $"{nameEn} description",
            DescriptionEn = $"{nameEn} description",
            TagsJson = "[\"tag1\"]",
            IsSystemDefined = true,
            IsActive = isActive,
            CreatedAtUtc = DateTime.UtcNow
        };
    }
}

internal sealed class SqliteTestDatabase : IAsyncDisposable
{
    public SqliteConnection Connection { get; }
    public ApplicationDbContext Context { get; }

    public SqliteTestDatabase(SqliteConnection connection, ApplicationDbContext context)
    {
        Connection = connection;
        Context = context;
    }

    public async ValueTask DisposeAsync()
    {
        await Context.DisposeAsync();
        await Connection.DisposeAsync();
    }
}
