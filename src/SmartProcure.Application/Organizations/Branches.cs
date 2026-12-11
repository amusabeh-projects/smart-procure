using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SmartProcure.Application.Abstractions;
using SmartProcure.Application.Messaging;
using SmartProcure.Domain.Common;
using SmartProcure.Domain.Organizations;
using SmartProcure.Domain.Platform;

namespace SmartProcure.Application.Organizations;

// A thin vertical slice that exercises the whole tenancy path end to end.
// Full organization management arrives in Phase 4.

public sealed record BranchDto(Guid Id, string Code, string Name, bool IsActive);

public sealed record ListBranchesQuery(string Language) : IQuery<IReadOnlyList<BranchDto>>;

public sealed class ListBranchesHandler(IAppDbContext db, IDataScope scope) : IQueryHandler<ListBranchesQuery, IReadOnlyList<BranchDto>>
{
    public async Task<IReadOnlyList<BranchDto>> HandleAsync(ListBranchesQuery query, CancellationToken ct)
    {
        // No TenantId filter here on purpose: the global query filter and RLS supply it. The data scope narrows it further.
        var visible = scope.For(PlatformCatalog.Permissions.OrganizationBranchView);
        var branches = db.Branches.AsNoTracking();
        if (!visible.All)
        {
            var ids = visible.Branches.ToList();
            branches = branches.Where(b => ids.Contains(b.Id));
        }
        var rows = await branches.OrderBy(b => b.Code).ToListAsync(ct);
        return rows.Select(b => new BranchDto(b.Id, b.Code, b.Name.Get(query.Language), b.IsActive)).ToList();
    }
}

public sealed record CreateBranchCommand(string Code, string NameEn, string? NameAr) : ICommand<Guid>;

public sealed class CreateBranchValidator : AbstractValidator<CreateBranchCommand>
{
    public CreateBranchValidator()
    {
        RuleFor(c => c.Code).NotEmpty().MaximumLength(20).Matches("^[A-Za-z0-9_-]+$");
        RuleFor(c => c.NameEn).NotEmpty().MaximumLength(200);
        RuleFor(c => c.NameAr).MaximumLength(200);
    }
}

public sealed class CreateBranchHandler(IAppDbContext db, IDataScope scope) : ICommandHandler<CreateBranchCommand, Guid>
{
    public async Task<Guid> HandleAsync(CreateBranchCommand command, CancellationToken ct)
    {
        scope.EnsureOrganizationWide(PlatformCatalog.Permissions.OrganizationBranchManage); // a branch manager cannot add branches
        var code = command.Code.Trim().ToUpperInvariant();
        if (await db.Branches.AnyAsync(b => b.Code == code, ct))
        {
            throw new DomainException("branch.duplicate-code", $"A branch with code {code} already exists.");
        }

        var branch = new Branch(code, BranchNames.Of(command.NameEn, command.NameAr));
        db.Branches.Add(branch); // TenantId is stamped by the persistence write guard
        await db.SaveChangesAsync(ct);
        return branch.Id;
    }
}

/// <summary>Renames a branch. Branch managers may rename only the branches in their scope (isolation test 16).</summary>
public sealed record RenameBranchCommand(Guid Id, string NameEn, string? NameAr) : ICommand<bool>;

public sealed class RenameBranchValidator : AbstractValidator<RenameBranchCommand>
{
    public RenameBranchValidator()
    {
        RuleFor(c => c.NameEn).NotEmpty().MaximumLength(200);
        RuleFor(c => c.NameAr).MaximumLength(200);
    }
}

public sealed class RenameBranchHandler(IAppDbContext db, IDataScope scope) : ICommandHandler<RenameBranchCommand, bool>
{
    public async Task<bool> HandleAsync(RenameBranchCommand command, CancellationToken ct)
    {
        // Another tenant's branch is simply not found (404); one of ours outside the scope is refused (403).
        var branch = await db.Branches.SingleOrDefaultAsync(b => b.Id == command.Id, ct);
        if (branch is null)
        {
            return false;
        }
        scope.EnsureCovers(PlatformCatalog.Permissions.OrganizationBranchManage, branchId: branch.Id);
        branch.Rename(BranchNames.Of(command.NameEn, command.NameAr));
        await db.SaveChangesAsync(ct);
        return true;
    }
}

internal static class BranchNames
{
    public static TranslatedText Of(string english, string? arabic)
    {
        var names = new Dictionary<string, string> { ["en"] = english.Trim() };
        if (!string.IsNullOrWhiteSpace(arabic)) names["ar"] = arabic.Trim();
        return new TranslatedText(names);
    }
}
