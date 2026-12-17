using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace service_TODO_list.Tests;

[Collection(nameof(IntegrationTestCollection))]
public sealed class HealthEndpointTests(IntegrationTestFixture fixture)
{
    [Fact]
    public async Task GetHealth_ReturnsOkWithUpStatus()
    {
        using var client = fixture.Factory.CreateClient();
        using var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(JsonValueKind.Object, payload.ValueKind);
        Assert.True(payload.TryGetProperty("status", out var statusProperty));
        Assert.Equal("UP", statusProperty.GetString());
    }
}