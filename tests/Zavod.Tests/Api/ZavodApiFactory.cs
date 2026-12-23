using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Zavod.Api.Data;
using Zavod.Api.Data.Entities;


namespace Zavod.Tests.Api;

public class ZavodApiFactory : WebApplicationFactory<Program>
{
    private readonly string _dbName = $"ZavodTestDb_{Guid.NewGuid()}";
    private bool _seeded;

    public ZavodApiFactory()
    {
        Environment.SetEnvironmentVariable("JWT_SECRET", "test_secret_key_at_least_32_characters_long_1234567890");
        Environment.SetEnvironmentVariable("JWT_ISSUER", "api-zavod-animal");
        Environment.SetEnvironmentVariable("JWT_AUDIENCE", "zavod-client");
        Environment.SetEnvironmentVariable("JWT_EXPIRES_MINUTES", "60");
        Environment.SetEnvironmentVariable("DB_HOST", "127.127.126.29");
        Environment.SetEnvironmentVariable("DB_PORT", "3306");
        Environment.SetEnvironmentVariable("DB_NAME", "zavod");
        Environment.SetEnvironmentVariable("DB_USER", "root");
        Environment.SetEnvironmentVariable("DB_PASSWORD", "");
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

                builder.ConfigureServices(services =>
        {
            var toRemove = services.Where(d =>
                d.ServiceType == typeof(DbContextOptions<AppDbContext>) ||
                d.ServiceType == typeof(DbContextOptions) ||
                (d.ServiceType.IsGenericType && d.ServiceType.GetGenericArguments().Contains(typeof(AppDbContext)))
            ).ToList();

            foreach (var d in toRemove)
                services.Remove(d);

            services.AddDbContext<AppDbContext>(opt => opt
                .UseInMemoryDatabase(_dbName)
                .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning)));
        });
    }

    public void EnsureSeeded()
    {
        if (_seeded) return;
        _seeded = true;

        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Database.EnsureCreated();

        var hasher = new PasswordHasher<User>();

        var admin = new User { Id = 1, Login = "admin1", Email = "a@mail.ru", FullName = "Иванов И.И.", RoleId = 1, CreatedAt = DateTime.UtcNow };
        admin.PasswordHash = hasher.HashPassword(admin, "password123");

        var emp = new User { Id = 2, Login = "emp1", Email = "e@mail.ru", FullName = "Петров П.П.", RoleId = 2, CreatedAt = DateTime.UtcNow };
        emp.PasswordHash = hasher.HashPassword(emp, "password123");

        var vol = new User { Id = 3, Login = "vol1", Email = "v@mail.ru", FullName = "Сидоров С.С.", RoleId = 3, CreatedAt = DateTime.UtcNow };
        vol.PasswordHash = hasher.HashPassword(vol, "password123");

        var vis = new User { Id = 4, Login = "vis1", Email = "vis@mail.ru", FullName = "Смирнов А.А.", RoleId = 4, CreatedAt = DateTime.UtcNow };
        vis.PasswordHash = hasher.HashPassword(vis, "password123");

        db.Roles.AddRange(
            new Role { Id = 1, RoleName = "админ" },
            new Role { Id = 2, RoleName = "сотрудник" },
            new Role { Id = 3, RoleName = "волонтер" },
            new Role { Id = 4, RoleName = "посетитель" });

        db.Users.AddRange(admin, emp, vol, vis);

        db.Animals.AddRange(
            new Animal { Id = 1, Name = "Шарик", Species = "Собака", AdmissionDate = DateTime.UtcNow.Date, Status = "на лечении" },
            new Animal { Id = 2, Name = "Мурка", Species = "Кошка", AdmissionDate = DateTime.UtcNow.Date, Status = "готов к усыновлению" },
            new Animal { Id = 3, Name = "Барсик", Species = "Кот", AdmissionDate = DateTime.UtcNow.Date, Status = "готов к усыновлению" });

        db.SaveChanges();
    }
}