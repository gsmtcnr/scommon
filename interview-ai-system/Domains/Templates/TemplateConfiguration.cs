using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using scommon;
using InterviewAI.Utils.Constants;

namespace InterviewAI.Domains.Templates;

public class InterviewTemplateConfiguration : BaseConfiguration<InterviewTemplate>
{
    public override void Map(EntityTypeBuilder<InterviewTemplate> model)
    {
        model.Property(m => m.Name).HasMaxLength(200).IsRequired();
        model.Property(m => m.Description).HasMaxLength(1000);
        model.Property(m => m.Position).HasMaxLength(200).IsRequired();
        model.Property(m => m.IsActive).IsRequired();

        base.Map(model);
    }

    public override string GetSchemaName()
    {
        return SchemaConstants.TEMPLATE_SCHEMA_NAME;
    }

    public override string GetTableName()
    {
        return nameof(InterviewTemplate);
    }
}

public class TemplateQuestionConfiguration : BaseConfiguration<TemplateQuestion>
{
    public override void Map(EntityTypeBuilder<TemplateQuestion> model)
    {
        model.Property(m => m.QuestionText).HasMaxLength(1000).IsRequired();
        model.Property(m => m.OrderIndex).IsRequired();
        model.Property(m => m.Category).IsRequired();
        model.Property(m => m.ExpectedAnswerKeywords).HasMaxLength(500);

        model.HasOne(m => m.Template)
            .WithMany(t => t.Questions)
            .HasForeignKey(m => m.TemplateId)
            .OnDelete(DeleteBehavior.Cascade);

        base.Map(model);
    }

    public override string GetSchemaName()
    {
        return SchemaConstants.TEMPLATE_SCHEMA_NAME;
    }

    public override string GetTableName()
    {
        return nameof(TemplateQuestion);
    }
}
