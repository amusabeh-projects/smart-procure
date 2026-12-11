using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;
using SmartProcure.API.Authorization;
using SmartProcure.Application.Abstractions;
using SmartProcure.Domain.Identity;

namespace SmartProcure.Isolation.Tests.Api;

// Phase 3 step 7: isolation tests 1, 2 and 5 against the real API, generated from /openapi/v1.json, so every new
// organization endpoint is covered without writing a test for it.
//
//   Actor   a fresh organization (Enterprise plan, every module on), calling as its owner
//   Victims the fixture's Beta (documents, stock, workflows) and a second fresh organization
//
// Test 1: every GET with each victim id in its path is 404, and no response carries victim data.
// Test 2: every POST/PUT/PATCH/DELETE with victim ids (path and body) and "tenantId": victim is refused or lands in the
//         actor's organization; afterwards every victim row is byte-for-byte unchanged (fingerprint of each table).
// Test 5: every list (GET without path ids), with each filter, search and paging value, returns only ids that belong
//         to the actor.

[Collection(SqlServerCollection.Name)]
public sealed partial class ApiIsolationSuiteTests(SqlServerFixture db) : IAsyncLifetime
{
    private ApiFactory _api = null!;

    public Task InitializeAsync()
    {
        _api = new ApiFactory(db);
        return Task.CompletedTask;
    }

    public async Task DisposeAsync() => await _api.DisposeAsync();

    [Fact] // isolation test 1
    public async Task Every_GET_with_another_organizations_id_is_404_and_shows_none_of_its_data()
    {
        var world = await World.CreateAsync(_api, db);
        var reads = world.Operations.Where(o => o.Method == "GET").ToList();
        Assert.NotEmpty(reads);
        var problems = new List<string>();
        var requests = 0;

        foreach (var op in reads)
        {
            if (op.GuidParameters.Count == 0)
            {
                requests++;
                var response = await world.Actor.GetAsync(op.Url(null));
                await world.CheckLeakAsync(op, response, [], problems);
                continue;
            }
            foreach (var victimId in world.VictimIds)
            {
                requests++;
                var response = await world.Actor.GetAsync(op.Url(victimId));
                if (response.StatusCode != HttpStatusCode.NotFound)
                {
                    problems.Add($"{op} with {victimId}: {(int)response.StatusCode}, expected 404");
                }
                await world.CheckLeakAsync(op, response, [victimId], problems);
            }
        }

        Assert.True(requests > 0);
        Assert.Empty(problems);
    }

    [Fact] // isolation test 2
    public async Task Every_write_with_another_organizations_ids_changes_nothing_of_theirs()
    {
        var world = await World.CreateAsync(_api, db);
        var writes = world.Operations.Where(o => o.Method is "POST" or "PUT" or "PATCH" or "DELETE").ToList();
        Assert.NotEmpty(writes);
        var before = await world.VictimFingerprintAsync();
        var problems = new List<string>();

        foreach (var op in writes)
        {
            // With ids in the path: every victim id. Without: a handful, spread across tables, in the body's id fields.
            var ids = op.GuidParameters.Count > 0 ? world.VictimIds : world.VictimIds.Take(12).ToList();
            foreach (var victimId in ids)
            {
                var response = await world.SendAsync(op, victimId);
                var status = (int)response.StatusCode;
                if (status >= 500)
                {
                    problems.Add($"{op} with {victimId}: {status}");
                }
                else if (op.GuidParameters.Count > 0 && status is not (400 or 404 or 422))
                {
                    problems.Add($"{op} with {victimId}: {status}, expected 404 (or 400/422)");
                }
                await world.CheckLeakAsync(op, response, [victimId, .. world.VictimTenantIds], problems);
            }
        }

        var after = await world.VictimFingerprintAsync();
        foreach (var (table, print) in before)
        {
            if (!after.TryGetValue(table, out var now) || now != print)
            {
                problems.Add($"victim rows changed in {table}: {print} -> {now}");
            }
        }
        problems.AddRange(after.Keys.Except(before.Keys).Select(table => $"victim rows appeared in {table}: {after[table]}"));
        Assert.Empty(problems);
    }

    [Fact] // isolation test 5
    public async Task Every_list_with_any_filter_returns_only_the_organizations_own_rows()
    {
        var world = await World.CreateAsync(_api, db);
        var lists = world.Operations.Where(o => o.Method == "GET" && o.GuidParameters.Count == 0).ToList();
        Assert.NotEmpty(lists);
        var own = await world.ActorIdsAsync();
        var problems = new List<string>();

        foreach (var op in lists)
        {
            foreach (var query in op.QueryVariants(world.VictimSearchTerms))
            {
                var url = op.Url(null) + query;
                var response = await world.Actor.GetAsync(url);
                if (response.StatusCode == HttpStatusCode.BadRequest && query.Length > 0)
                {
                    continue; // a filter value the endpoint rejects shows nothing
                }
                if (response.StatusCode != HttpStatusCode.OK)
                {
                    problems.Add($"GET {url}: {(int)response.StatusCode}");
                    continue;
                }
                var body = await response.Content.ReadAsStringAsync();
                if (world.FindLeak(body, new HashSet<string>()) is { } leak)
                {
                    problems.Add($"GET {url} shows victim data: {leak}");
                }
                foreach (var id in Ids(JsonNode.Parse(body)))
                {
                    if (!own.Contains(id))
                    {
                        problems.Add($"GET {url} returned id {id}, which is not a row of this organization");
                    }
                }
            }
        }
        Assert.Empty(problems);
    }

    [Fact]
    public async Task Every_organization_endpoint_is_in_the_OpenAPI_document()
    {
        var world = await World.CreateAsync(_api, db, provision: false);
        Assert.Empty(world.TenantEndpointsMissingFromDocument);
    }

    /// <summary>Every "id" property anywhere in a response.</summary>
    private static IEnumerable<Guid> Ids(JsonNode? node)
    {
        switch (node)
        {
            case JsonObject o:
                foreach (var (name, value) in o)
                {
                    if (name == "id" && value is JsonValue v && v.TryGetValue<string>(out var s) && Guid.TryParse(s, out var id))
                    {
                        yield return id;
                    }
                    foreach (var inner in Ids(value)) yield return inner;
                }
                break;
            case JsonArray a:
                foreach (var item in a)
                {
                    foreach (var inner in Ids(item)) yield return inner;
                }
                break;
        }
    }

    // ---------------------------------------------------------------------------------------------------------------

    /// <summary>One organization endpoint from the OpenAPI document.</summary>
    private sealed record Operation(string Method, string Path, IReadOnlyList<Parameter> Parameters, JsonElement? BodySchema, JsonElement Document)
    {
        public IReadOnlyList<Parameter> GuidParameters => Parameters.Where(p => p.In == "path" && p.Format == "uuid").ToList();

        public string Url(Guid? victimId)
        {
            var url = Path;
            foreach (var p in Parameters.Where(p => p.In == "path"))
            {
                var value = p.Format == "uuid" ? (victimId ?? Guid.NewGuid()).ToString() : p.Type is "integer" or "number" ? "1" : "probe";
                url = url.Replace("{" + p.Name + "}", Uri.EscapeDataString(value));
            }
            return url;
        }

        /// <summary>"" plus one query string per value of each query parameter (enums, search terms, paging).</summary>
        public IEnumerable<string> QueryVariants(IReadOnlyList<string> searchTerms)
        {
            yield return "";
            foreach (var p in Parameters.Where(p => p.In == "query"))
            {
                IEnumerable<string> values = p.Enum.Count > 0 ? p.Enum
                    : p.Type is "integer" or "number" ? ["1", "2", "1000"]
                    : p.Type == "boolean" ? ["true", "false"]
                    : p.Format == "uuid" ? [Guid.NewGuid().ToString()]
                    : ["probe", .. searchTerms];
                foreach (var value in values)
                {
                    yield return $"?{Uri.EscapeDataString(p.Name)}={Uri.EscapeDataString(value)}";
                }
            }
        }

        public override string ToString() => $"{Method} {Path}";
    }

    private sealed record Parameter(string Name, string In, string? Type, string? Format, IReadOnlyList<string> Enum);

    /// <summary>The actor, the victims, their ids and fingerprints, and the operations to probe.</summary>
    private sealed partial class World
    {
        private readonly ApiFactory _api;
        private readonly SqlServerFixture _db;
        private int _rotation;

        private World(ApiFactory api, SqlServerFixture db)
        {
            _api = api;
            _db = db;
        }

        public HttpClient Actor { get; private set; } = null!;
        public Guid ActorTenantId { get; private set; }
        public List<Guid> VictimTenantIds { get; } = [];
        public List<Guid> VictimIds { get; } = [];
        public List<string> VictimSearchTerms { get; } = [];
        public List<string> VictimStrings { get; } = [];
        public List<Operation> Operations { get; } = [];
        public List<string> TenantEndpointsMissingFromDocument { get; } = [];

        public static async Task<World> CreateAsync(ApiFactory api, SqlServerFixture db, bool provision = true)
        {
            var world = new World(api, db);
            _ = api.Client(); // builds the host (and seeds the platform catalog)
            if (provision)
            {
                await world.ProvisionAsync();
            }
            await world.ReadDocumentAsync();
            return world;
        }

        private async Task ProvisionAsync()
        {
            var id = Guid.NewGuid().ToString("N")[..10];
            var (actor, actorOwner, _) = await ProvisionOrganizationAsync($"Isolation Actor {id}", $"iso-a-{id}", "Enterprise");
            var (victim, _, victimEmail) = await ProvisionOrganizationAsync($"Isolation Victim {id}", $"iso-v-{id}", "FreeTrial");
            ActorTenantId = actor.TenantId;

            // The owner's token, issued directly: these tests probe tenant isolation, not sign-in (covered elsewhere).
            var token = _api.Services.GetRequiredService<IAccessTokenIssuer>().Issue(
                new AccessTokenRequest(actorOwner, actor.TenantId, actor.OwnerMembershipId, 1, Guid.NewGuid(), MfaUsed: true));
            Actor = _api.Client();
            Actor.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.Token);

            VictimTenantIds.AddRange([_db.BetaId, victim.TenantId]);
            foreach (var tenantId in VictimTenantIds)
            {
                VictimIds.Add(tenantId);
                VictimIds.AddRange(await IdsAsync(tenantId, perTable: 1));
            }
            VictimSearchTerms.AddRange([$"Isolation Victim {id}", $"iso-v-{id}", victimEmail, "Beta Builders"]);
            VictimStrings.AddRange(VictimIds.Select(v => v.ToString()));
            VictimStrings.AddRange(VictimSearchTerms);
        }

        private async Task<(ProvisionedTenant Tenant, Guid OwnerAccountId, string OwnerEmail)> ProvisionOrganizationAsync(string name, string slug, string plan)
        {
            var email = $"owner-{Guid.NewGuid():N}@example.com";
            var account = new UserAccount(email, null, "en");
            account.ConfirmEmail();
            await using (var platform = _db.NewPlatformContext())
            {
                platform.UserAccounts.Add(account);
                await platform.SaveChangesAsync();
            }

            await using var scope = _api.Services.CreateAsyncScope();
            scope.ServiceProvider.GetRequiredService<ITenantContextSetter>().SetPlatformScope();
            var tenant = await scope.ServiceProvider.GetRequiredService<ITenantProvisioningService>().ProvisionAsync(
                new ProvisionTenantRequest(name, slug, "Restaurant", "SA", "SAR", "en", "Asia/Riyadh", account.Id, "Owner", plan));
            return (tenant, account.Id, email);
        }

        private async Task ReadDocumentAsync()
        {
            var json = await _api.Client().GetStringAsync("/openapi/v1.json");
            var document = JsonDocument.Parse(json).RootElement;

            // Organization endpoints, from the endpoint metadata (RequirePermission / RequireMember).
            var tenantRoutes = _api.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
                .Where(e => e.IsTenantEndpoint())
                .SelectMany(e => (e.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods ?? []).Select(m => (Method: m, Path: Normalize(e.RoutePattern.RawText!))))
                .ToHashSet();

            var documented = new HashSet<(string, string)>();
            foreach (var path in document.GetProperty("paths").EnumerateObject())
            {
                foreach (var operation in path.Value.EnumerateObject().Where(o => o.Name is "get" or "post" or "put" or "patch" or "delete"))
                {
                    var method = operation.Name.ToUpperInvariant();
                    var key = (method, Normalize(path.Name));
                    documented.Add(key);
                    if (!tenantRoutes.Contains(key)) continue;

                    var parameters = new List<Parameter>();
                    foreach (var source in new[] { path.Value, operation.Value })
                    {
                        if (!source.TryGetProperty("parameters", out var list)) continue;
                        foreach (var p in list.EnumerateArray())
                        {
                            var schema = Resolve(document, p.TryGetProperty("schema", out var s) ? s : default);
                            parameters.Add(new Parameter(p.GetProperty("name").GetString()!, p.GetProperty("in").GetString()!,
                                TypeOf(schema), schema.ValueKind == JsonValueKind.Object && schema.TryGetProperty("format", out var f) ? f.GetString() : null,
                                EnumOf(document, schema)));
                        }
                    }
                    JsonElement? body = operation.Value.TryGetProperty("requestBody", out var rb)
                        && rb.TryGetProperty("content", out var content)
                        && content.TryGetProperty("application/json", out var media)
                        && media.TryGetProperty("schema", out var bodySchema) ? bodySchema : null;
                    Operations.Add(new Operation(method, path.Name.TrimEnd('/') is { Length: > 0 } p2 ? p2 : path.Name, parameters, body, document));
                }
            }
            TenantEndpointsMissingFromDocument.AddRange(tenantRoutes.Where(r => !documented.Contains(r)).Select(r => $"{r.Method} {r.Path}"));
        }

        public async Task<HttpResponseMessage> SendAsync(Operation op, Guid victimId)
        {
            var request = new HttpRequestMessage(new HttpMethod(op.Method), op.Url(victimId));
            if (op.Method != "DELETE")
            {
                var body = op.BodySchema is { } schema ? Sample(op.Document, schema, victimId, 0) : null;
                var obj = body as JsonObject ?? new JsonObject();
                obj["tenantId"] = VictimTenantIds[_rotation++ % VictimTenantIds.Count].ToString(); // must be ignored
                request.Content = new StringContent(obj.ToJsonString(), Encoding.UTF8, "application/json");
            }
            return await Actor.SendAsync(request);
        }

        public async Task CheckLeakAsync(Operation op, HttpResponseMessage response, IReadOnlyCollection<Guid> sent, List<string> problems)
        {
            var body = await response.Content.ReadAsStringAsync();
            if (FindLeak(body, sent.Select(s => s.ToString()).ToHashSet(StringComparer.OrdinalIgnoreCase)) is { } leak)
            {
                problems.Add($"{op} ({(int)response.StatusCode}) shows victim data: {leak}");
            }
        }

        /// <summary>The first victim id, name, slug or email in the text, other than what the request itself sent.</summary>
        public string? FindLeak(string body, IReadOnlySet<string> sent) =>
            VictimStrings.FirstOrDefault(v => !sent.Contains(v) && body.Contains(v, StringComparison.OrdinalIgnoreCase));

        public async Task<HashSet<Guid>> ActorIdsAsync() => (await IdsAsync(ActorTenantId, perTable: null)).ToHashSet();

        /// <summary>Row count and checksum of every victim row, per table (tenant and platform tables with a TenantId).</summary>
        public async Task<Dictionary<string, string>> VictimFingerprintAsync()
        {
            var prints = new Dictionary<string, string>();
            foreach (var tenantId in VictimTenantIds)
            {
                await using var connection = await OpenAsAsync(tenantId);
                foreach (var table in await TablesAsync(connection, needsId: false))
                {
                    await using var command = new SqlCommand(
                        $"SELECT COUNT_BIG(*), CHECKSUM_AGG(BINARY_CHECKSUM(*)) FROM {table} WHERE [TenantId] = @t;", connection);
                    command.Parameters.AddWithValue("@t", tenantId);
                    await using var reader = await command.ExecuteReaderAsync();
                    await reader.ReadAsync();
                    var count = reader.GetInt64(0);
                    if (count > 0)
                    {
                        prints[$"{table}@{tenantId}"] = $"{count} rows, checksum {(reader.IsDBNull(1) ? 0 : reader.GetInt32(1))}";
                    }
                }
            }
            return prints;
        }

        private async Task<List<Guid>> IdsAsync(Guid tenantId, int? perTable)
        {
            var ids = new List<Guid>();
            await using var connection = await OpenAsAsync(tenantId);
            foreach (var table in await TablesAsync(connection, needsId: true))
            {
                var top = perTable is { } n ? $"TOP ({n})" : "";
                await using var command = new SqlCommand($"SELECT {top} [Id] FROM {table} WHERE [TenantId] = @t ORDER BY [Id];", connection);
                command.Parameters.AddWithValue("@t", tenantId);
                await using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync()) ids.Add(reader.GetGuid(0));
            }
            return ids.Distinct().ToList();
        }

        /// <summary>An admin connection with the session context set, so row-level security shows that tenant's rows.</summary>
        private async Task<SqlConnection> OpenAsAsync(Guid tenantId)
        {
            var connection = new SqlConnection(_db.AdminConnectionString);
            await connection.OpenAsync();
            await using var command = new SqlCommand("EXEC sp_set_session_context @key = N'TenantId', @value = @t;", connection);
            command.Parameters.AddWithValue("@t", tenantId);
            await command.ExecuteNonQueryAsync();
            return connection;
        }

        private static async Task<List<string>> TablesAsync(SqlConnection connection, bool needsId)
        {
            var sql = """
                SELECT QUOTENAME(s.name) + '.' + QUOTENAME(t.name)
                FROM sys.tables t JOIN sys.schemas s ON s.schema_id = t.schema_id
                WHERE EXISTS (SELECT 1 FROM sys.columns c WHERE c.object_id = t.object_id AND c.name = 'TenantId')
                """ + (needsId ? """
                  AND EXISTS (SELECT 1 FROM sys.columns c JOIN sys.types ty ON ty.user_type_id = c.user_type_id
                              WHERE c.object_id = t.object_id AND c.name = 'Id' AND ty.name = 'uniqueidentifier')
                """ : "") + " ORDER BY 1;";
            var tables = new List<string>();
            await using var command = new SqlCommand(sql, connection);
            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync()) tables.Add(reader.GetString(0));
            return tables;
        }

        /// <summary>A request body from the schema: every id field carries a victim id, strings are plain probes.</summary>
        private static JsonNode? Sample(JsonElement document, JsonElement schema, Guid victimId, int depth)
        {
            schema = Resolve(document, schema);
            if (depth > 6 || schema.ValueKind != JsonValueKind.Object) return null;

            foreach (var combinator in new[] { "oneOf", "anyOf", "allOf" })
            {
                if (schema.TryGetProperty(combinator, out var options))
                {
                    var option = options.EnumerateArray().FirstOrDefault(o => TypeOf(Resolve(document, o)) != "null");
                    return option.ValueKind == JsonValueKind.Undefined ? null : Sample(document, option, victimId, depth + 1);
                }
            }
            var values = EnumOf(document, schema);
            if (values.Count > 0) return JsonValue.Create(values[0]);

            var format = schema.TryGetProperty("format", out var f) ? f.GetString() : null;
            switch (TypeOf(schema))
            {
                case "object" or null when schema.TryGetProperty("properties", out var properties):
                    var obj = new JsonObject();
                    foreach (var property in properties.EnumerateObject())
                    {
                        obj[property.Name] = Sample(document, property.Value, victimId, depth + 1);
                    }
                    return obj;
                case "object":
                    return new JsonObject();
                case "array":
                    return schema.TryGetProperty("items", out var items) ? new JsonArray(Sample(document, items, victimId, depth + 1)) : new JsonArray();
                case "string":
                    return format switch
                    {
                        "uuid" => JsonValue.Create(victimId.ToString()),
                        "email" => JsonValue.Create("probe@example.com"),
                        "date-time" => JsonValue.Create(DateTime.UtcNow.ToString("O")),
                        "date" => JsonValue.Create(DateTime.UtcNow.ToString("yyyy-MM-dd")),
                        _ => JsonValue.Create("Probe"),
                    };
                case "integer" or "number":
                    return JsonValue.Create(1);
                case "boolean":
                    return JsonValue.Create(true);
                default:
                    return null;
            }
        }

        private static JsonElement Resolve(JsonElement document, JsonElement schema)
        {
            for (var i = 0; i < 10 && schema.ValueKind == JsonValueKind.Object && schema.TryGetProperty("$ref", out var reference); i++)
            {
                var target = document;
                foreach (var part in reference.GetString()!.TrimStart('#', '/').Split('/'))
                {
                    target = target.GetProperty(part.Replace("~1", "/").Replace("~0", "~"));
                }
                schema = target;
            }
            return schema;
        }

        /// <summary>The schema's type, ignoring "null" in OpenAPI 3.1 type arrays.</summary>
        private static string? TypeOf(JsonElement schema)
        {
            if (schema.ValueKind != JsonValueKind.Object || !schema.TryGetProperty("type", out var type)) return null;
            return type.ValueKind == JsonValueKind.Array
                ? type.EnumerateArray().Select(t => t.GetString()).FirstOrDefault(t => t != "null")
                : type.GetString();
        }

        private static IReadOnlyList<string> EnumOf(JsonElement document, JsonElement schema)
        {
            schema = Resolve(document, schema);
            if (schema.ValueKind == JsonValueKind.Object && schema.TryGetProperty("enum", out var list))
            {
                return list.EnumerateArray().Where(v => v.ValueKind is JsonValueKind.String or JsonValueKind.Number).Select(v => v.ToString()).ToList();
            }
            foreach (var combinator in new[] { "oneOf", "anyOf", "allOf" })
            {
                if (schema.ValueKind == JsonValueKind.Object && schema.TryGetProperty(combinator, out var options))
                {
                    foreach (var option in options.EnumerateArray())
                    {
                        if (EnumOf(document, option) is { Count: > 0 } found) return found;
                    }
                }
            }
            return [];
        }

        /// <summary>"/api/v1/members/{id:guid}/roles" and "/api/v1/members/{id}/roles" are the same route.</summary>
        private static string Normalize(string path)
        {
            var normalized = RouteConstraint().Replace(path, "{$1}").TrimEnd('/');
            return normalized.Length == 0 ? "/" : normalized.ToLowerInvariant();
        }

        [GeneratedRegex(@"\{\*?(\w+)(?::[^}]*)?\??\}")]
        private static partial Regex RouteConstraint();
    }
}
