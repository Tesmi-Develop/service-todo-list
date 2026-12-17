using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Npgsql;
using Xunit.Abstractions;

namespace service_TODO_list.Tests.ApiContractTests;

[Collection(nameof(IntegrationTestCollection))]
public sealed class RemindersEndpointTests(
    IntegrationTestFixture fixture,
    ITestOutputHelper output) : IAsyncLifetime
{
    private sealed record CreateReminderPayload(
        [property: JsonPropertyName("remindAt")] DateTimeOffset RemindAt);

    private sealed record UpdateReminderStatusPayload(
        [property: JsonPropertyName("status")] string Status);

    private sealed record ReminderResponse(HttpResponseMessage Response, string Body) : IDisposable
    {
        public void Dispose() => Response.Dispose();
    }

    private sealed record DbReminderRow(
        long Id,
        long NoteId,
        DateTimeOffset RemindAt,
        string Status,
        DateTimeOffset CreatedAt);

    private sealed record ReminderItemDto(
        [property: JsonPropertyName("id")] long Id,
        [property: JsonPropertyName("noteId")] long NoteId,
        [property: JsonPropertyName("remindAt")] DateTimeOffset RemindAt,
        [property: JsonPropertyName("status")] string Status,
        [property: JsonPropertyName("createdAt")] DateTimeOffset CreatedAt);

    private sealed record PagedRemindersResponse(
        [property: JsonPropertyName("items")] IReadOnlyList<ReminderItemDto> Items,
        [property: JsonPropertyName("page")] int Page,
        [property: JsonPropertyName("size")] int Size,
        [property: JsonPropertyName("total")] long Total);

    private long _testUserId;
    private long _testNoteId;

    public async Task InitializeAsync()
    {
        await fixture.ResetDatabaseAsync();
        _testUserId = await InsertTestUserAsync();
        _testNoteId = await InsertTestNoteAsync(_testUserId);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private async Task<ReminderResponse> SendCreateReminderRequest(
        HttpClient client,
        long noteId,
        CreateReminderPayload payload)
    {
        var requestJson = JsonSerializer.Serialize(payload);
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/notes/{noteId}/reminders");
        request.Content = new StringContent(requestJson, Encoding.UTF8, "application/json");

        var response = await client.SendAsync(request);
        var body = await response.Content.ReadAsStringAsync();
        output.WriteLine(IntegrationTestFixture.FormatExchange(request, requestJson, response, body));

        return new ReminderResponse(response, body);
    }

    private async Task<HttpResponseMessage> SendUpdateReminderStatusRequest(
        HttpClient client,
        long reminderId,
        UpdateReminderStatusPayload payload)
    {
        var requestJson = JsonSerializer.Serialize(payload);
        using var request = new HttpRequestMessage(HttpMethod.Patch, $"/reminders/{reminderId}/status");
        request.Content = new StringContent(requestJson, Encoding.UTF8, "application/json");

        var response = await client.SendAsync(request);
        var body = await response.Content.ReadAsStringAsync();
        output.WriteLine(IntegrationTestFixture.FormatExchange(request, requestJson, response, body));

        return response;
    }

    private async Task<HttpResponseMessage> SendGetNoteRemindersRequest(
        HttpClient client,
        long noteId,
        string queryString)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/notes/{noteId}/reminders{queryString}");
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

    private async Task<long> InsertTestReminderAsync(
        long noteId,
        DateTimeOffset? remindAt = null,
        string status = "PENDING",
        DateTimeOffset? createdAt = null,
        CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        await using var connection = await fixture.CreateConnectionAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            """
            INSERT INTO "Reminders" ("NoteId", "RemindAt", "Status", "CreatedAt")
            VALUES (@noteId, @remindAt, @status, @createdAt)
            RETURNING "Id";
            """,
            connection);

        command.Parameters.AddWithValue("noteId", noteId);
        command.Parameters.AddWithValue("remindAt", remindAt ?? now.AddHours(2));
        command.Parameters.AddWithValue("status", status);
        command.Parameters.AddWithValue("createdAt", createdAt ?? now);

        var id = await command.ExecuteScalarAsync(cancellationToken);
        return id is long value ? value : Convert.ToInt64(id);
    }

    private async Task<DbReminderRow?> GetReminderFromDbAsync(long id, CancellationToken cancellationToken = default)
    {
        await using var connection = await fixture.CreateConnectionAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            """
            SELECT "Id", "NoteId", "RemindAt", "Status", "CreatedAt"
            FROM "Reminders"
            WHERE "Id" = @id;
            """,
            connection);
        command.Parameters.AddWithValue("id", id);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
            return null;

        return new DbReminderRow(
            Id: reader.GetInt64(0),
            NoteId: reader.GetInt64(1),
            RemindAt: reader.GetFieldValue<DateTimeOffset>(2),
            Status: reader.GetString(3),
            CreatedAt: reader.GetFieldValue<DateTimeOffset>(4));
    }

    private async Task<long> CountRemindersInDbAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await fixture.CreateConnectionAsync(cancellationToken);
        await using var command = new NpgsqlCommand("""SELECT COUNT(*) FROM "Reminders";""", connection);
        var count = await command.ExecuteScalarAsync(cancellationToken);
        return count is long value ? value : Convert.ToInt64(count);
    }

    [Fact]
    public async Task CreateReminder_ValidPayload_ReturnsCreatedPersistsInDbAndCanBeFetchedById()
    {
        using var client = fixture.Factory.CreateClient();

        var remindAt = DateTimeOffset.UtcNow.AddHours(3);
        var payload = new CreateReminderPayload(RemindAt: remindAt);

        using var result = await SendCreateReminderRequest(client, _testNoteId, payload);
        Assert.Equal(HttpStatusCode.Created, result.Response.StatusCode);

        using var createdJson = JsonDocument.Parse(result.Body);
        var root = createdJson.RootElement;
        var reminderId = root.GetProperty("id").GetInt64();

        Assert.Equal(1, reminderId);
        Assert.Equal(_testNoteId, root.GetProperty("noteId").GetInt64());
        Assert.Equal("PENDING", root.GetProperty("status").GetString());

        var dbReminder = await GetReminderFromDbAsync(reminderId);
        Assert.NotNull(dbReminder);
        Assert.Equal(reminderId, dbReminder.Id);
        Assert.Equal(_testNoteId, dbReminder.NoteId);
        Assert.Equal("PENDING", dbReminder.Status);

        using var getRequest = new HttpRequestMessage(HttpMethod.Get, $"/reminders/{reminderId}");
        using var getResponse = await client.SendAsync(getRequest);
        var getBody = await getResponse.Content.ReadAsStringAsync();
        output.WriteLine(IntegrationTestFixture.FormatExchange(getRequest, null, getResponse, getBody));

        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
    }

    [Fact]
    public async Task CreateReminder_NonExistentNote_ReturnsNotFoundAndDoesNotInsertIntoDb()
    {
        using var client = fixture.Factory.CreateClient();

        var payload = new CreateReminderPayload(DateTimeOffset.UtcNow.AddHours(1));
        using var result = await SendCreateReminderRequest(client, 999999999, payload);

        Assert.Equal(HttpStatusCode.NotFound, result.Response.StatusCode);
        Assert.Equal(0, await CountRemindersInDbAsync());
    }

    [Fact]
    public async Task GetReminderById_NonExistentId_ReturnsNotFound()
    {
        using var client = fixture.Factory.CreateClient();

        using var request = new HttpRequestMessage(HttpMethod.Get, "/reminders/999999999");
        using var response = await client.SendAsync(request);
        await IntegrationTestFixture.LogExchangeAsync(output, request, null, response);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(0, await CountRemindersInDbAsync());
    }

    [Fact]
    public async Task UpdateReminderStatus_ValidStatus_UpdatesDbAndReturnsOk()
    {
        using var client = fixture.Factory.CreateClient();

        var reminderId = await InsertTestReminderAsync(_testNoteId, status: "PENDING");
        var payload = new UpdateReminderStatusPayload("COMPLETED");

        using var response = await SendUpdateReminderStatusRequest(client, reminderId, payload);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var dbReminder = await GetReminderFromDbAsync(reminderId);
        Assert.NotNull(dbReminder);
        Assert.Equal(reminderId, dbReminder.Id);
        Assert.Equal("COMPLETED", dbReminder.Status);
        Assert.Equal(1, await CountRemindersInDbAsync());
    }

    [Fact]
    public async Task UpdateReminderStatus_NonExistentId_ReturnsNotFound()
    {
        using var client = fixture.Factory.CreateClient();

        var payload = new UpdateReminderStatusPayload("COMPLETED");
        using var response = await SendUpdateReminderStatusRequest(client, 999999999, payload);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(0, await CountRemindersInDbAsync());
    }

    [Fact]
    public async Task UpdateReminderStatus_InvalidStatus_ReturnsBadRequestAndDoesNotUpdateDb()
    {
        using var client = fixture.Factory.CreateClient();

        var reminderId = await InsertTestReminderAsync(_testNoteId, status: "PENDING");
        var payload = new UpdateReminderStatusPayload("INVALID_STATUS");

        using var response = await SendUpdateReminderStatusRequest(client, reminderId, payload);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var dbReminder = await GetReminderFromDbAsync(reminderId);
        Assert.NotNull(dbReminder);
        Assert.Equal("PENDING", dbReminder.Status);
    }

    [Fact]
    public async Task DeleteReminder_ExistingId_DeletesFromDbAndReturnsNoContent()
    {
        using var client = fixture.Factory.CreateClient();

        var reminderId = await InsertTestReminderAsync(_testNoteId);

        using var deleteRequest = new HttpRequestMessage(HttpMethod.Delete, $"/reminders/{reminderId}");
        using var deleteResponse = await client.SendAsync(deleteRequest);
        await IntegrationTestFixture.LogExchangeAsync(output, deleteRequest, null, deleteResponse);

        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);
        Assert.Null(await GetReminderFromDbAsync(reminderId));
        Assert.Equal(0, await CountRemindersInDbAsync());
    }

    [Fact]
    public async Task DeleteReminder_NonExistentId_ReturnsNotFound()
    {
        using var client = fixture.Factory.CreateClient();

        using var deleteRequest = new HttpRequestMessage(HttpMethod.Delete, "/reminders/999999999");
        using var deleteResponse = await client.SendAsync(deleteRequest);
        await IntegrationTestFixture.LogExchangeAsync(output, deleteRequest, null, deleteResponse);

        Assert.Equal(HttpStatusCode.NotFound, deleteResponse.StatusCode);
        Assert.Equal(0, await CountRemindersInDbAsync());
    }

    [Fact]
    public async Task GetNoteReminders_FilterByStatus_ReturnsMatchingItems()
    {
        using var client = fixture.Factory.CreateClient();

        var otherNoteId = await InsertTestNoteAsync(_testUserId, title: "Other note");

        await InsertTestReminderAsync(_testNoteId, status: "PENDING");
        await InsertTestReminderAsync(_testNoteId, status: "COMPLETED");
        await InsertTestReminderAsync(_testNoteId, status: "COMPLETED");
        await InsertTestReminderAsync(otherNoteId, status: "COMPLETED");

        using var response = await SendGetNoteRemindersRequest(client, _testNoteId, "?status=COMPLETED&page=0&size=10");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var payload = await response.Content.ReadFromJsonAsync<PagedRemindersResponse>();
        Assert.NotNull(payload);
        Assert.Equal(2, payload.Total);
        Assert.Equal(2, payload.Items.Count);
        Assert.All(payload.Items, item =>
        {
            Assert.Equal(_testNoteId, item.NoteId);
            Assert.Equal("COMPLETED", item.Status);
        });
    }

    [Fact]
    public async Task GetNoteReminders_NonExistentNote_ReturnsNotFound()
    {
        using var client = fixture.Factory.CreateClient();

        using var response = await SendGetNoteRemindersRequest(client, 999999999, string.Empty);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}