using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.OpenApi;
using Xunit;
using Xunit.Abstractions;

namespace service_TODO_list.Tests;

public sealed record EndpointExpectedResponseCase(
    string DisplayName,
    string HttpMethod,
    string Path,
    string StatusCodeKey,
    int? ExpectedStatusCode,
    bool HasJsonBody,
    string MediaType,
    string? RequestBody,
    IOpenApiSchema? ExpectedResponseSchema)
{
    public override string ToString() => DisplayName;
}

[Collection(nameof(IntegrationTestCollection))]
public sealed class ResponsesEndpointTests(
    IntegrationTestFixture fixture,
    ITestOutputHelper output)
{
    private const string OpenApiSpecFileName = "openapi.yml";

    public static IEnumerable<object[]> ResponseCases()
    {
        var documentation = new OpenApiDocumentation(OpenApiSpecFileName);

        foreach (var operation in documentation.GetOperations())
        {
            var responses = documentation.GetResponses(operation);
            if (responses.Count == 0)
                continue;

            foreach (var response in responses)
            {
                if (documentation.IsManualTestOnly(operation, response))
                    continue;

                var (path, mediaType, body) = BuildScenarioInput(documentation, operation, response);

                yield return
                [
                    new EndpointExpectedResponseCase(
                        DisplayName: $"{operation.HttpMethod} {path} -> expected {response.StatusCodeKey}",
                        HttpMethod: operation.HttpMethod,
                        Path: path,
                        StatusCodeKey: response.StatusCodeKey,
                        ExpectedStatusCode: response.HttpStatusCode,
                        HasJsonBody: operation.HasJsonRequestBody,
                        MediaType: mediaType,
                        RequestBody: body,
                        ExpectedResponseSchema: response.JsonResponseSchema)
                ];
            }
        }
    }

    [Theory]
    [MemberData(nameof(ResponseCases))]
    public async Task Endpoint_ForDocumentedResponseScenario_ReturnsExpectedStatus(
        EndpointExpectedResponseCase testCase)
    {
        if (testCase.ExpectedStatusCode is null)
            return;

        using var client = fixture.Factory.CreateClient();
        using var request = new HttpRequestMessage(new HttpMethod(testCase.HttpMethod), testCase.Path);

        if (testCase.HasJsonBody && testCase.RequestBody is not null)
        {
            request.Content = new StringContent(testCase.RequestBody, Encoding.UTF8, testCase.MediaType);
        }

        using var response = await client.SendAsync(request);
        var responseBody = await response.Content.ReadAsStringAsync();

        var expectedStatus = (HttpStatusCode)testCase.ExpectedStatusCode.Value;
        var diagnostics = FormatExchangeDiagnostics(testCase, request, response, responseBody);

        output.WriteLine(diagnostics);

        Assert.True(
            response.StatusCode == expectedStatus,
            $"Expected status {(int)expectedStatus} ({expectedStatus}), but got {(int)response.StatusCode} ({response.StatusCode}).{Environment.NewLine}{diagnostics}");

        if (testCase.ExpectedResponseSchema is not null && response.StatusCode != HttpStatusCode.NoContent)
        {
            Assert.True(
                !string.IsNullOrWhiteSpace(responseBody),
                $"Expected non-empty JSON response body, but it was empty.{Environment.NewLine}{diagnostics}");

            try
            {
                using var _ = JsonDocument.Parse(responseBody);
            }
            catch (JsonException ex)
            {
                Assert.Fail($"Response body is not valid JSON ({ex.Message}).{Environment.NewLine}{diagnostics}");
            }
        }
    }

    private static string FormatExchangeDiagnostics(
        EndpointExpectedResponseCase testCase,
        HttpRequestMessage request,
        HttpResponseMessage response,
        string responseBody)
    {
        var sb = new StringBuilder();
        sb.AppendLine("--- REQUEST ---");
        sb.AppendLine($"{request.Method} {request.RequestUri}");

        if (request.Content is not null)
        {
            sb.AppendLine($"Content-Type: {request.Content.Headers.ContentType}");
            sb.AppendLine("Body:");
            sb.AppendLine(testCase.RequestBody ?? "<null>");
        }
        else
        {
            sb.AppendLine("Body: <none>");
        }

        sb.AppendLine("--- RESPONSE ---");
        sb.AppendLine($"Status: {(int)response.StatusCode} ({response.StatusCode})");
        sb.AppendLine($"Content-Type: {response.Content.Headers.ContentType}");
        sb.AppendLine("Body:");
        sb.AppendLine(string.IsNullOrEmpty(responseBody) ? "<empty>" : responseBody);

        return sb.ToString().TrimEnd();
    }

    private static (string Path, string MediaType, string? Body) BuildScenarioInput(
        OpenApiDocumentation documentation,
        ApiOperationDescriptor operation,
        ApiResponseDescriptor response)
    {
        var path = documentation.ResolvePath(operation, parameter =>
            parameter.Schema?.Format?.Equals("uuid", StringComparison.OrdinalIgnoreCase) == true
                ? "00000000-0000-0000-0000-000000000001"
                : parameter.Schema?.Type is JsonSchemaType.Integer or JsonSchemaType.Number
                    ? "1"
                    : "test-id");

        if (!operation.HasJsonRequestBody)
            return (path, "application/json", null);

        if (response.HttpStatusCode == StatusCodes.Status415UnsupportedMediaType)
        {
            return (path, "text/plain", "plain text payload");
        }

        if (response.HttpStatusCode == StatusCodes.Status400BadRequest &&
            string.IsNullOrEmpty(response.Description))
        {
            return (path, "application/json", "{\"invalidJson\": ");
        }

        var body = documentation.BuildSampleJsonBody(operation, response.HttpStatusCode);
        return (path, "application/json", body);
    }
}