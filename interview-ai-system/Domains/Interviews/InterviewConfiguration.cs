using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using scommon;
using InterviewAI.Utils.Constants;

namespace InterviewAI.Domains.Interviews;

public class InterviewConfiguration : BaseConfiguration<Interview>
{
    public override void Map(EntityTypeBuilder<Interview> model)
    {
        model.Property(m => m.Status).IsRequired();
        model.Property(m => m.CurrentQuestionIndex).IsRequired();
        model.Property(m => m.OverallScore).HasPrecision(5, 2);
        model.Property(m => m.AnalysisReport).HasMaxLength(4000);
        model.Property(m => m.Notes).HasMaxLength(2000);

        model.HasOne(m => m.Candidate)
            .WithMany(c => c.Interviews)
            .HasForeignKey(m => m.CandidateId)
            .OnDelete(DeleteBehavior.Cascade);

        base.Map(model);
    }

    public override string GetSchemaName()
    {
        return SchemaConstants.INTERVIEW_SCHEMA_NAME;
    }

    public override string GetTableName()
    {
        return nameof(Interview);
    }
}

public class InterviewMessageConfiguration : BaseConfiguration<InterviewMessage>
{
    public override void Map(EntityTypeBuilder<InterviewMessage> model)
    {
        model.Property(m => m.Sender).HasMaxLength(100).IsRequired();
        model.Property(m => m.Content).HasMaxLength(4000).IsRequired();
        model.Property(m => m.MessageType).IsRequired();
        model.Property(m => m.Timestamp).IsRequired();

        model.HasOne(m => m.Interview)
            .WithMany(i => i.Messages)
            .HasForeignKey(m => m.InterviewId)
            .OnDelete(DeleteBehavior.Cascade);

        base.Map(model);
    }

    public override string GetSchemaName()
    {
        return SchemaConstants.INTERVIEW_SCHEMA_NAME;
    }

    public override string GetTableName()
    {
        return nameof(InterviewMessage);
    }
}
