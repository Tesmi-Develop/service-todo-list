using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.OpenApi;
using Xunit.Abstractions;

namespace service_TODO_list.Tests;

public sealed record InvalidJsonCase(string CaseName, string RawJson)
{
    public override string ToString() => CaseName;
}

public sealed record EndpointInvalidJsonCase(
    string DisplayName,
    string HttpMethod,
    string Path,
    string RawJson)
{
    public override string ToString() => DisplayName;
}

[Collection(nameof(IntegrationTestCollection))]
public sealed class InvalidJsonEndpointTests(
    IntegrationTestFixture fixture,
    ITestOutputHelper output)
{
    private const string OpenApiSpecFileName = "openapi.yml";

    private static readonly InvalidJsonCase[] CommonInvalidCases =
    [
        new("empty_body", string.Empty),
        new("whitespace_only", "   \n\t  "),
        new("syntax_error", "{\"invalid\": "),
        new("trailing_comma", "{\"a\": 1,}"),
        new("json_array_root", "[]"),
        new("json_primitive_root", "\"primitive-string\""),
        new("unknown_property", "{\"unexpectedField\": 123}")
    ];

    public static IEnumerable<object[]> InvalidJsonCases()
    {
        var documentation = new OpenApiDocumentation(OpenApiSpecFileName);

        foreach (var operation in documentation.GetWriteOperations())
        {
            var resolvedPath = documentation.ResolvePath(operation);

            foreach (var invalidCase in CommonInvalidCases)
            {
                yield return
                [
                    new EndpointInvalidJsonCase(
                        DisplayName: $"{operation.HttpMethod} {resolvedPath} -> {invalidCase.CaseName}",
                        HttpMethod: operation.HttpMethod,
                        Path: resolvedPath,
                        RawJson: invalidCase.RawJson)
                ];
            }

            if (!operation.HasJsonRequestBody)
                continue;

            foreach (var (fieldName, wrongJson) in BuildWrongFieldTypePayloads(operation.JsonRequestSchema))
            {
                yield return
                [
                    new EndpointInvalidJsonCase(
                        DisplayName: $"{operation.HttpMethod} {resolvedPath} -> wrong_type_{fieldName}",
                        HttpMethod: operation.HttpMethod,
                        Path: resolvedPath,
                        RawJson: wrongJson)
                ];
            }
        }
    }

    [Theory]
    [MemberData(nameof(InvalidJsonCases))]
    public async Task ReturnBadRequest(
        EndpointInvalidJsonCase testCase)
    {
        using var client = fixture.Factory.CreateClient();
        using var request = new HttpRequestMessage(new HttpMethod(testCase.HttpMethod), testCase.Path);
        request.Content = new StringContent(testCase.RawJson, Encoding.UTF8, "application/json");

        using var response = await client.SendAsync(request);
        var responseBody = await response.Content.ReadAsStringAsync();
        var diagnostics = FormatExchangeDiagnostics(testCase, request, response, responseBody);

        output.WriteLine(diagnostics);

        Assert.True(
            response.StatusCode == HttpStatusCode.BadRequest,
            $"Expected status 400 (BadRequest), but got {(int)response.StatusCode} ({response.StatusCode}).{Environment.NewLine}{diagnostics}");
    }

    private static string FormatExchangeDiagnostics(
        EndpointInvalidJsonCase testCase,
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
            sb.AppendLine(testCase.RawJson);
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

    private static IEnumerable<(string FieldName, string WrongJson)> BuildWrongFieldTypePayloads(IOpenApiSchema? schema)
    {
        if (schema?.Properties is null || schema.Properties.Count == 0)
            yield break;

        var baseObject = BuildValidObjectDictionary(schema);

        foreach (var (propName, propSchema) in schema.Properties)
        {
            var wrongLiteral = GetWrongJsonLiteralForSchema(propSchema);
            if (wrongLiteral is null)
                continue;

            var mutated = new Dictionary<string, object?>(baseObject, StringComparer.Ordinal)
            {
                [propName] = new RawJsonFragment(wrongLiteral)
            };

            yield return (propName, SerializeDictionary(mutated));
        }
    }

    private static Dictionary<string, object?> BuildValidObjectDictionary(IOpenApiSchema schema)
    {
        var dict = new Dictionary<string, object?>(StringComparer.Ordinal);
        if (schema.Properties is null)
            return dict;

        foreach (var (propName, propSchema) in schema.Properties)
        {
            dict[propName] = GetValidSampleForSchema(propSchema);
        }

        return dict;
    }

    private static bool HasJsonType(IOpenApiSchema schema, JsonSchemaType flag) =>
        schema.Type.HasValue && (schema.Type.Value & flag) == flag;

    private static object? GetValidSampleForSchema(IOpenApiSchema propSchema)
    {
        if (propSchema.Format?.Equals("uuid", StringComparison.OrdinalIgnoreCase) == true)
            return "00000000-0000-0000-0000-000000000001";

        if (propSchema.Format?.Equals("date-time", StringComparison.OrdinalIgnoreCase) == true ||
            propSchema.Format?.Equals("date", StringComparison.OrdinalIgnoreCase) == true)
            return "2026-01-01T00:00:00Z";

        if (HasJsonType(propSchema, JsonSchemaType.Integer))
            return 1;

        if (HasJsonType(propSchema, JsonSchemaType.Number))
            return 1.0;

        if (HasJsonType(propSchema, JsonSchemaType.Boolean))
            return true;

        if (HasJsonType(propSchema, JsonSchemaType.Array))
            return Array.Empty<object>();

        if (HasJsonType(propSchema, JsonSchemaType.Object))
            return BuildValidObjectDictionary(propSchema);

        return "sample";
    }

    private static string? GetWrongJsonLiteralForSchema(IOpenApiSchema propSchema)
    {
        if (HasJsonType(propSchema, JsonSchemaType.Integer) || HasJsonType(propSchema, JsonSchemaType.Number))
            return "\"not-a-number\"";

        if (HasJsonType(propSchema, JsonSchemaType.Boolean))
            return "\"not-a-boolean\"";

        if (HasJsonType(propSchema, JsonSchemaType.Array))
            return "\"not-an-array\"";

        if (HasJsonType(propSchema, JsonSchemaType.Object))
            return "\"not-an-object\"";

        return "12345";
    }

    private static string SerializeDictionary(Dictionary<string, object?> source)
    {
        var sb = new StringBuilder();
        sb.Append('{');
        var first = true;

        foreach (var (key, value) in source)
        {
            if (!first)
                sb.Append(',');
            first = false;

            sb.Append(JsonSerializer.Serialize(key));
            sb.Append(':');
            sb.Append(SerializeValue(value));
        }

        sb.Append('}');
        return sb.ToString();
    }

    private static string SerializeValue(object? value) => value switch
    {
        null => "null",
        RawJsonFragment fragment => fragment.Json,
        string s => JsonSerializer.Serialize(s),
        bool b => b ? "true" : "false",
        int i => i.ToString(CultureInfo.InvariantCulture),
        long l => l.ToString(CultureInfo.InvariantCulture),
        double d => d.ToString(CultureInfo.InvariantCulture),
        IDictionary<string, object?> nestedDict => SerializeDictionary(new Dictionary<string, object?>(nestedDict)),
        IEnumerable<object?> list => "[" + string.Join(",", list.Select(SerializeValue)) + "]",
        _ => JsonSerializer.Serialize(value)
    };

    private sealed record RawJsonFragment(string Json);
}