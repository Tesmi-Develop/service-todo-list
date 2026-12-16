using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Npgsql;
using Xunit.Abstractions;

namespace service_TODO_list.Tests.ApiContractTests;

[Collection(nameof(IntegrationTestCollection))]
public sealed class UsersEndpointTests(
    IntegrationTestFixture fixture,
    ITestOutputHelper output) : IAsyncLifetime
{
    private sealed record CreateUserPayload(
        [property: JsonPropertyName("username")] string Username,
        [property: JsonPropertyName("email")] string Email);

    private sealed record CreateUserResponse(HttpResponseMessage Response, string Body) : IDisposable
    {
        public void Dispose() => Response.Dispose();
    }

    private sealed record DbUserRow(
        long Id,
        string Username,
        string Email,
        DateTimeOffset CreatedAt);

    public Task InitializeAsync() => fixture.ResetDatabaseAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    private async Task<CreateUserResponse> SendCreateUserRequest(HttpClient client, CreateUserPayload payload)
    {
        var requestJson = JsonSerializer.Serialize(payload);
        using var createRequest = new HttpRequestMessage(HttpMethod.Post, "/users");
        createRequest.Content = new StringContent(requestJson, Encoding.UTF8, "application/json");

        var response = await client.SendAsync(createRequest);
        var createBody = await response.Content.ReadAsStringAsync();
        output.WriteLine(IntegrationTestFixture.FormatExchange(createRequest, requestJson, response, createBody));

        return new CreateUserResponse(response, createBody);
    }

    private async Task<DbUserRow?> GetUserFromDbAsync(long id, CancellationToken cancellationToken = default)
    {
        await using var connection = await fixture.CreateConnectionAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            """
            SELECT "Id", "Username", "Email", "CreatedAt"
            FROM "Users"
            WHERE "Id" = @id;
            """,
            connection);
        command.Parameters.AddWithValue("id", id);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return new DbUserRow(
            Id: reader.GetInt64(0),
            Username: reader.GetString(1),
            Email: reader.GetString(2),
            CreatedAt: reader.GetFieldValue<DateTimeOffset>(3));
    }

    private async Task<long> CountUsersInDbAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await fixture.CreateConnectionAsync(cancellationToken);
        await using var command = new NpgsqlCommand("""SELECT COUNT(*) FROM "Users";""", connection);
        var count = await command.ExecuteScalarAsync(cancellationToken);
        return count is long value ? value : Convert.ToInt64(count);
    }

    [Fact]
    public async Task CreateUser_ReturnsCreatedPAndCanBeFetchedById()
    {
        using var client = fixture.Factory.CreateClient();

        var payload = new CreateUserPayload(
            Username: "ivan_ivanov",
            Email: "ivan@example.ru");

        using var result = await SendCreateUserRequest(client, payload);
        Assert.Equal(HttpStatusCode.Created, result.Response.StatusCode);

        using var createdJson = JsonDocument.Parse(result.Body);
        var root = createdJson.RootElement;
        var userId = root.GetProperty("id").GetInt64();

        Assert.Equal(1, userId);
        Assert.Equal(payload.Username, root.GetProperty("username").GetString());
        Assert.Equal(payload.Email, root.GetProperty("email").GetString());
        Assert.True(root.TryGetProperty("createdAt", out _));

        var dbUser = await GetUserFromDbAsync(userId);
        Assert.NotNull(dbUser);
        Assert.Equal(userId, dbUser.Id);
        Assert.Equal(payload.Username, dbUser.Username);
        Assert.Equal(payload.Email, dbUser.Email);

        using var getRequest = new HttpRequestMessage(HttpMethod.Get, $"/users/{userId}");
        using var getResponse = await client.SendAsync(getRequest);
        var getBody = await getResponse.Content.ReadAsStringAsync();
        output.WriteLine(IntegrationTestFixture.FormatExchange(getRequest, null, getResponse, getBody));

        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
    }

    [Fact]
    public async Task CreateUser_DuplicateEmail_ReturnsConflictAndDoesNotInsertDuplicate()
    {
        using var client = fixture.Factory.CreateClient();

        var firstUser = new CreateUserPayload("user_one", "dup@example.ru");
        var secondUser = new CreateUserPayload("user_two", "dup@example.ru");

        using var firstResult = await SendCreateUserRequest(client, firstUser);
        Assert.Equal(HttpStatusCode.Created, firstResult.Response.StatusCode);

        using var duplicateResult = await SendCreateUserRequest(client, secondUser);
        Assert.Equal(HttpStatusCode.Conflict, duplicateResult.Response.StatusCode);

        Assert.Equal(1, await CountUsersInDbAsync());
    }

    [Fact]
    public async Task CreateUser_InvalidUsername_ReturnsBadRequest()
    {
        using var client = fixture.Factory.CreateClient();

        var invalidUsernames = new[] { "us", new string('a', 51) };

        foreach (var invalidUsername in invalidUsernames)
        {
            var user = new CreateUserPayload(invalidUsername, "example@example.ru");
            using var result = await SendCreateUserRequest(client, user);
            Assert.Equal(HttpStatusCode.BadRequest, result.Response.StatusCode);
        }

        Assert.Equal(0, await CountUsersInDbAsync());
    }

    [Fact]
    public async Task CreateUser_InvalidEmail_ReturnsBadRequest()
    {
        using var client = fixture.Factory.CreateClient();

        var invalidEmails = new[]
        {
            "e@",
            $"examp{new string('l', 101)}le@example.ru",
            "exampleexample.ru",
            "example@@example.ru",
            "@example.ru",
            "example@"
        };

        foreach (var invalidEmail in invalidEmails)
        {
            var user = new CreateUserPayload("Test", invalidEmail);
            using var result = await SendCreateUserRequest(client, user);
            Assert.Equal(HttpStatusCode.BadRequest, result.Response.StatusCode);
        }

        Assert.Equal(0, await CountUsersInDbAsync());
    }

    [Fact]
    public async Task GetUserById_NonExistentId_ReturnsNotFound()
    {
        using var client = fixture.Factory.CreateClient();

        using var request = new HttpRequestMessage(HttpMethod.Get, "/users/999999999");
        using var response = await client.SendAsync(request);
        await IntegrationTestFixture.LogExchangeAsync(output, request, null, response);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(0, await CountUsersInDbAsync());
    }
}