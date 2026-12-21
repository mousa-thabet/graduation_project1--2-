using System.Text.Json;
using graduation_project_backend.Data;
using graduation_project_backend.Services.Interfaces;
using graduation_project_backend.Services.Media;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace graduation_project_backend.Tests.Helpers;

public sealed class TestWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _connection;

    public TestWebApplicationFactory()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        _connection.CreateFunction<string?, int?>("LEN", value => value?.Length, isDeterministic: true);
        _connection.CreateFunction<string?, int>("ISJSON", value =>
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
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:DefaultConnection", "Server=(localdb)\\mssqllocaldb;Database=AreaTkTestUnused;Trusted_Connection=True;");
        builder.UseSetting("Jwt:Key", "integration-test-signing-key-at-least-32-bytes-long!");
        builder.UseSetting("Jwt:Issuer", "AreaTk.Tests");
        builder.UseSetting("Jwt:Audience", "AreaTk.Tests.Clients");
        builder.UseSetting("Identity:SeedRoles", "false");

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IDbContextOptionsConfiguration<ApplicationDbContext>>();
            services.RemoveAll<DbContextOptions<ApplicationDbContext>>();
            services.RemoveAll<DbContextOptions>();
            services.RemoveAll<IMediaStorage>();
            services.RemoveAll<IContentModerationService>();

            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlite(_connection));
            services.AddSingleton<IMediaStorage, FakeMediaStorage>();
            services.AddSingleton<IContentModerationService, FakeContentModerationService>();

            using var provider = services.BuildServiceProvider();
            using var scope = provider.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            db.Database.EnsureCreated();
        });
    }

    public async Task SeedAsync(Func<ApplicationDbContext, Task> seeder)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await seeder(db);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _connection.Dispose();
        }
    }
}
