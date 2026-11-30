using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SmartProcure.Application.Abstractions;
using SmartProcure.Application.Messaging;
using SmartProcure.Domain.Common;
using SmartProcure.Domain.Organizations;

namespace SmartProcure.Application.Organizations;

// A thin vertical slice that exercises the whole tenancy path end to end.
// Full organization management arrives in Phase 4.

public sealed record BranchDto(Guid Id, string Code, string Name, bool IsActive);

public sealed record ListBranchesQuery(string Language) : IQuery<IReadOnlyList<BranchDto>>;

public sealed class ListBranchesHandler(IAppDbContext db) : IQueryHandler<ListBranchesQuery, IReadOnlyList<BranchDto>>
{
    public async Task<IReadOnlyList<BranchDto>> HandleAsync(ListBranchesQuery query, CancellationToken ct)
    {
        // No TenantId filter here on purpose: the global query filter and RLS supply it.
        var branches = await db.Branches.AsNoTracking().OrderBy(b => b.Code).ToListAsync(ct);
        return branches.Select(b => new BranchDto(b.Id, b.Code, b.Name.Get(query.Language), b.IsActive)).ToList();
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

public sealed class CreateBranchHandler(IAppDbContext db) : ICommandHandler<CreateBranchCommand, Guid>
{
    public async Task<Guid> HandleAsync(CreateBranchCommand command, CancellationToken ct)
    {
        var code = command.Code.Trim().ToUpperInvariant();
        if (await db.Branches.AnyAsync(b => b.Code == code, ct))
        {
            throw new DomainException("branch.duplicate-code", $"A branch with code {code} already exists.");
        }

        var names = new Dictionary<string, string> { ["en"] = command.NameEn };
        if (!string.IsNullOrWhiteSpace(command.NameAr)) names["ar"] = command.NameAr;

        var branch = new Branch(code, new TranslatedText(names));
        db.Branches.Add(branch); // TenantId is stamped by the persistence write guard
        await db.SaveChangesAsync(ct);
        return branch.Id;
    }
}
