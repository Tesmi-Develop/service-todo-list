using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Xunit;
using Xunit.Abstractions;

namespace service_TODO_list.Tests.ApiContractTests;

[Collection(nameof(IntegrationTestCollection))]
public sealed class UserEndpointTests(
    IntegrationTestFixture fixture,
    ITestOutputHelper output) : IAsyncLifetime
{
    private sealed record CreateUserPayload(
        [property: JsonPropertyName("username")]string Username, 
        [property: JsonPropertyName("email")]string Email
        );

    public Task InitializeAsync() => fixture.ResetDatabaseAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    private sealed record CreateUserResponse(HttpResponseMessage Response, string Body) : IDisposable
    {
        public void Dispose() => Response.Dispose();
    }
    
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
    
    [Fact]
    public async Task CreateUser_ValidPayload_ReturnsCreatedAndCanBeFetchedById()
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

        using var getRequest = new HttpRequestMessage(HttpMethod.Get, $"/users/{userId}");
        using var getResponse = await client.SendAsync(getRequest);
        var getBody = await getResponse.Content.ReadAsStringAsync();
        output.WriteLine(IntegrationTestFixture.FormatExchange(getRequest, null, getResponse, getBody));

        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
    }

    [Fact]
    public async Task CreateUser_DuplicateEmail_ReturnsConflict()
    {
        using var client = fixture.Factory.CreateClient();

        var firstUser = new CreateUserPayload("user_one", "dup@example.ru");
        var secondUser = new CreateUserPayload("user_two", "dup@example.ru");

        using var firstResult = await SendCreateUserRequest(client, firstUser);
        Assert.Equal(HttpStatusCode.Created, firstResult.Response.StatusCode);

        using var duplicateResult = await SendCreateUserRequest(client, secondUser);
        Assert.Equal(HttpStatusCode.Conflict, duplicateResult.Response.StatusCode);
    }
    
    [Fact]
    public async Task CreateUser_InvalidUsername_ReturnsBadRequest()
    {
        using var client = fixture.Factory.CreateClient();

        var user = new CreateUserPayload("us", "example@example.ru");
        var result = await SendCreateUserRequest(client, user);
        Assert.Equal(HttpStatusCode.BadRequest, result.Response.StatusCode);
        result.Dispose();
        
        user = new CreateUserPayload(new string('a', 51), "example@example.ru");
        result = await SendCreateUserRequest(client, user);
        Assert.Equal(HttpStatusCode.BadRequest, result.Response.StatusCode);
        result.Dispose();
    }
    
    [Fact]
    public async Task CreateUser_InvalidEmail_ReturnsBadRequest()
    {
        using var client = fixture.Factory.CreateClient();
        
        var user = new CreateUserPayload("Test", "e@");
        var result = await SendCreateUserRequest(client, user);
        Assert.Equal(HttpStatusCode.BadRequest, result.Response.StatusCode);
        result.Dispose();
        
        user = new CreateUserPayload("Test", $"examp{new string('l', 101)}le@example.ru");
        result = await SendCreateUserRequest(client, user);
        Assert.Equal(HttpStatusCode.BadRequest, result.Response.StatusCode);
        result.Dispose();
        
        user = new CreateUserPayload("Test", $"exampleexample.ru");
        result = await SendCreateUserRequest(client, user);
        Assert.Equal(HttpStatusCode.BadRequest, result.Response.StatusCode);
        result.Dispose();
        
        user = new CreateUserPayload("Test", $"example@@example.ru");
        result = await SendCreateUserRequest(client, user);
        Assert.Equal(HttpStatusCode.BadRequest, result.Response.StatusCode);
        result.Dispose();
        
        user = new CreateUserPayload("Test", $"@example.ru");
        result = await SendCreateUserRequest(client, user);
        Assert.Equal(HttpStatusCode.BadRequest, result.Response.StatusCode);
        result.Dispose();
        
        user = new CreateUserPayload("Test", $"example@");
        result = await SendCreateUserRequest(client, user);
        Assert.Equal(HttpStatusCode.BadRequest, result.Response.StatusCode);
        result.Dispose();
    }

    [Fact]
    public async Task GetUserById_NonExistentId_ReturnsNotFound()
    {
        using var client = fixture.Factory.CreateClient();

        using var request = new HttpRequestMessage(HttpMethod.Get, "/users/999999999");
        using var response = await client.SendAsync(request);
        await IntegrationTestFixture.LogExchangeAsync(output, request, null, response);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}