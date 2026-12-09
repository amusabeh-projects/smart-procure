using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using SmartProcure.Domain.Common;
using SmartProcure.Domain.Platform;
using SmartProcure.Domain.Processes;

namespace SmartProcure.Persistence.Provisioning;

/// <summary>
/// The JSON shape of platform.IndustryTemplates.Payload: what a new tenant starts with. System units are always
/// copied from ref.SystemUnits; the template adds industry units, categories, roles, workflows, request types,
/// numbering sequences and settings. Names are given in English and Arabic.
/// </summary>
public sealed record TemplatePayload(
    IReadOnlyList<TemplateUnit> Units,
    IReadOnlyList<TemplateCategory> Categories,
    IReadOnlyList<TemplateRole> Roles,
    IReadOnlyList<TemplateWorkflow> Workflows,
    IReadOnlyList<TemplateRequestType> RequestTypes,
    IReadOnlyList<TemplateSequence> Sequences,
    IReadOnlyDictionary<string, JsonElement> Settings)
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    };

    public static TemplatePayload Parse(string json) =>
        JsonSerializer.Deserialize<TemplatePayload>(json, Json) ?? throw new DomainException("template.empty", "The template is empty.");

    /// <summary>Checks every cross-reference, so a broken template fails when it is loaded, not halfway through provisioning.</summary>
    public void Validate()
    {
        var roles = Roles.Select(r => r.Code).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var workflows = Workflows.Select(w => w.Code).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var sequences = Sequences.Select(s => s.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var problems = new List<string>();

        if (Roles.Count(r => r.Owner) != 1) problems.Add("exactly one role must be the owner role");
        foreach (var role in Roles)
        {
            problems.AddRange(role.Permissions.Where(p => ExpandPermission(p).Count == 0).Select(p => $"role {role.Code}: no permission matches '{p}'"));
        }
        foreach (var stage in Workflows.SelectMany(w => w.Stages.Select(s => (w.Code, s))))
        {
            if (stage.s.Approvers.Count == 0) problems.Add($"workflow {stage.Code}: a stage has no approvers");
            problems.AddRange(stage.s.Approvers.Where(a => a.Role is { } r && !roles.Contains(r)).Select(a => $"workflow {stage.Code}: unknown role {a.Role}"));
        }
        foreach (var type in RequestTypes)
        {
            if (!workflows.Contains(type.Workflow)) problems.Add($"request type {type.Code}: unknown workflow {type.Workflow}");
            if (!sequences.Contains(type.Sequence)) problems.Add($"request type {type.Code}: unknown sequence {type.Sequence}");
        }
        foreach (var key in typeof(DocumentNumberKeys).GetFields(BindingFlags.Public | BindingFlags.Static).Select(f => (string)f.GetRawConstantValue()!))
        {
            if (!sequences.Contains(key)) problems.Add($"missing standard sequence {key}");
        }
        if (problems.Count > 0)
        {
            throw new DomainException("template.invalid", "Invalid template: " + string.Join("; ", problems) + ".");
        }
    }

    /// <summary>"*" = every tenant permission, "Procurement.*" = every permission of that module, otherwise an exact code.</summary>
    public static IReadOnlyList<string> ExpandPermission(string pattern)
    {
        var tenantPermissions = PlatformCatalog.AllPermissions.Where(p => !PlatformCatalog.IsPlatformPermission(p));
        if (pattern == "*") return tenantPermissions.ToList();
        if (pattern.EndsWith(".*", StringComparison.Ordinal))
        {
            var prefix = pattern[..^1];
            return tenantPermissions.Where(p => p.StartsWith(prefix, StringComparison.Ordinal)).ToList();
        }
        return tenantPermissions.Contains(pattern) ? [pattern] : [];
    }
}

public sealed record TemplateUnit(string Code, string En, string Ar, UnitDimension Dimension);

public sealed record TemplateCategory(string Code, string En, string Ar, IReadOnlyList<TemplateCategory>? Children);

public sealed record TemplateRole(string Code, string En, string Ar, IReadOnlyList<string> Permissions, bool Owner = false);

public sealed record TemplateWorkflow(string Code, string En, string Ar, WorkflowAppliesTo AppliesTo, IReadOnlyList<TemplateStage> Stages);

public sealed record TemplateStage(string En, string Ar, StageMode Mode, IReadOnlyList<TemplateApprover> Approvers, int? RequiredApprovals = null, int? SlaHours = null);

public sealed record TemplateApprover(ApproverRuleType Type, string? Role = null);

public enum TemplateBehavior
{
    Purchase,
    StockIssue,
    Service,
}

public sealed record TemplateRequestType(string Code, string En, string Ar, string? Icon, TemplateBehavior Behavior, string Workflow, string Sequence)
{
    public RequestTypeBehavior ToBehavior() => Behavior switch
    {
        TemplateBehavior.Purchase => RequestTypeBehavior.Purchase,
        TemplateBehavior.StockIssue => RequestTypeBehavior.StockIssue,
        _ => RequestTypeBehavior.Service,
    };
}

public sealed record TemplateSequence(string Key, string Prefix, string Pattern, SequenceResetPolicy Reset);
