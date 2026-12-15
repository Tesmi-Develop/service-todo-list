using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.OpenApi;
using Microsoft.OpenApi.Reader;
using Microsoft.OpenApi.YamlReader;

namespace service_TODO_list.Tests;

public sealed record ApiOperationDescriptor(
    string HttpMethod,
    string PathTemplate,
    IOpenApiPathItem PathItem,
    OpenApiOperation Operation)
{
    public IOpenApiMediaType? JsonRequestMediaType =>
        Operation.RequestBody?.Content?
            .FirstOrDefault(item => item.Key.Contains("json", StringComparison.OrdinalIgnoreCase))
            .Value;

    public IOpenApiSchema? JsonRequestSchema => JsonRequestMediaType?.Schema;

    public bool HasJsonRequestBody => JsonRequestMediaType is not null;
}

public sealed record ApiResponseDescriptor(
    string StatusCodeKey,
    int? HttpStatusCode,
    string? Description,
    IOpenApiSchema? JsonResponseSchema,
    IOpenApiResponse Response);

public sealed class OpenApiDocumentation
{
    private const string ManualTestExtensionKey = "x-manual-test";
    private readonly Lazy<OpenApiDocument> _documentLazy;

    public OpenApiDocumentation(string specFileName = "openapi.yml")
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(specFileName);
        _documentLazy = new Lazy<OpenApiDocument>(() => LoadDocument(specFileName));
    }

    public OpenApiDocument Document => _documentLazy.Value;

    public IReadOnlyList<ApiOperationDescriptor> GetWriteOperations() =>
        GetOperations(method =>
            method == HttpMethod.Post ||
            method == HttpMethod.Put ||
            method == HttpMethod.Patch);

    public IReadOnlyList<ApiOperationDescriptor> GetOperations(Func<HttpMethod, bool>? predicate = null)
    {
        var operations = new List<ApiOperationDescriptor>();

        foreach (var (pathTemplate, pathItem) in Document.Paths)
        {
            if (pathItem.Operations is null)
                continue;

            foreach (var (httpMethod, operation) in pathItem.Operations)
            {
                if (predicate is not null && !predicate(httpMethod))
                    continue;

                operations.Add(new ApiOperationDescriptor(
                    HttpMethod: httpMethod.ToString().ToUpperInvariant(),
                    PathTemplate: pathTemplate,
                    PathItem: pathItem,
                    Operation: operation));
            }
        }

        return operations;
    }

    public IReadOnlyList<ApiResponseDescriptor> GetResponses(ApiOperationDescriptor operation)
    {
        ArgumentNullException.ThrowIfNull(operation);

        if (operation.Operation.Responses is null || operation.Operation.Responses.Count == 0)
            return [];

        var result = new List<ApiResponseDescriptor>(operation.Operation.Responses.Count);

        foreach (var (statusKey, response) in operation.Operation.Responses)
        {
            var statusCode = int.TryParse(statusKey, CultureInfo.InvariantCulture, out var parsed)
                ? parsed
                : (int?)null;

            var schema = response.Content?
                .FirstOrDefault(item => item.Key.Contains("json", StringComparison.OrdinalIgnoreCase))
                .Value?
                .Schema;

            result.Add(new ApiResponseDescriptor(
                StatusCodeKey: statusKey,
                HttpStatusCode: statusCode,
                Description: response.Description,
                JsonResponseSchema: schema,
                Response: response));
        }

        return result;
    }

    public bool IsManualTestOnly(ApiOperationDescriptor operation, ApiResponseDescriptor response)
    {
        ArgumentNullException.ThrowIfNull(operation);
        ArgumentNullException.ThrowIfNull(response);

        return HasManualTestFlag(operation.PathItem.Extensions)
               || HasManualTestFlag(operation.Operation.Extensions)
               || HasManualTestFlag(response.Response.Extensions);
    }

    public string ResolvePath(
        ApiOperationDescriptor operation,
        Func<IOpenApiParameter, string>? valueResolver = null)
    {
        ArgumentNullException.ThrowIfNull(operation);

        var parameters = GetPathParameters(operation);
        var resolvedPath = operation.PathTemplate;

        foreach (var parameter in parameters.Values)
        {
            var sampleValue = valueResolver?.Invoke(parameter) ?? GetDefaultPathParameterValue(parameter);
            resolvedPath = resolvedPath.Replace(
                $"{{{parameter.Name}}}",
                Uri.EscapeDataString(sampleValue),
                StringComparison.OrdinalIgnoreCase);
        }

        return resolvedPath;
    }

    public IReadOnlyDictionary<string, IOpenApiParameter> GetPathParameters(ApiOperationDescriptor operation)
    {
        ArgumentNullException.ThrowIfNull(operation);

        return (operation.PathItem.Parameters ?? [])
            .Concat(operation.Operation.Parameters ?? [])
            .Where(parameter => parameter.In == ParameterLocation.Path)
            .Where(parameter => !string.IsNullOrWhiteSpace(parameter.Name))
            .GroupBy(parameter => parameter.Name!, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);
    }

    public string BuildSampleJsonBody(ApiOperationDescriptor operation, int? targetStatusCode = null)
    {
        ArgumentNullException.ThrowIfNull(operation);

        var mediaType = operation.JsonRequestMediaType;
        if (mediaType is null)
            return "{}";

        if (mediaType is OpenApiMediaType concreteMediaType)
        {
            if (targetStatusCode is not null && concreteMediaType.Examples is { Count: > 0 })
            {
                var statusSuffix = $"_{targetStatusCode}";
                var matchedExample = concreteMediaType.Examples
                    .FirstOrDefault(e => e.Key.EndsWith(statusSuffix, StringComparison.OrdinalIgnoreCase))
                    .Value;

                if (matchedExample is OpenApiExample { Value: not null } matchedConcrete)
                    return matchedConcrete.Value.ToJsonString();
            }

            if (concreteMediaType.Example is JsonNode mediaExample)
                return mediaExample.ToJsonString();

            if (concreteMediaType.Examples is { Count: > 0 })
            {
                var firstExample = concreteMediaType.Examples.Values.FirstOrDefault();
                if (firstExample is OpenApiExample { Value: not null } firstConcrete)
                    return firstConcrete.Value.ToJsonString();
            }
        }

        var sample = BuildSampleValue(name: null, mediaType.Schema);
        return sample is null ? "{}" : JsonSerializer.Serialize(sample);
    }

    private static bool HasManualTestFlag(IDictionary<string, IOpenApiExtension>? extensions)
    {
        if (extensions is null)
            return false;

        if (!extensions.TryGetValue(ManualTestExtensionKey, out var extension) || extension is null)
            return false;

        if (extension is JsonNodeExtension jsonNodeExtension && jsonNodeExtension.Node is JsonValue jsonValue)
            return jsonValue.TryGetValue<bool>(out var flag) && flag;

        return false;
    }

    private static OpenApiDocument LoadDocument(string specFileName)
    {
        var fullPath = Path.Combine(AppContext.BaseDirectory, specFileName);
        if (!File.Exists(fullPath))
            throw new FileNotFoundException($"OpenAPI YAML file not found: {fullPath}", fullPath);

        using var fileStream = File.OpenRead(fullPath);
        using var memoryStream = new MemoryStream();
        fileStream.CopyTo(memoryStream);
        memoryStream.Position = 0;

        var reader = new OpenApiYamlReader();
        var readResult = reader.Read(
            memoryStream,
            new Uri(fullPath, UriKind.Absolute),
            new OpenApiReaderSettings());

        if (readResult.Diagnostic?.Errors is { Count: > 0 } errors)
        {
            var errorMessage = string.Join("; ", errors.Select(error => error.Message));
            throw new InvalidOperationException($"Failed to parse '{specFileName}': {errorMessage}");
        }

        return readResult.Document
            ?? throw new InvalidOperationException($"OpenAPI document in '{specFileName}' is null.");
    }

    private static string GetDefaultPathParameterValue(IOpenApiParameter parameter)
    {
        if (parameter is OpenApiParameter concreteParam &&
            TryConvertJsonNode(concreteParam.Example, out var paramExample) &&
            paramExample is not null)
        {
            return paramExample.ToString()!;
        }

        var schema = parameter.Schema;

        if (schema is not null &&
            TryConvertJsonNode(schema.Example, out var schemaExample) &&
            schemaExample is not null)
        {
            return schemaExample.ToString()!;
        }

        if (schema?.Format?.Equals("uuid", StringComparison.OrdinalIgnoreCase) == true)
            return "00000000-0000-0000-0000-000000000001";

        if (schema?.Type is JsonSchemaType.Integer or JsonSchemaType.Number)
            return "1";

        return "test-id";
    }

    private static object? BuildSampleValue(string? name, IOpenApiSchema? schema)
    {
        if (schema is null)
            return null;

        if (TryConvertJsonNode(schema.Example, out var exampleValue))
            return exampleValue;

        if (TryConvertJsonNode(schema.Default, out var defaultValue))
            return defaultValue;

        if (schema.Type is JsonSchemaType.Array)
        {
            var itemSample = schema.Items is not null ? BuildSampleValue(name: null, schema.Items) : "item";
            return itemSample is null ? Array.Empty<object?>() : new[] { itemSample };
        }

        if (schema.Properties is { Count: > 0 } || schema.Type is JsonSchemaType.Object)
        {
            var dict = new Dictionary<string, object?>(StringComparer.Ordinal);
            if (schema.Properties is null)
                return dict;

            foreach (var (propName, propSchema) in schema.Properties)
            {
                dict[propName] = BuildSampleValue(propName, propSchema) ?? GetFallbackByNameAndFormat(propName, propSchema);
            }

            return dict;
        }

        return GetFallbackByNameAndFormat(name, schema);
    }

    private static bool TryConvertJsonNode(JsonNode? node, out object? value)
    {
        value = null;
        if (node is null)
            return false;

        value = JsonSerializer.Deserialize<object?>(node.ToJsonString());
        return value is not null;
    }

    private static object GetFallbackByNameAndFormat(string? name, IOpenApiSchema schema)
    {
        if (schema.Format?.Equals("uuid", StringComparison.OrdinalIgnoreCase) == true)
            return "00000000-0000-0000-0000-000000000001";

        if (schema.Format?.Equals("date-time", StringComparison.OrdinalIgnoreCase) == true ||
            schema.Format?.Equals("date", StringComparison.OrdinalIgnoreCase) == true)
            return "2026-12-15T12:00:00Z";

        if (schema.Format?.Equals("email", StringComparison.OrdinalIgnoreCase) == true ||
            name?.Contains("email", StringComparison.OrdinalIgnoreCase) == true)
            return "user@example.com";

        if (name?.Contains("username", StringComparison.OrdinalIgnoreCase) == true ||
            name?.Contains("login", StringComparison.OrdinalIgnoreCase) == true)
            return "test_user";

        if (schema.Type is JsonSchemaType.Integer)
            return 1;

        if (schema.Type is JsonSchemaType.Number)
            return 1.0;

        if (schema.Type is JsonSchemaType.Boolean)
            return true;

        return "sample";
    }
}