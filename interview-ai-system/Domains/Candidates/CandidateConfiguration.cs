using Microsoft.EntityFrameworkCore.Metadata.Builders;
using scommon;
using InterviewAI.Utils.Constants;

namespace InterviewAI.Domains.Candidates;

public class CandidateConfiguration : BaseConfiguration<Candidate>
{
    public override void Map(EntityTypeBuilder<Candidate> model)
    {
        model.Property(m => m.FirstName).HasMaxLength(100).IsRequired();
        model.Property(m => m.LastName).HasMaxLength(100).IsRequired();
        model.Property(m => m.Email).HasMaxLength(256).IsRequired();
        model.Property(m => m.Phone).HasMaxLength(20);
        model.Property(m => m.Position).HasMaxLength(200).IsRequired();
        model.Property(m => m.Resume).HasMaxLength(4000);

        base.Map(model);
    }

    public override string GetSchemaName()
    {
        return SchemaConstants.CANDIDATE_SCHEMA_NAME;
    }

    public override string GetTableName()
    {
        return nameof(Candidate);
    }
}
