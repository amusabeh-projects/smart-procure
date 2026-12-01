using SmartProcure.Domain.Common;
using SmartProcure.Domain.Processes;

namespace SmartProcure.Domain.Tests;

public class WorkflowTests
{
    private static WorkflowVersion Draft() => new(Guid.NewGuid(), 1);

    [Fact]
    public void Cannot_publish_without_stages_or_with_a_stage_without_approvers()
    {
        var workflow = Draft();
        Assert.Equal("workflow.no-stages", Assert.Throws<DomainException>(() => workflow.Publish(DateTime.UtcNow)).Code);

        workflow.AddStage(TranslatedText.Of("en", "Manager"), StageMode.Sequential);
        Assert.Equal("workflow.no-approvers", Assert.Throws<DomainException>(() => workflow.Publish(DateTime.UtcNow)).Code);

        workflow.AddApprover(1, ApproverRuleType.RequesterManager);
        workflow.Publish(DateTime.UtcNow);
        Assert.Equal(VersionStatus.Published, workflow.Status);
    }

    [Fact]
    public void Published_version_is_immutable_and_can_only_be_retired()
    {
        var workflow = Draft();
        workflow.AddStage(TranslatedText.Of("en", "Manager"), StageMode.Sequential);
        workflow.AddApprover(1, ApproverRuleType.RequesterManager);
        workflow.Publish(DateTime.UtcNow);

        Assert.Throws<DomainException>(() => workflow.AddStage(TranslatedText.Of("en", "More"), StageMode.Sequential));
        Assert.Throws<DomainException>(() => workflow.AddApprover(1, ApproverRuleType.DepartmentHead));
        Assert.Throws<DomainException>(() => workflow.SetReturnBehavior(ReturnBehavior.Resume));

        workflow.Retire();
        Assert.Equal(VersionStatus.Retired, workflow.Status);
        Assert.Throws<DomainException>(() => workflow.Retire());
    }

    [Fact]
    public void Stages_are_numbered_in_order_and_default_to_restart_on_return()
    {
        var workflow = Draft();
        workflow.AddStage(TranslatedText.Of("en", "Manager"), StageMode.Sequential);
        workflow.AddStage(TranslatedText.Of("en", "Finance"), StageMode.ParallelAny);
        Assert.Equal(new[] { 1, 2 }, workflow.Stages.Select(s => s.StageNo));
        Assert.Equal(ReturnBehavior.Restart, workflow.ReturnBehavior);
    }

    [Theory]
    [InlineData(StageMode.ParallelNofM, null)]
    [InlineData(StageMode.ParallelNofM, 0)]
    [InlineData(StageMode.Sequential, 2)]
    public void Required_approvals_only_for_n_of_m(StageMode mode, int? required)
    {
        Assert.Throws<DomainException>(() => Draft().AddStage(TranslatedText.Of("en", "S"), mode, required));
    }

    [Theory]
    [InlineData(ApproverRuleType.User, false, false)]
    [InlineData(ApproverRuleType.Role, true, false)]
    [InlineData(ApproverRuleType.RequesterManager, false, true)]
    public void Approver_rules_need_the_right_target(ApproverRuleType type, bool withUser, bool withRole)
    {
        var workflow = Draft();
        workflow.AddStage(TranslatedText.Of("en", "S"), StageMode.Sequential);
        Assert.Throws<DomainException>(() =>
            workflow.AddApprover(1, type, withUser ? Guid.NewGuid() : null, withRole ? Guid.NewGuid() : null));
    }

    [Fact]
    public void Conditions_must_be_valid_json()
    {
        var workflow = Draft();
        workflow.AddStage(TranslatedText.Of("en", "S"), StageMode.Sequential);
        Assert.Throws<DomainException>(() => workflow.SetCondition(1, "{not json"));
        workflow.SetCondition(1, """{"field":"totalBase","op":"gte","value":1000}""");
        Assert.NotNull(workflow.Stages[0].Condition);
        workflow.SetCondition(1, null);
        Assert.Null(workflow.Stages[0].Condition);
    }
}

public class RequestTypeTests
{
    [Fact]
    public void Version_publishes_only_with_its_published_workflow()
    {
        var workflow = new WorkflowVersion(Guid.NewGuid(), 1);
        workflow.AddStage(TranslatedText.Of("en", "Manager"), StageMode.Sequential);
        workflow.AddApprover(1, ApproverRuleType.RequesterManager);

        var type = new RequestType("it-equipment", TranslatedText.Of("en", "IT equipment"));
        var version = new RequestTypeVersion(type.Id, 1, RequestTypeBehavior.Purchase, workflow.Id, "req-it");
        Assert.Equal("REQ-IT", version.NumberingSequenceKey);

        Assert.Throws<DomainException>(() => version.Publish(workflow, DateTime.UtcNow)); // workflow still draft
        Assert.Throws<DomainException>(() => type.UseVersion(version));                  // version still draft

        workflow.Publish(DateTime.UtcNow);
        version.Publish(workflow, DateTime.UtcNow);
        type.UseVersion(version);
        Assert.Equal(version.Id, type.CurrentVersionId);
        Assert.Throws<DomainException>(() => version.Configure(RequestTypeBehavior.StockIssue, workflow.Id, null, "REQ"));
    }

    [Theory]
    [InlineData(false, false, true, false, false)] // creates a PO without items
    [InlineData(true, false, false, true, true)]   // service-only that issues stock
    public void Behavior_combinations_are_validated(bool items, bool supplier, bool po, bool issue, bool serviceOnly)
    {
        Assert.Throws<DomainException>(() => new RequestTypeBehavior(items, supplier, po, issue, serviceOnly).Validate());
    }

    [Fact]
    public void Custom_field_codes_and_owners_are_validated()
    {
        Assert.Throws<DomainException>(() => new CustomFieldDefinition(
            CustomFieldOwnerType.Product, null, CustomFieldLevel.Header, "1bad", TranslatedText.Of("en", "x"), CustomFieldDataType.Text, false, 0));
        Assert.Throws<DomainException>(() => new CustomFieldDefinition(
            CustomFieldOwnerType.RequestTypeVersion, null, CustomFieldLevel.Line, "COLOR", TranslatedText.Of("en", "Color"), CustomFieldDataType.Text, false, 0));

        var field = new CustomFieldDefinition(
            CustomFieldOwnerType.Product, null, CustomFieldLevel.Header, "shelf_life_days", TranslatedText.Of("en", "Shelf life"), CustomFieldDataType.Number, false, 1);
        Assert.Equal("SHELF_LIFE_DAYS", field.Code);
        Assert.Throws<DomainException>(() => field.SetOptions("""[{"value":"A"}]"""));
    }
}

public class DocumentSequenceTests
{
    [Fact]
    public void Formats_prefix_year_and_padded_number()
    {
        var sequence = new DocumentSequence("po", null, "po", "{PREFIX}-{YYYY}-{00000}", SequenceResetPolicy.Yearly, 2026);
        Assert.Equal("PO-2026-00042", sequence.Format(42, new DateOnly(2026, 3, 1)));
        Assert.Equal(2026, sequence.CurrentPeriod);
    }

    [Fact]
    public void Never_reset_sequences_use_period_zero()
    {
        var sequence = new DocumentSequence("REQ", Guid.NewGuid(), "R", "{PREFIX}{YY}{MM}-{0000}", SequenceResetPolicy.Never, 2026);
        Assert.Equal(0, sequence.CurrentPeriod);
        Assert.Equal("R2611-0007", sequence.Format(7, new DateOnly(2026, 11, 30)));
        Assert.Throws<DomainException>(() => new DocumentSequence("X", null, "X", "{PREFIX}-no-number", SequenceResetPolicy.Never, 0));
    }
}
