using CarbonIT.Helpdesk.Domain.Admin;
using CarbonIT.Helpdesk.Domain.Conversations;
using CarbonIT.Helpdesk.Domain.Incentives;
using CarbonIT.Helpdesk.Domain.Indexing;
using Microsoft.EntityFrameworkCore;
using NpgsqlTypes;
using Pgvector;
using Pgvector.EntityFrameworkCore;

namespace CarbonIT.Helpdesk.Infrastructure.Persistence;

public sealed class HelpdeskDbContext : DbContext
{
    public HelpdeskDbContext(DbContextOptions<HelpdeskDbContext> options)
        : base(options)
    {
    }

    public DbSet<Conversation> Conversations => Set<Conversation>();

    public DbSet<Question> Questions => Set<Question>();

    public DbSet<KnowledgeSource> KnowledgeSources => Set<KnowledgeSource>();

    public DbSet<KnowledgeChunk> KnowledgeChunks => Set<KnowledgeChunk>();

    public DbSet<IncentiveCard> IncentiveCards => Set<IncentiveCard>();

    public DbSet<AdminAction> AdminActions => Set<AdminAction>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var conversation = modelBuilder.Entity<Conversation>();
        conversation.ToTable("conversations");
        conversation.HasKey(item => item.Id);
        conversation.Property(item => item.Id).ValueGeneratedNever();
        conversation.Property(item => item.VisitorName).HasColumnName("name").IsRequired();
        conversation.Property(item => item.Company).HasColumnName("company").IsRequired().HasDefaultValue("");
        conversation.Property(item => item.Phone).HasColumnName("phone").IsRequired().HasDefaultValue("");
        conversation.Property(item => item.Email).HasColumnName("email").IsRequired().HasDefaultValue("");
        conversation.Property(item => item.OpenedAt).HasColumnName("opened_at");
        conversation.HasMany(item => item.Questions)
            .WithOne()
            .HasForeignKey(item => item.ConversationId)
            .OnDelete(DeleteBehavior.Cascade);
        conversation.Navigation(item => item.Questions).UsePropertyAccessMode(PropertyAccessMode.Field);

        var question = modelBuilder.Entity<Question>();
        question.ToTable("questions");
        question.HasKey(item => item.Id);
        question.Property(item => item.Id).ValueGeneratedNever();
        question.Property(item => item.ConversationId).HasColumnName("conversation_id");
        question.Property(item => item.Text).HasColumnName("text").IsRequired();
        question.Property(item => item.AskedAt).HasColumnName("asked_at");
        question.Property(item => item.Topic).HasColumnName("topic");
        question.Property(item => item.Scope).HasColumnName("scope");
        question.Property(item => item.Answer).HasColumnName("answer");
        question.Property(item => item.Sources).HasColumnName("sources");
        question.Property(item => item.Mark).HasColumnName("mark");
        question.Property(item => item.Reason).HasColumnName("reason");

        modelBuilder.HasPostgresExtension("vector");

        var source = modelBuilder.Entity<KnowledgeSource>();
        source.ToTable("knowledge_sources");
        source.HasKey(item => item.Id);
        source.Property(item => item.Id).ValueGeneratedNever();
        source.Property(item => item.Code).HasColumnName("code").IsRequired();
        source.Property(item => item.Kind).HasColumnName("kind").IsRequired();
        source.Property(item => item.Location).HasColumnName("location").IsRequired();
        source.Property(item => item.ContentHash).HasColumnName("content_hash").IsRequired();
        source.Property(item => item.FetchedAt).HasColumnName("fetched_at");
        source.HasIndex(item => item.Code).IsUnique();

        var chunk = modelBuilder.Entity<KnowledgeChunk>();
        chunk.ToTable("knowledge_chunks");
        chunk.HasKey(item => item.Id);
        chunk.Property(item => item.Id).ValueGeneratedNever();
        chunk.Property(item => item.SourceId).HasColumnName("source_id");
        chunk.Property(item => item.Position).HasColumnName("position");
        chunk.Property(item => item.Body).HasColumnName("body").IsRequired();
        chunk.Property(item => item.Embedding)
            .HasColumnName("embedding")
            .HasColumnType("vector")
            .IsRequired(false)
            .HasConversion(
                value => value.Length == 0 ? null : new Vector(value),
                value => value == null ? Array.Empty<float>() : value.ToArray());
        chunk.Property<NpgsqlTsVector>("SearchVector")
            .HasColumnName("search_vector")
            .HasComputedColumnSql("to_tsvector('simple', body)", stored: true);
        chunk.HasIndex("SearchVector").HasMethod("GIN");
        chunk.HasIndex(item => item.SourceId);
        chunk.HasOne<KnowledgeSource>()
            .WithMany()
            .HasForeignKey(item => item.SourceId)
            .OnDelete(DeleteBehavior.Cascade);

        var action = modelBuilder.Entity<AdminAction>();
        action.ToTable("admin_actions");
        action.HasKey(item => item.Id);
        action.Property(item => item.Id).ValueGeneratedNever();
        action.Property(item => item.Name).HasColumnName("name").HasMaxLength(80).IsRequired();
        action.Property(item => item.At).HasColumnName("at");

        var card = modelBuilder.Entity<IncentiveCard>();
        card.ToTable("incentive_cards");
        card.HasKey(item => item.Id);
        card.Property(item => item.Id).ValueGeneratedNever();
        card.Property(item => item.Rate).HasColumnName("rate");
        card.Property(item => item.Limit).HasColumnName("limit_amount");
        card.Property(item => item.Deadline).HasColumnName("deadline");
        card.Property(item => item.Summary).HasColumnName("summary").IsRequired();
        card.Property(item => item.ContentHash).HasColumnName("content_hash").IsRequired();
        card.Property(item => item.FetchedAt).HasColumnName("fetched_at");
        card.Property(item => item.ApprovedAt).HasColumnName("approved_at");
        card.Property(item => item.ApprovedHash).HasColumnName("approved_hash");
    }
}
