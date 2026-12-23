using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Zavod.Api.Contracts;
using Zavod.Api.Contracts.Auth;
using Xunit;

namespace Zavod.Tests.Api;

public class ApiIntegrationTests : IClassFixture<ZavodApiFactory>
{
    private readonly ZavodApiFactory _factory;

    public ApiIntegrationTests(ZavodApiFactory factory)
    {
        _factory = factory;
        _factory.EnsureSeeded();
    }

    private static async Task<string> GetTokenAsync(HttpClient client, string login, string password)
    {
        var resp = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest { Login = login, Password = password });
        resp.EnsureSuccessStatusCode();
        var dto = await resp.Content.ReadFromJsonAsync<LoginResponse>();
        return dto!.Token;
    }

    private static HttpRequestMessage CreateRequest(HttpMethod method, string url, string? token = null, object? body = null)
    {
        var req = new HttpRequestMessage(method, url);
        if (!string.IsNullOrEmpty(token))
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        if (body is not null)
            req.Content = JsonContent.Create(body);

        return req;
    }

    // T-11
    [Fact]
    public async Task T11_Login_ValidCredentials_Returns200AndToken()
    {
        var client = _factory.CreateClient();
        var resp = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest { Login = "admin1", Password = "password123" });

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var dto = await resp.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(dto);
        Assert.False(string.IsNullOrWhiteSpace(dto!.Token));
        Assert.Equal("Admin", dto.User.Role);
    }

    // T-12
    [Fact]
    public async Task T12_Login_WrongPassword_Returns401()
    {
        var client = _factory.CreateClient();
        var resp = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest { Login = "admin1", Password = "wrong" });
        Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
    }

    // T-13
    [Fact]
    public async Task T13_GetAnimals_WithoutToken_Returns401()
    {
        var client = _factory.CreateClient();
        var resp = await client.GetAsync("/api/animals");
        Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
    }

    // T-14
    [Fact]
    public async Task T14_CreateAnimal_AsVisitor_Returns403()
    {
        var client = _factory.CreateClient();
        var token = await GetTokenAsync(client, "vis1", "password123");

        var req = CreateRequest(HttpMethod.Post, "/api/animals", token, new AnimalRequest
        {
            Name = "Тест",
            Species = "Кошка",
            AdmissionDate = DateOnly.FromDateTime(DateTime.UtcNow),
            Status = "готов к усыновлению"
        });

        var resp = await client.SendAsync(req);
        Assert.Equal(HttpStatusCode.Forbidden, resp.StatusCode);
    }

    // T-15
    [Fact]
    public async Task T15_CreateAnimal_AsAdmin_Returns201()
    {
        var client = _factory.CreateClient();
        var token = await GetTokenAsync(client, "admin1", "password123");

        var req = CreateRequest(HttpMethod.Post, "/api/animals", token, new AnimalRequest
        {
            Name = "Рыжик",
            Species = "Кошка",
            AdmissionDate = DateOnly.FromDateTime(DateTime.UtcNow),
            Status = "готов к усыновлению"
        });

        var resp = await client.SendAsync(req);
        Assert.Equal(HttpStatusCode.Created, resp.StatusCode);

        var created = await resp.Content.ReadFromJsonAsync<AnimalResponse>();
        Assert.NotNull(created);
        Assert.True(created!.Id > 0);
    }

    // T-16
    [Fact]
    public async Task T16_CreateAnimal_InvalidPayload_Returns400()
    {
        var client = _factory.CreateClient();
        var token = await GetTokenAsync(client, "admin1", "password123");

        var req = CreateRequest(HttpMethod.Post, "/api/animals", token, new AnimalRequest
        {
            Name = "A",
            Species = "Кошка",
            AdmissionDate = DateOnly.FromDateTime(DateTime.UtcNow),
            Status = "неизвестно"
        });

        var resp = await client.SendAsync(req);
        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
    }

    // T-17
    [Fact]
    public async Task T17_GetAnimalById_NotExists_Returns404()
    {
        var client = _factory.CreateClient();
        var token = await GetTokenAsync(client, "admin1", "password123");

        var req = CreateRequest(HttpMethod.Get, "/api/animals/9999", token);
        var resp = await client.SendAsync(req);
        Assert.Equal(HttpStatusCode.NotFound, resp.StatusCode);
    }

    // T-18
    [Fact]
    public async Task T18_CreateAdoptionAsVisitor_SpoofedVisitorIdIgnored()
    {
        var client = _factory.CreateClient();
        var token = await GetTokenAsync(client, "vis1", "password123");

        var req = CreateRequest(HttpMethod.Post, "/api/adoption-applications", token, new AdoptionApplicationCreateRequest
        {
            AnimalId = 3,
            Comment = "Хочу забрать",
            VisitorId = 999
        });

        var resp = await client.SendAsync(req);
        Assert.Equal(HttpStatusCode.Created, resp.StatusCode);

        var created = await resp.Content.ReadFromJsonAsync<AdoptionApplicationResponse>();
        Assert.NotNull(created);
        Assert.Equal(4, created!.VisitorId);
    }

    // T-19
    [Fact]
    public async Task T19_AnimalsBySpeciesStatus_AsAdmin_Returns200AndGroupedData()
    {
        var client = _factory.CreateClient();
        var token = await GetTokenAsync(client, "admin1", "password123");

        var req = CreateRequest(HttpMethod.Get, "/api/reports/animals-by-species-status", token);
        var resp = await client.SendAsync(req);

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);

        var json = await resp.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(json);
        Assert.Equal(JsonValueKind.Array, doc.RootElement.ValueKind);
    }
}