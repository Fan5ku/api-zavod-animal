using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Zavod.Api.Contracts;
using Zavod.Api.Data;
using Zavod.Api.Data.Entities;
using Zavod.Api.Services;
using Xunit;

namespace Zavod.Tests.Unit;

public class ServiceUnitTests
{
    private static AppDbContext CreateDb(string name)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(name)
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        return new AppDbContext(options);
    }

    private static async Task SeedBaseAsync(AppDbContext db)
    {
        db.Roles.AddRange(
            new Role { Id = 1, RoleName = "админ" },
            new Role { Id = 2, RoleName = "сотрудник" },
            new Role { Id = 3, RoleName = "волонтер" },
            new Role { Id = 4, RoleName = "посетитель" });

        db.Users.AddRange(
            new User { Id = 1, Login = "admin1", Email = "a@mail.ru", FullName = "Админ", RoleId = 1, PasswordHash = "x", CreatedAt = DateTime.UtcNow },
            new User { Id = 2, Login = "emp1", Email = "e@mail.ru", FullName = "Сотрудник", RoleId = 2, PasswordHash = "x", CreatedAt = DateTime.UtcNow },
            new User { Id = 3, Login = "vol1", Email = "v@mail.ru", FullName = "Волонтер 1", RoleId = 3, PasswordHash = "x", CreatedAt = DateTime.UtcNow },
            new User { Id = 4, Login = "vis1", Email = "vis@mail.ru", FullName = "Посетитель 1", RoleId = 4, PasswordHash = "x", CreatedAt = DateTime.UtcNow },
            new User { Id = 7, Login = "vol2", Email = "v2@mail.ru", FullName = "Волонтер 2", RoleId = 3, PasswordHash = "x", CreatedAt = DateTime.UtcNow });

        db.Animals.AddRange(
            new Animal { Id = 1, Name = "Шарик", Species = "Собака", AdmissionDate = DateTime.UtcNow.Date, Status = "на лечении" },
            new Animal { Id = 2, Name = "Мурка", Species = "Кошка", AdmissionDate = DateTime.UtcNow.Date, Status = "готов к усыновлению" },
            new Animal { Id = 3, Name = "Барсик", Species = "Кот", AdmissionDate = DateTime.UtcNow.Date, Status = "готов к усыновлению" });

        await db.SaveChangesAsync();
    }

    // T-01
    [Fact]
    public async Task T01_CreateAdoption_AnimalNotReady_ReturnsConflict()
    {
        // Arrange
        await using var db = CreateDb(nameof(T01_CreateAdoption_AnimalNotReady_ReturnsConflict));
        await SeedBaseAsync(db);
        var service = new AdoptionService(db);
        var current = new CurrentUser(4, "vis1", "Visitor");
        var req = new AdoptionApplicationCreateRequest { AnimalId = 1, Comment = "Хочу" };

        // Act
        var result = await service.CreateAsync(req, current, CancellationToken.None);

        // Assert
        Assert.Equal(ServiceStatus.Conflict, result.Status);
    }

    // T-02
    [Fact]
    public async Task T02_CreateAdoption_DuplicateActive_ReturnsConflict()
    {
        // Arrange
        await using var db = CreateDb(nameof(T02_CreateAdoption_DuplicateActive_ReturnsConflict));
        await SeedBaseAsync(db);
        db.AdoptionApplications.Add(new AdoptionApplication
        {
            Id = 1,
            Status = "на рассмотрении",
            ApplicationDate = DateTime.UtcNow.Date,
            AnimalId = 2,
            VisitorId = 4
        });
        await db.SaveChangesAsync();

        var service = new AdoptionService(db);
        var current = new CurrentUser(4, "vis1", "Visitor");
        var req = new AdoptionApplicationCreateRequest { AnimalId = 2, Comment = "Ещё раз" };

        // Act
        var result = await service.CreateAsync(req, current, CancellationToken.None);

        // Assert
        Assert.Equal(ServiceStatus.Conflict, result.Status);
    }

    // T-03
    [Fact]
    public async Task T03_CreateAdoption_VisitorCannotSpoofVisitorId()
    {
        // Arrange
        await using var db = CreateDb(nameof(T03_CreateAdoption_VisitorCannotSpoofVisitorId));
        await SeedBaseAsync(db);
        var service = new AdoptionService(db);
        var current = new CurrentUser(4, "vis1", "Visitor");
        var req = new AdoptionApplicationCreateRequest { AnimalId = 2, Comment = "Хочу", VisitorId = 999 };

        // Act
        var result = await service.CreateAsync(req, current, CancellationToken.None);

        // Assert
        Assert.Equal(ServiceStatus.Created, result.Status);
        Assert.NotNull(result.Data);
        Assert.Equal(4, result.Data!.VisitorId);
    }

    // T-04
    [Fact]
    public async Task T04_ScheduleMeeting_PastDate_ReturnsBadRequest()
    {
        // Arrange
        await using var db = CreateDb(nameof(T04_ScheduleMeeting_PastDate_ReturnsBadRequest));
        await SeedBaseAsync(db);
        db.AdoptionApplications.Add(new AdoptionApplication
        {
            Id = 1,
            Status = "на рассмотрении",
            ApplicationDate = DateTime.UtcNow.Date,
            AnimalId = 2,
            VisitorId = 4
        });
        await db.SaveChangesAsync();

        var service = new AdoptionService(db);
        var req = new ScheduleMeetingRequest { MeetingDate = new DateOnly(2020, 1, 1) };

        // Act
        var result = await service.ScheduleMeetingAsync(1, req, CancellationToken.None);

        // Assert
        Assert.Equal(ServiceStatus.BadRequest, result.Status);
    }

    // T-05
    [Fact]
    public async Task T05_Approve_AdoptsAnimalAndRejectsOtherApplications()
    {
        // Arrange
        await using var db = CreateDb(nameof(T05_Approve_AdoptsAnimalAndRejectsOtherApplications));
        await SeedBaseAsync(db);
        db.AdoptionApplications.AddRange(
            new AdoptionApplication { Id = 1, Status = "на рассмотрении", ApplicationDate = DateTime.UtcNow.Date, AnimalId = 2, VisitorId = 4 },
            new AdoptionApplication { Id = 2, Status = "на рассмотрении", ApplicationDate = DateTime.UtcNow.Date, AnimalId = 2, VisitorId = 1 });
        await db.SaveChangesAsync();

        var service = new AdoptionService(db);
        var current = new CurrentUser(2, "emp1", "Employee");
        var req = new ApproveApplicationRequest { ContractNumber = "D-100", ContractDate = DateOnly.FromDateTime(DateTime.UtcNow) };

        // Act
        var result = await service.ApproveAsync(1, req, current, CancellationToken.None);

        // Assert
        Assert.Equal(ServiceStatus.Ok, result.Status);
        var animal = await db.Animals.FindAsync(2);
        Assert.Equal("усыновлен", animal!.Status);
        var second = await db.AdoptionApplications.FindAsync(2);
        Assert.Equal("отказано", second!.Status);
    }

    // T-06
    [Fact]
    public async Task T06_Approve_DuplicateContractNumber_ReturnsConflict()
    {
        // Arrange
        await using var db = CreateDb(nameof(T06_Approve_DuplicateContractNumber_ReturnsConflict));
        await SeedBaseAsync(db);
        db.AdoptionApplications.AddRange(
            new AdoptionApplication { Id = 1, Status = "на рассмотрении", ApplicationDate = DateTime.UtcNow.Date, AnimalId = 2, VisitorId = 4, ContractNumber = "D-100" },
            new AdoptionApplication { Id = 2, Status = "на рассмотрении", ApplicationDate = DateTime.UtcNow.Date, AnimalId = 3, VisitorId = 4 });
        await db.SaveChangesAsync();

        var service = new AdoptionService(db);
        var current = new CurrentUser(2, "emp1", "Employee");
        var req = new ApproveApplicationRequest { ContractNumber = "D-100", ContractDate = DateOnly.FromDateTime(DateTime.UtcNow) };

        // Act
        var result = await service.ApproveAsync(2, req, current, CancellationToken.None);

        // Assert
        Assert.Equal(ServiceStatus.Conflict, result.Status);
    }

    // T-07
    [Fact]
    public async Task T07_CreateAnimal_InvalidStatus_ReturnsBadRequest()
    {
        // Arrange
        await using var db = CreateDb(nameof(T07_CreateAnimal_InvalidStatus_ReturnsBadRequest));
        var service = new AnimalService(db);
        var req = new AnimalRequest
        {
            Name = "Тест",
            Species = "Кошка",
            AdmissionDate = DateOnly.FromDateTime(DateTime.UtcNow),
            Status = "неизвестно"
        };

        // Act
        var result = await service.CreateAsync(req, CancellationToken.None);

        // Assert
        Assert.Equal(ServiceStatus.BadRequest, result.Status);
    }

    // T-08
    [Fact]
    public async Task T08_DeleteAnimal_HasRelatedRecords_ReturnsConflict()
    {
        // Arrange
        await using var db = CreateDb(nameof(T08_DeleteAnimal_HasRelatedRecords_ReturnsConflict));
        await SeedBaseAsync(db);
        db.AdoptionApplications.Add(new AdoptionApplication
        {
            Id = 1,
            Status = "на рассмотрении",
            ApplicationDate = DateTime.UtcNow.Date,
            AnimalId = 2,
            VisitorId = 4
        });
        await db.SaveChangesAsync();

        var service = new AnimalService(db);

        // Act
        var result = await service.DeleteAsync(2, CancellationToken.None);

        // Assert
        Assert.Equal(ServiceStatus.Conflict, result.Status);
    }

    // T-09
    [Fact]
    public async Task T09_CreateCareRecord_VolunteerIdTakenFromJwt()
    {
        // Arrange
        await using var db = CreateDb(nameof(T09_CreateCareRecord_VolunteerIdTakenFromJwt));
        await SeedBaseAsync(db);
        var service = new CareRecordService(db);
        var current = new CurrentUser(3, "vol1", "Volunteer");
        var req = new CareRecordRequest
        {
            CareDate = DateOnly.FromDateTime(DateTime.UtcNow),
            CareType = "выгул",
            AnimalId = 2,
            VolonterId = 999
        };

        // Act
        var result = await service.CreateAsync(req, current, CancellationToken.None);

        // Assert
        Assert.Equal(ServiceStatus.Created, result.Status);
        Assert.Equal(3, result.Data!.VolonterId);
    }

    // T-10
    [Fact]
    public async Task T10_UpdateCareRecord_VolunteerForeignRecord_ReturnsForbidden()
    {
        // Arrange
        await using var db = CreateDb(nameof(T10_UpdateCareRecord_VolunteerForeignRecord_ReturnsForbidden));
        await SeedBaseAsync(db);
        db.CareRecords.Add(new CareRecord
        {
            Id = 1,
            CareDate = DateTime.UtcNow.Date,
            CareType = "кормление",
            AnimalId = 2,
            VolonterId = 3
        });
        await db.SaveChangesAsync();

        var service = new CareRecordService(db);
        var current = new CurrentUser(7, "vol2", "Volunteer");
        var req = new CareRecordRequest
        {
            CareDate = DateOnly.FromDateTime(DateTime.UtcNow),
            CareType = "выгул",
            AnimalId = 2,
            VolonterId = 7
        };

        // Act
        var result = await service.UpdateAsync(1, req, current, CancellationToken.None);

        // Assert
        Assert.Equal(ServiceStatus.Forbidden, result.Status);
    }
}