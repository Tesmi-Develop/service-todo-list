using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Npgsql;
using Xunit.Abstractions;

namespace service_TODO_list.Tests.ApiContractTests;

[Collection(nameof(IntegrationTestCollection))]
public sealed class CategoriesEndpointTests(
    IntegrationTestFixture fixture,
    ITestOutputHelper output) : IAsyncLifetime
{
    private sealed record CreateCategoryPayload(
        [property: JsonPropertyName("userId")] long UserId,
        [property: JsonPropertyName("name")] string Name);

    private long _testUserId;
    private string[] _invalidNames = ["", new('a', 51)];
    
    private sealed record CreateCategoryResponse(HttpResponseMessage Response, string Body) : IDisposable
    {
        public void Dispose() => Response.Dispose();
    }

    private sealed record DbCategoryRow(
        long Id,
        long UserId,
        string Name);

    public async Task InitializeAsync()
    {
        await fixture.ResetDatabaseAsync();
        _testUserId = await InsertTestUserAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private async Task<CreateCategoryResponse> SendCreateCategoryRequest(HttpClient client, CreateCategoryPayload payload)
    {
        var requestJson = JsonSerializer.Serialize(payload);
        using var createRequest = new HttpRequestMessage(HttpMethod.Post, "/categories");
        createRequest.Content = new StringContent(requestJson, Encoding.UTF8, "application/json");

        var response = await client.SendAsync(createRequest);
        var createBody = await response.Content.ReadAsStringAsync();
        output.WriteLine(IntegrationTestFixture.FormatExchange(createRequest, requestJson, response, createBody));

        return new CreateCategoryResponse(response, createBody);
    }

    private async Task<long> InsertTestUserAsync(
        string username = "test_user",
        string email = "test_user@example.ru",
        DateTimeOffset? createdAt = null,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await fixture.CreateConnectionAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            """
            INSERT INTO "Users" ("Username", "Email", "CreatedAt")
            VALUES (@username, @email, @createdAt)
            RETURNING "Id";
            """,
            connection);

        command.Parameters.AddWithValue("username", username);
        command.Parameters.AddWithValue("email", email);
        command.Parameters.AddWithValue("createdAt", createdAt ?? DateTimeOffset.UtcNow);

        var id = await command.ExecuteScalarAsync(cancellationToken);
        return id is long value ? value : Convert.ToInt64(id);
    }
    
    private async Task<DbCategoryRow?> GetCategoryFromDbAsync(long id, CancellationToken cancellationToken = default)
    {
        await using var connection = await fixture.CreateConnectionAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            """
            SELECT "Id", "UserId", "Name"
            FROM "Categories"
            WHERE "Id" = @id;
            """,
            connection);
        command.Parameters.AddWithValue("id", id);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
            return null;

        return new DbCategoryRow(
            Id: reader.GetInt64(0),
            UserId: reader.GetInt64(1),
            Name: reader.GetString(2)
            );
    }

    private async Task<long> CountCategoriesInDbAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await fixture.CreateConnectionAsync(cancellationToken);
        await using var command = new NpgsqlCommand("""SELECT COUNT(*) FROM "Categories";""", connection);
        var count = await command.ExecuteScalarAsync(cancellationToken);
        return count is long value ? value : Convert.ToInt64(count);
    }

    [Fact]
    public async Task CreateCategory_ValidPayload_ReturnsCreatedPersistsInDbAndCanBeFetchedById()
    {
        using var client = fixture.Factory.CreateClient();

        var payload = new CreateCategoryPayload(
            UserId: _testUserId,
            Name: "Test category");

        using var result = await SendCreateCategoryRequest(client, payload);
        Assert.Equal(HttpStatusCode.Created, result.Response.StatusCode);

        using var createdJson = JsonDocument.Parse(result.Body);
        var root = createdJson.RootElement;
        var categoryId = root.GetProperty("id").GetInt64();

        Assert.Equal(1, categoryId);
        Assert.Equal(payload.UserId, _testUserId);
        Assert.Equal(payload.Name, root.GetProperty("name").GetString());

        var dbCategory = await GetCategoryFromDbAsync(categoryId);
        Assert.NotNull(dbCategory);
        Assert.Equal(categoryId, dbCategory.Id);
        Assert.Equal(payload.UserId, dbCategory.UserId);
        Assert.Equal(payload.Name, dbCategory.Name);

        using var getRequest = new HttpRequestMessage(HttpMethod.Get, $"/categories/{categoryId}");
        using var getResponse = await client.SendAsync(getRequest);
        var getBody = await getResponse.Content.ReadAsStringAsync();
        output.WriteLine(IntegrationTestFixture.FormatExchange(getRequest, null, getResponse, getBody));

        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
    }

    [Fact]
    public async Task CreateCategories_DuplicateName_ReturnsConflictAndDoesNotInsertDuplicate()
    {
        using var client = fixture.Factory.CreateClient();

        var firstCategory = new CreateCategoryPayload(_testUserId, "Test");
        var secondCategory = new CreateCategoryPayload(_testUserId, "Test");

        using var firstResult = await SendCreateCategoryRequest(client, firstCategory);
        Assert.Equal(HttpStatusCode.Created, firstResult.Response.StatusCode);

        using var duplicateResult = await SendCreateCategoryRequest(client, secondCategory);
        Assert.Equal(HttpStatusCode.Conflict, duplicateResult.Response.StatusCode);

        Assert.Equal(1, await CountCategoriesInDbAsync());
    }

    [Fact]
    public async Task CreateCategory_InvalidUsername_ReturnsBadRequestAndDoesNotInsertIntoDb()
    {
        using var client = fixture.Factory.CreateClient();

        foreach (var invalidName in _invalidNames)
        {
            var user = new CreateCategoryPayload(_testUserId, invalidName);
            using var result = await SendCreateCategoryRequest(client, user);
            Assert.Equal(HttpStatusCode.BadRequest, result.Response.StatusCode);
        }

        Assert.Equal(0, await CountCategoriesInDbAsync());
    }

    [Fact]
    public async Task GetCategoryById_NonExistentId_ReturnsNotFound()
    {
        using var client = fixture.Factory.CreateClient();

        using var request = new HttpRequestMessage(HttpMethod.Get, "/categories/999999999");
        using var response = await client.SendAsync(request);
        await IntegrationTestFixture.LogExchangeAsync(output, request, null, response);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(0, await CountCategoriesInDbAsync());
    }
    
    [Fact]
    public async Task DeleteCategory_ExistingId_DeletesFromDbAndReturnsNoContent()
    {
        using var client = fixture.Factory.CreateClient();

        var payload = new CreateCategoryPayload(_testUserId, "Category to delete");
        using var createResult = await SendCreateCategoryRequest(client, payload);
        Assert.Equal(HttpStatusCode.Created, createResult.Response.StatusCode);

        using var createdJson = JsonDocument.Parse(createResult.Body);
        var categoryId = createdJson.RootElement.GetProperty("id").GetInt64();

        using var deleteRequest = new HttpRequestMessage(HttpMethod.Delete, $"/categories/{categoryId}");
        using var deleteResponse = await client.SendAsync(deleteRequest);
        await IntegrationTestFixture.LogExchangeAsync(output, deleteRequest, null, deleteResponse);

        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);
        Assert.Null(await GetCategoryFromDbAsync(categoryId));
        Assert.Equal(0, await CountCategoriesInDbAsync());
    }

    [Fact]
    public async Task DeleteCategory_NonExistentId_ReturnsNotFound()
    {
        using var client = fixture.Factory.CreateClient();

        using var deleteRequest = new HttpRequestMessage(HttpMethod.Delete, "/categories/999999999");
        using var deleteResponse = await client.SendAsync(deleteRequest);
        await IntegrationTestFixture.LogExchangeAsync(output, deleteRequest, null, deleteResponse);

        Assert.Equal(HttpStatusCode.NotFound, deleteResponse.StatusCode);
        Assert.Equal(0, await CountCategoriesInDbAsync());
    }
    
    private sealed record UpdateCategoryPayload(
        [property: JsonPropertyName("name")] string Name);

    private async Task<HttpResponseMessage> SendUpdateCategoryRequest(
        HttpClient client,
        long id,
        UpdateCategoryPayload payload)
    {
        var requestJson = JsonSerializer.Serialize(payload);
        using var request = new HttpRequestMessage(HttpMethod.Put, $"/categories/{id}");
        request.Content = new StringContent(requestJson, Encoding.UTF8, "application/json");

        var response = await client.SendAsync(request);
        var body = await response.Content.ReadAsStringAsync();
        output.WriteLine(IntegrationTestFixture.FormatExchange(request, requestJson, response, body));

        return response;
    }
    
    private async Task<long> InsertTestCategoryAsync(
        long userId,
        string name = "Test category",
        CancellationToken cancellationToken = default)
    {
        await using var connection = await fixture.CreateConnectionAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            """
            INSERT INTO "Categories" ("UserId", "Name")
            VALUES (@userId, @name)
            RETURNING "Id";
            """,
            connection);

        command.Parameters.AddWithValue("userId", userId);
        command.Parameters.AddWithValue("name", name);

        var id = await command.ExecuteScalarAsync(cancellationToken);
        return id is long value ? value : Convert.ToInt64(id);
    }

    [Fact]
    public async Task UpdateCategory_ValidPayload_UpdatesDbAndReturnsOk()
    {
        using var client = fixture.Factory.CreateClient();

        var categoryId = await InsertTestCategoryAsync(_testUserId, "Initial name");
        var updatePayload = new UpdateCategoryPayload("Updated name");
        using var updateResponse = await SendUpdateCategoryRequest(client, categoryId, updatePayload);

        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);

        var dbCategory = await GetCategoryFromDbAsync(categoryId);
        Assert.NotNull(dbCategory);
        Assert.Equal(categoryId, dbCategory.Id);
        Assert.Equal(_testUserId, dbCategory.UserId);
        Assert.Equal(updatePayload.Name, dbCategory.Name);
        Assert.Equal(1, await CountCategoriesInDbAsync());
    }

    [Fact]
    public async Task UpdateCategory_NonExistentId_ReturnsNotFound()
    {
        using var client = fixture.Factory.CreateClient();

        var updatePayload = new UpdateCategoryPayload("Updated name");
        using var updateResponse = await SendUpdateCategoryRequest(client, 999999999, updatePayload);

        Assert.Equal(HttpStatusCode.NotFound, updateResponse.StatusCode);
        Assert.Equal(0, await CountCategoriesInDbAsync());
    }

    [Fact]
    public async Task UpdateCategory_InvalidName_ReturnsBadRequestAndDoesNotUpdateDb()
    {
        using var client = fixture.Factory.CreateClient();

        var createPayload = new CreateCategoryPayload(_testUserId, "Original name");
        using var createResult = await SendCreateCategoryRequest(client, createPayload);
        Assert.Equal(HttpStatusCode.Created, createResult.Response.StatusCode);

        using var createdJson = JsonDocument.Parse(createResult.Body);
        var categoryId = createdJson.RootElement.GetProperty("id").GetInt64();
        
        foreach (var invalidName in _invalidNames)
        {
            using var updateResponse = await SendUpdateCategoryRequest(
                client,
                categoryId,
                new UpdateCategoryPayload(invalidName));

            Assert.Equal(HttpStatusCode.BadRequest, updateResponse.StatusCode);
        }

        var dbCategory = await GetCategoryFromDbAsync(categoryId);
        Assert.NotNull(dbCategory);
        Assert.Equal("Original name", dbCategory.Name);
    }
    
    [Fact]
    public async Task UpdateCategory_DuplicateNameForSameUser_ReturnsConflictAndDoesNotUpdateDb()
    {
        using var client = fixture.Factory.CreateClient();

        var existingCategoryId = await InsertTestCategoryAsync(_testUserId, "Existing name");
        var targetCategoryId = await InsertTestCategoryAsync(_testUserId, "Target name");

        var updatePayload = new UpdateCategoryPayload("Existing name");
        using var updateResponse = await SendUpdateCategoryRequest(client, targetCategoryId, updatePayload);

        Assert.Equal(HttpStatusCode.Conflict, updateResponse.StatusCode);

        var dbTargetCategory = await GetCategoryFromDbAsync(targetCategoryId);
        Assert.NotNull(dbTargetCategory);
        Assert.Equal("Target name", dbTargetCategory.Name);

        var dbExistingCategory = await GetCategoryFromDbAsync(existingCategoryId);
        Assert.NotNull(dbExistingCategory);
        Assert.Equal("Existing name", dbExistingCategory.Name);
        
        Assert.Equal(2, await CountCategoriesInDbAsync());
    }
    
    private sealed record CategoryItemDto(
        [property: JsonPropertyName("id")] long Id,
        [property: JsonPropertyName("userId")] long UserId,
        [property: JsonPropertyName("name")] string Name);

    private sealed record PagedCategoriesResponse(
        [property: JsonPropertyName("items")] IReadOnlyList<CategoryItemDto> Items,
        [property: JsonPropertyName("page")] int Page,
        [property: JsonPropertyName("size")] int Size,
        [property: JsonPropertyName("total")] long Total);

    private async Task<HttpResponseMessage> SendGetCategoriesRequest(HttpClient client, string queryString)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/categories{queryString}");
        var response = await client.SendAsync(request);
        var body = await response.Content.ReadAsStringAsync();
        output.WriteLine(IntegrationTestFixture.FormatExchange(request, null, response, body));
        return response;
    }

    [Fact]
    public async Task GetCategories_DefaultPagination_ReturnsFirstPageWithExpectedMetadata()
    {
        using var client = fixture.Factory.CreateClient();

        for (var i = 1; i <= 3; i++)
            await InsertTestCategoryAsync(_testUserId, $"Category {i}");

        using var response = await SendGetCategoriesRequest(client, string.Empty);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var payload = await response.Content.ReadFromJsonAsync<PagedCategoriesResponse>();
        Assert.NotNull(payload);
        Assert.Equal(0, payload.Page);
        Assert.Equal(20, payload.Size);
        Assert.Equal(3, payload.Total);
        Assert.Equal(3, payload.Items.Count);
        Assert.Equal(new[] { "Category 1", "Category 2", "Category 3" }, payload.Items.Select(x => x.Name).ToArray());
        Assert.Equal(await CountCategoriesInDbAsync(), payload.Total);
    }

    [Fact]
    public async Task GetCategories_CustomPageSizeAndSortDesc_ReturnsRequestedSliceAndTotal()
    {
        using var client = fixture.Factory.CreateClient();

        for (var i = 1; i <= 5; i++)
            await InsertTestCategoryAsync(_testUserId, $"Item {i}");

        using var response = await SendGetCategoriesRequest(client, "?page=1&size=2&sort=id,desc");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var payload = await response.Content.ReadFromJsonAsync<PagedCategoriesResponse>();
        Assert.NotNull(payload);
        Assert.Equal(1, payload.Page);
        Assert.Equal(2, payload.Size);
        Assert.Equal(5, payload.Total);
        Assert.Equal(2, payload.Items.Count);
        Assert.Equal(new[] { "Item 3", "Item 2" }, payload.Items.Select(x => x.Name).ToArray());
    }

    [Fact]
    public async Task GetCategories_FilterByUserIdAndCaseInsensitiveQuery_ReturnsMatchingItems()
    {
        using var client = fixture.Factory.CreateClient();

        var otherUserId = await InsertTestUserAsync(
            username: "other_user",
            email: "other@example.ru");

        await InsertTestCategoryAsync(_testUserId, "Учёба ВУЗ");
        await InsertTestCategoryAsync(_testUserId, "учёба курсы");
        await InsertTestCategoryAsync(_testUserId, "Работа");
        await InsertTestCategoryAsync(otherUserId, "Учёба чужая");

        var query = $"?userId={_testUserId}&q={Uri.EscapeDataString("УЧЁБА")}&page=0&size=10";
        using var response = await SendGetCategoriesRequest(client, query);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var payload = await response.Content.ReadFromJsonAsync<PagedCategoriesResponse>();
        Assert.NotNull(payload);
        Assert.Equal(2, payload.Total);
        Assert.Equal(2, payload.Items.Count);
        Assert.All(payload.Items, item => Assert.Equal(_testUserId, item.UserId));
        Assert.Equal(new[] { "Учёба ВУЗ", "учёба курсы" }, payload.Items.Select(x => x.Name).ToArray());
    }

    [Fact]
    public async Task GetCategories_InvalidSize_ReturnsBadRequest()
    {
        using var client = fixture.Factory.CreateClient();

        foreach (var invalidQuery in new[] { "?size=0", "?size=101", "?page=-1" })
        {
            using var response = await SendGetCategoriesRequest(client, invalidQuery);
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }
    }
}