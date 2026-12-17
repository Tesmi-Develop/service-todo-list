using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Npgsql;
using Xunit.Abstractions;

namespace service_TODO_list.Tests.ApiContractTests;

[Collection(nameof(IntegrationTestCollection))]
public sealed class NotesEndpointTests(
    IntegrationTestFixture fixture,
    ITestOutputHelper output) : IAsyncLifetime
{
    private sealed record CreateNotePayload(
        [property: JsonPropertyName("userId")] long UserId,
        [property: JsonPropertyName("categoryId")] long? CategoryId,
        [property: JsonPropertyName("title")] string Title,
        [property: JsonPropertyName("content")] string Content,
        [property: JsonPropertyName("isPinned")] bool IsPinned = false);

    private sealed record UpdateNotePayload(
        [property: JsonPropertyName("categoryId")] long? CategoryId,
        [property: JsonPropertyName("title")] string Title,
        [property: JsonPropertyName("content")] string Content,
        [property: JsonPropertyName("isPinned")] bool IsPinned = false);

    private sealed record PatchNotePayload(
        [property: JsonPropertyName("categoryId")] long? CategoryId = null,
        [property: JsonPropertyName("title")] string? Title = null,
        [property: JsonPropertyName("content")] string? Content = null,
        [property: JsonPropertyName("isPinned")] bool? IsPinned = null);

    private sealed record NoteResponse(HttpResponseMessage Response, string Body) : IDisposable
    {
        public void Dispose() => Response.Dispose();
    }

    private sealed record DbNoteRow(
        long Id,
        long UserId,
        long? CategoryId,
        string Title,
        string Content,
        bool IsPinned,
        DateTimeOffset CreatedAt,
        DateTimeOffset UpdatedAt);

    private sealed record NoteItemDto(
        [property: JsonPropertyName("id")] long Id,
        [property: JsonPropertyName("userId")] long UserId,
        [property: JsonPropertyName("categoryId")] long? CategoryId,
        [property: JsonPropertyName("title")] string Title,
        [property: JsonPropertyName("content")] string Content,
        [property: JsonPropertyName("isPinned")] bool IsPinned,
        [property: JsonPropertyName("createdAt")] DateTimeOffset CreatedAt,
        [property: JsonPropertyName("updatedAt")] DateTimeOffset UpdatedAt);

    private sealed record PagedNotesResponse(
        [property: JsonPropertyName("items")] IReadOnlyList<NoteItemDto> Items,
        [property: JsonPropertyName("page")] int Page,
        [property: JsonPropertyName("size")] int Size,
        [property: JsonPropertyName("total")] long Total);

    private long _testUserId;
    private long _testCategoryId;
    private readonly string[] _invalidTitles = ["", new('a', 201)];
    private readonly string[] _invalidContents = [""];

    public async Task InitializeAsync()
    {
        await fixture.ResetDatabaseAsync();
        _testUserId = await InsertTestUserAsync();
        _testCategoryId = await InsertTestCategoryAsync(_testUserId, "Test category");
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private async Task<NoteResponse> SendCreateNoteRequest(HttpClient client, CreateNotePayload payload)
    {
        var requestJson = JsonSerializer.Serialize(payload);
        using var request = new HttpRequestMessage(HttpMethod.Post, "/notes");
        request.Content = new StringContent(requestJson, Encoding.UTF8, "application/json");

        var response = await client.SendAsync(request);
        var body = await response.Content.ReadAsStringAsync();
        output.WriteLine(IntegrationTestFixture.FormatExchange(request, requestJson, response, body));

        return new NoteResponse(response, body);
    }

    private async Task<HttpResponseMessage> SendUpdateNoteRequest(
        HttpClient client,
        long id,
        UpdateNotePayload payload)
    {
        var requestJson = JsonSerializer.Serialize(payload);
        using var request = new HttpRequestMessage(HttpMethod.Put, $"/notes/{id}");
        request.Content = new StringContent(requestJson, Encoding.UTF8, "application/json");

        var response = await client.SendAsync(request);
        var body = await response.Content.ReadAsStringAsync();
        output.WriteLine(IntegrationTestFixture.FormatExchange(request, requestJson, response, body));

        return response;
    }

    private async Task<HttpResponseMessage> SendPatchNoteRequest(
        HttpClient client,
        long id,
        PatchNotePayload payload)
    {
        var requestJson = JsonSerializer.Serialize(payload);
        using var request = new HttpRequestMessage(HttpMethod.Patch, $"/notes/{id}");
        request.Content = new StringContent(requestJson, Encoding.UTF8, "application/json");

        var response = await client.SendAsync(request);
        var body = await response.Content.ReadAsStringAsync();
        output.WriteLine(IntegrationTestFixture.FormatExchange(request, requestJson, response, body));

        return response;
    }

    private async Task<HttpResponseMessage> SendGetNotesRequest(HttpClient client, string queryString)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/notes{queryString}");
        var response = await client.SendAsync(request);
        var body = await response.Content.ReadAsStringAsync();
        output.WriteLine(IntegrationTestFixture.FormatExchange(request, null, response, body));
        return response;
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

    private async Task<long> InsertTestNoteAsync(
        long userId,
        long? categoryId = null,
        string title = "Test note",
        string content = "Test content",
        bool isPinned = false,
        DateTimeOffset? createdAt = null,
        DateTimeOffset? updatedAt = null,
        CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        await using var connection = await fixture.CreateConnectionAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            """
            INSERT INTO "Notes" ("UserId", "CategoryId", "Title", "Content", "IsPinned", "CreatedAt", "UpdatedAt")
            VALUES (@userId, @categoryId, @title, @content, @isPinned, @createdAt, @updatedAt)
            RETURNING "Id";
            """,
            connection);

        command.Parameters.AddWithValue("userId", userId);
        command.Parameters.AddWithValue("categoryId", (object?)categoryId ?? DBNull.Value);
        command.Parameters.AddWithValue("title", title);
        command.Parameters.AddWithValue("content", content);
        command.Parameters.AddWithValue("isPinned", isPinned);
        command.Parameters.AddWithValue("createdAt", createdAt ?? now);
        command.Parameters.AddWithValue("updatedAt", updatedAt ?? now);

        var id = await command.ExecuteScalarAsync(cancellationToken);
        return id is long value ? value : Convert.ToInt64(id);
    }

    private async Task<DbNoteRow?> GetNoteFromDbAsync(long id, CancellationToken cancellationToken = default)
    {
        await using var connection = await fixture.CreateConnectionAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            """
            SELECT "Id", "UserId", "CategoryId", "Title", "Content", "IsPinned", "CreatedAt", "UpdatedAt"
            FROM "Notes"
            WHERE "Id" = @id;
            """,
            connection);
        command.Parameters.AddWithValue("id", id);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
            return null;

        return new DbNoteRow(
            Id: reader.GetInt64(0),
            UserId: reader.GetInt64(1),
            CategoryId: reader.IsDBNull(2) ? null : reader.GetInt64(2),
            Title: reader.GetString(3),
            Content: reader.GetString(4),
            IsPinned: reader.GetBoolean(5),
            CreatedAt: reader.GetFieldValue<DateTimeOffset>(6),
            UpdatedAt: reader.GetFieldValue<DateTimeOffset>(7));
    }

    private async Task<long> CountNotesInDbAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await fixture.CreateConnectionAsync(cancellationToken);
        await using var command = new NpgsqlCommand("""SELECT COUNT(*) FROM "Notes";""", connection);
        var count = await command.ExecuteScalarAsync(cancellationToken);
        return count is long value ? value : Convert.ToInt64(count);
    }

    [Fact]
    public async Task CreateNote_ValidPayload_ReturnsCreatedPersistsInDbAndCanBeFetchedById()
    {
        using var client = fixture.Factory.CreateClient();

        var payload = new CreateNotePayload(
            UserId: _testUserId,
            CategoryId: _testCategoryId,
            Title: "Course project",
            Content: "Prepare API contract",
            IsPinned: true);

        using var result = await SendCreateNoteRequest(client, payload);
        Assert.Equal(HttpStatusCode.Created, result.Response.StatusCode);

        using var createdJson = JsonDocument.Parse(result.Body);
        var root = createdJson.RootElement;
        var noteId = root.GetProperty("id").GetInt64();

        Assert.Equal(1, noteId);
        Assert.Equal(payload.UserId, root.GetProperty("userId").GetInt64());
        Assert.Equal(payload.CategoryId, root.GetProperty("categoryId").GetInt64());
        Assert.Equal(payload.Title, root.GetProperty("title").GetString());
        Assert.Equal(payload.Content, root.GetProperty("content").GetString());
        Assert.Equal(payload.IsPinned, root.GetProperty("isPinned").GetBoolean());

        var dbNote = await GetNoteFromDbAsync(noteId);
        Assert.NotNull(dbNote);
        Assert.Equal(noteId, dbNote.Id);
        Assert.Equal(payload.UserId, dbNote.UserId);
        Assert.Equal(payload.CategoryId, dbNote.CategoryId);
        Assert.Equal(payload.Title, dbNote.Title);
        Assert.Equal(payload.Content, dbNote.Content);
        Assert.Equal(payload.IsPinned, dbNote.IsPinned);

        using var getRequest = new HttpRequestMessage(HttpMethod.Get, $"/notes/{noteId}");
        using var getResponse = await client.SendAsync(getRequest);
        var getBody = await getResponse.Content.ReadAsStringAsync();
        output.WriteLine(IntegrationTestFixture.FormatExchange(getRequest, null, getResponse, getBody));

        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
    }

    [Fact]
    public async Task CreateNote_NullCategoryId_ReturnsCreatedAndPersistsWithNullCategory()
    {
        using var client = fixture.Factory.CreateClient();

        var payload = new CreateNotePayload(
            UserId: _testUserId,
            CategoryId: null,
            Title: "Without category",
            Content: "Some note content");

        using var result = await SendCreateNoteRequest(client, payload);
        Assert.Equal(HttpStatusCode.Created, result.Response.StatusCode);

        using var createdJson = JsonDocument.Parse(result.Body);
        var noteId = createdJson.RootElement.GetProperty("id").GetInt64();

        var dbNote = await GetNoteFromDbAsync(noteId);
        Assert.NotNull(dbNote);
        Assert.Null(dbNote.CategoryId);
        Assert.False(dbNote.IsPinned);
    }

    [Fact]
    public async Task CreateNote_InvalidTitle_ReturnsBadRequestAndDoesNotInsertIntoDb()
    {
        using var client = fixture.Factory.CreateClient();

        foreach (var invalidTitle in _invalidTitles)
        {
            var payload = new CreateNotePayload(_testUserId, _testCategoryId, invalidTitle, "Valid content");
            using var result = await SendCreateNoteRequest(client, payload);
            Assert.Equal(HttpStatusCode.BadRequest, result.Response.StatusCode);
        }

        Assert.Equal(0, await CountNotesInDbAsync());
    }
    
    [Fact]
    public async Task CreateNote_InvalidContent_ReturnsBadRequestAndDoesNotInsertIntoDb()
    {
        using var client = fixture.Factory.CreateClient();
        
        foreach (var invalidContent in _invalidContents)
        {
            var payload = new CreateNotePayload(_testUserId, _testCategoryId, "Valid title", invalidContent);
            using var result = await SendCreateNoteRequest(client, payload);
            Assert.Equal(HttpStatusCode.BadRequest, result.Response.StatusCode);
        }

        Assert.Equal(0, await CountNotesInDbAsync());
    }
    
    [Fact]
    public async Task CreateNote_NonExistentUser_ReturnsNotFoundAndDoesNotInsertIntoDb()
    {
        using var client = fixture.Factory.CreateClient();

        var unknownUserPayload = new CreateNotePayload(999999999, _testCategoryId, "Title", "Content");
        using var unknownUserResult = await SendCreateNoteRequest(client, unknownUserPayload);
        Assert.Equal(HttpStatusCode.NotFound, unknownUserResult.Response.StatusCode);

        Assert.Equal(0, await CountNotesInDbAsync());
    }
    
    [Fact]
    public async Task CreateNote_NonExistentCategory_ReturnsNotFoundAndDoesNotInsertIntoDb()
    {
        using var client = fixture.Factory.CreateClient();

        var unknownCategoryPayload = new CreateNotePayload(_testUserId, 999999999, "Title", "Content");
        using var unknownCategoryResult = await SendCreateNoteRequest(client, unknownCategoryPayload);
        Assert.Equal(HttpStatusCode.NotFound, unknownCategoryResult.Response.StatusCode);

        Assert.Equal(0, await CountNotesInDbAsync());
    }

    [Fact]
    public async Task GetNoteById_NonExistentId_ReturnsNotFound()
    {
        using var client = fixture.Factory.CreateClient();

        using var request = new HttpRequestMessage(HttpMethod.Get, "/notes/999999999");
        using var response = await client.SendAsync(request);
        await IntegrationTestFixture.LogExchangeAsync(output, request, null, response);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(0, await CountNotesInDbAsync());
    }

    [Fact]
    public async Task UpdateNote_ValidPayload_UpdatesDbAndReturnsOk()
    {
        using var client = fixture.Factory.CreateClient();

        var noteId = await InsertTestNoteAsync(_testUserId, _testCategoryId, "Initial title", "Initial content", false);
        var updatePayload = new UpdateNotePayload(null, "Updated title", "Updated content", true);

        using var updateResponse = await SendUpdateNoteRequest(client, noteId, updatePayload);
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);

        var dbNote = await GetNoteFromDbAsync(noteId);
        Assert.NotNull(dbNote);
        Assert.Equal(noteId, dbNote.Id);
        Assert.Equal(_testUserId, dbNote.UserId);
        Assert.Null(dbNote.CategoryId);
        Assert.Equal(updatePayload.Title, dbNote.Title);
        Assert.Equal(updatePayload.Content, dbNote.Content);
        Assert.True(dbNote.IsPinned);
        Assert.Equal(1, await CountNotesInDbAsync());
    }

    [Fact]
    public async Task UpdateNote_NonExistentId_ReturnsNotFound()
    {
        using var client = fixture.Factory.CreateClient();

        var updatePayload = new UpdateNotePayload(_testCategoryId, "Updated title", "Updated content");
        using var updateResponse = await SendUpdateNoteRequest(client, 999999999, updatePayload);

        Assert.Equal(HttpStatusCode.NotFound, updateResponse.StatusCode);
        Assert.Equal(0, await CountNotesInDbAsync());
    }

    [Fact]
    public async Task UpdateNote_InvalidTitle_ReturnsBadRequestAndDoesNotUpdateDb()
    {
        using var client = fixture.Factory.CreateClient();

        var noteId = await InsertTestNoteAsync(_testUserId, _testCategoryId, "Original title", "Original content");

        foreach (var invalidTitle in _invalidTitles)
        {
            using var updateResponse = await SendUpdateNoteRequest(
                client,
                noteId,
                new UpdateNotePayload(_testCategoryId, invalidTitle, "Updated content"));

            Assert.Equal(HttpStatusCode.BadRequest, updateResponse.StatusCode);
        }

        var dbNote = await GetNoteFromDbAsync(noteId);
        Assert.NotNull(dbNote);
        Assert.Equal("Original title", dbNote.Title);
        Assert.Equal("Original content", dbNote.Content);
    }

    [Fact]
    public async Task PatchNote_ValidPayload_PartiallyUpdatesDbAndReturnsOk()
    {
        using var client = fixture.Factory.CreateClient();

        var noteId = await InsertTestNoteAsync(_testUserId, _testCategoryId, "Initial title", "Initial content", false);
        var patchPayload = new PatchNotePayload(Title: "Patched title", IsPinned: true);

        using var patchResponse = await SendPatchNoteRequest(client, noteId, patchPayload);
        Assert.Equal(HttpStatusCode.OK, patchResponse.StatusCode);

        var dbNote = await GetNoteFromDbAsync(noteId);
        Assert.NotNull(dbNote);
        Assert.Equal("Patched title", dbNote.Title);
        Assert.Equal("Initial content", dbNote.Content);
        Assert.True(dbNote.IsPinned);
    }

    [Fact]
    public async Task PatchNote_NonExistentId_ReturnsNotFound()
    {
        using var client = fixture.Factory.CreateClient();

        var patchPayload = new PatchNotePayload(Title: "Patched title");
        using var patchResponse = await SendPatchNoteRequest(client, 999999999, patchPayload);

        Assert.Equal(HttpStatusCode.NotFound, patchResponse.StatusCode);
        Assert.Equal(0, await CountNotesInDbAsync());
    }

    [Fact]
    public async Task DeleteNote_ExistingId_DeletesFromDbAndReturnsNoContent()
    {
        using var client = fixture.Factory.CreateClient();

        var noteId = await InsertTestNoteAsync(_testUserId, _testCategoryId, "Note to delete", "Content");

        using var deleteRequest = new HttpRequestMessage(HttpMethod.Delete, $"/notes/{noteId}");
        using var deleteResponse = await client.SendAsync(deleteRequest);
        await IntegrationTestFixture.LogExchangeAsync(output, deleteRequest, null, deleteResponse);

        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);
        Assert.Null(await GetNoteFromDbAsync(noteId));
        Assert.Equal(0, await CountNotesInDbAsync());
    }

    [Fact]
    public async Task DeleteNote_NonExistentId_ReturnsNotFound()
    {
        using var client = fixture.Factory.CreateClient();

        using var deleteRequest = new HttpRequestMessage(HttpMethod.Delete, "/notes/999999999");
        using var deleteResponse = await client.SendAsync(deleteRequest);
        await IntegrationTestFixture.LogExchangeAsync(output, deleteRequest, null, deleteResponse);

        Assert.Equal(HttpStatusCode.NotFound, deleteResponse.StatusCode);
        Assert.Equal(0, await CountNotesInDbAsync());
    }

    [Fact]
    public async Task GetNotes_DefaultPagination_ReturnsFirstPageWithExpectedMetadata()
    {
        using var client = fixture.Factory.CreateClient();

        for (var i = 1; i <= 3; i++)
            await InsertTestNoteAsync(_testUserId, _testCategoryId, $"Note {i}", $"Content {i}");

        using var response = await SendGetNotesRequest(client, string.Empty);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var payload = await response.Content.ReadFromJsonAsync<PagedNotesResponse>();
        Assert.NotNull(payload);
        Assert.Equal(0, payload.Page);
        Assert.Equal(20, payload.Size);
        Assert.Equal(3, payload.Total);
        Assert.Equal(3, payload.Items.Count);
        Assert.Equal(new[] { "Note 1", "Note 2", "Note 3" }, payload.Items.Select(x => x.Title).ToArray());
        Assert.Equal(await CountNotesInDbAsync(), payload.Total);
    }

    [Fact]
    public async Task GetNotes_CustomPageSizeAndSortDesc_ReturnsRequestedSliceAndTotal()
    {
        using var client = fixture.Factory.CreateClient();

        for (var i = 1; i <= 5; i++)
            await InsertTestNoteAsync(_testUserId, _testCategoryId, $"Item {i}", $"Content {i}");

        using var response = await SendGetNotesRequest(client, "?page=1&size=2&sort=id,desc");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var payload = await response.Content.ReadFromJsonAsync<PagedNotesResponse>();
        Assert.NotNull(payload);
        Assert.Equal(1, payload.Page);
        Assert.Equal(2, payload.Size);
        Assert.Equal(5, payload.Total);
        Assert.Equal(2, payload.Items.Count);
        Assert.Equal(new[] { "Item 3", "Item 2" }, payload.Items.Select(x => x.Title).ToArray());
    }

    [Fact]
    public async Task GetNotes_FilterByUserCategoryPinnedAndQuery_ReturnsMatchingItems()
    {
        using var client = fixture.Factory.CreateClient();

        var otherUserId = await InsertTestUserAsync(
            username: "other_user",
            email: "other@example.ru");
        var otherCategoryId = await InsertTestCategoryAsync(_testUserId, "Other category");

        await InsertTestNoteAsync(_testUserId, _testCategoryId, "Курсовой проект", "Настроить API", isPinned: true);
        await InsertTestNoteAsync(_testUserId, _testCategoryId, "Обычная заметка", "Сдать ПРОЕКТ завтра", isPinned: true);
        await InsertTestNoteAsync(_testUserId, _testCategoryId, "Не закреплена", "Проект", isPinned: false);
        await InsertTestNoteAsync(_testUserId, otherCategoryId, "Другая категория", "Проект", isPinned: true);
        await InsertTestNoteAsync(otherUserId, null, "Чужая заметка", "Проект", isPinned: true);

        var query = $"?userId={_testUserId}&categoryId={_testCategoryId}&isPinned=true&q={Uri.EscapeDataString("проект")}&page=0&size=10";
        using var response = await SendGetNotesRequest(client, query);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var payload = await response.Content.ReadFromJsonAsync<PagedNotesResponse>();
        Assert.NotNull(payload);
        Assert.Equal(2, payload.Total);
        Assert.Equal(2, payload.Items.Count);
        Assert.All(payload.Items, item =>
        {
            Assert.Equal(_testUserId, item.UserId);
            Assert.Equal(_testCategoryId, item.CategoryId);
            Assert.True(item.IsPinned);
        });
        Assert.Equal(new[] { "Курсовой проект", "Обычная заметка" }, payload.Items.Select(x => x.Title).ToArray());
    }

    [Fact]
    public async Task GetNotes_InvalidPagination_ReturnsBadRequest()
    {
        using var client = fixture.Factory.CreateClient();

        foreach (var invalidQuery in new[] { "?size=0", "?size=101", "?page=-1" })
        {
            using var response = await SendGetNotesRequest(client, invalidQuery);
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }
    }
}