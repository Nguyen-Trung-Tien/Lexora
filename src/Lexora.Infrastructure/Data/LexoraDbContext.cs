using Lexora.Domain.Entities;
using Lexora.Domain.Entities.Learning;
using Lexora.Domain.Entities.MemoryTips;
using Lexora.Domain.Entities.Phrases;
using Lexora.Domain.Entities.Test;
using Lexora.Infrastructure.Data.Configurations;
using Microsoft.EntityFrameworkCore;

namespace Lexora.Infrastructure.Data;

public class LexoraDbContext : DbContext
{
    public LexoraDbContext(DbContextOptions<LexoraDbContext> options) : base(options)
    {
    }

    public DbSet<Word> Words => Set<Word>();
    public DbSet<WordMeaning> WordMeanings => Set<WordMeaning>();
    public DbSet<ExampleSentence> ExampleSentences => Set<ExampleSentence>();
    public DbSet<Topic> Topics => Set<Topic>();
    public DbSet<WordTopic> WordTopics => Set<WordTopic>();
    public DbSet<ExamTag> ExamTags => Set<ExamTag>();
    public DbSet<WordExamTag> WordExamTags => Set<WordExamTag>();
    public DbSet<ReviewCard> ReviewCards => Set<ReviewCard>();
    public DbSet<StudySession> StudySessions => Set<StudySession>();
    public DbSet<StudyLog> StudyLogs => Set<StudyLog>();
    public DbSet<GrammarRule> GrammarRules => Set<GrammarRule>();
    public DbSet<GrammarExample> GrammarExamples => Set<GrammarExample>();
    public DbSet<UserStreak> UserStreaks => Set<UserStreak>();
    public DbSet<LearningStorageItem> LearningStorageItems => Set<LearningStorageItem>();
    public DbSet<HomophoneGroup> HomophoneGroups => Set<HomophoneGroup>();
    public DbSet<HomophoneItem> HomophoneItems => Set<HomophoneItem>();
    public DbSet<StudyRoadmap> StudyRoadmaps => Set<StudyRoadmap>();
    public DbSet<RoadmapMilestone> RoadmapMilestones => Set<RoadmapMilestone>();
    public DbSet<RoadmapNode> RoadmapNodes => Set<RoadmapNode>();
    public DbSet<ConversationPhrase> ConversationPhrases => Set<ConversationPhrase>();
    public DbSet<MemoryTip> MemoryTips => Set<MemoryTip>();
    public DbSet<ItemCalibration> ItemCalibrations => Set<ItemCalibration>();
    public DbSet<LearningSignal> LearningSignals => Set<LearningSignal>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Word configuration
        modelBuilder.Entity<Word>(b =>
        {
            b.HasKey(w => w.Id);
            b.Property(w => w.Term).IsRequired().HasMaxLength(150);
            b.Property(w => w.NormalizedTerm).IsRequired().HasMaxLength(150);
            b.HasIndex(w => w.NormalizedTerm);
            b.HasIndex(w => w.Level);
            b.HasIndex(w => w.PrimaryPartOfSpeech);
            b.HasIndex(w => w.CreatedAt);
            b.HasIndex(w => new { w.NormalizedTerm, w.Level });

            b.HasMany(w => w.Meanings)
                .WithOne(m => m.Word)
                .HasForeignKey(m => m.WordId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasOne(w => w.ReviewCard)
                .WithOne(rc => rc.Word)
                .HasForeignKey<ReviewCard>(rc => rc.WordId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // WordMeaning configuration
        modelBuilder.Entity<WordMeaning>(b =>
        {
            b.HasKey(m => m.Id);
            b.Property(m => m.DefinitionVi).IsRequired().HasMaxLength(500);

            b.HasMany(m => m.Examples)
                .WithOne(e => e.WordMeaning)
                .HasForeignKey(e => e.WordMeaningId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // ExampleSentence configuration
        modelBuilder.Entity<ExampleSentence>(b =>
        {
            b.HasKey(e => e.Id);
            b.Property(e => e.SentenceEn).IsRequired().HasMaxLength(1000);
            b.Property(e => e.SentenceVi).IsRequired().HasMaxLength(1000);
        });

        // Topic and WordTopic configuration
        modelBuilder.Entity<WordTopic>(b =>
        {
            b.HasKey(wt => new { wt.WordId, wt.TopicId });
            b.HasIndex(wt => wt.TopicId);

            b.HasOne(wt => wt.Word)
                .WithMany(w => w.WordTopics)
                .HasForeignKey(wt => wt.WordId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasOne(wt => wt.Topic)
                .WithMany(t => t.WordTopics)
                .HasForeignKey(wt => wt.TopicId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // ExamTag and WordExamTag configuration
        modelBuilder.Entity<WordExamTag>(b =>
        {
            b.HasKey(wet => new { wet.WordId, wet.ExamTagId });
            b.HasIndex(wet => wet.ExamTagId);

            b.HasOne(wet => wet.Word)
                .WithMany(w => w.WordExamTags)
                .HasForeignKey(wet => wet.WordId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasOne(wet => wet.ExamTag)
                .WithMany(et => et.WordExamTags)
                .HasForeignKey(wet => wet.ExamTagId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // ReviewCard configuration
        modelBuilder.Entity<ReviewCard>(b =>
        {
            b.HasKey(rc => rc.Id);
            b.Property(rc => rc.Stability).HasDefaultValue(0.0);
            b.Property(rc => rc.Difficulty).HasDefaultValue(5.0);
            b.Property(rc => rc.IsLeech).HasDefaultValue(false);
            b.Property(rc => rc.LastElapsedDays).HasDefaultValue(0.0);
            b.Property(rc => rc.AverageResponseTimeMs).HasDefaultValue(0);
            b.HasIndex(rc => rc.NextReviewAt);
            b.HasIndex(rc => rc.Status);
            b.HasIndex(rc => rc.IsLeech);
            b.HasIndex(rc => new { rc.NextReviewAt, rc.Status });
            b.HasIndex(rc => new { rc.Status, rc.NextReviewAt });

            b.HasMany(rc => rc.StudyLogs)
                .WithOne(sl => sl.ReviewCard)
                .HasForeignKey(sl => sl.ReviewCardId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // StudySession & StudyLog
        modelBuilder.Entity<StudySession>(b =>
        {
            b.HasKey(ss => ss.Id);
            b.HasMany(ss => ss.StudyLogs)
                .WithOne(sl => sl.StudySession)
                .HasForeignKey(sl => sl.StudySessionId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<StudyLog>(b =>
        {
            b.HasKey(sl => sl.Id);
            b.HasIndex(sl => sl.CreatedAt);
            b.HasIndex(sl => new { sl.ReviewCardId, sl.CreatedAt });
            b.HasIndex(sl => new { sl.StudySessionId, sl.CreatedAt });
        });

        // GrammarRule & GrammarExample
        modelBuilder.Entity<GrammarRule>(b =>
        {
            b.HasKey(gr => gr.Id);
            b.Property(gr => gr.Title).IsRequired().HasMaxLength(200);
            b.Property(gr => gr.Structure).IsRequired().HasMaxLength(500);
            b.Property(gr => gr.ExplanationVi).IsRequired();
            b.HasIndex(gr => gr.Level);
            b.HasIndex(gr => gr.ExamTarget);
            b.HasIndex(gr => gr.Topic);
            b.HasIndex(gr => gr.OrderIndex);
            b.HasIndex(gr => new { gr.Level, gr.ExamTarget });

            b.HasMany(gr => gr.Examples)
                .WithOne(ge => ge.GrammarRule)
                .HasForeignKey(ge => ge.GrammarRuleId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<GrammarExample>(b =>
        {
            b.HasKey(ge => ge.Id);
            b.Property(ge => ge.SentenceEn).IsRequired().HasMaxLength(1000);
            b.Property(ge => ge.SentenceVi).IsRequired().HasMaxLength(1000);
        });

        modelBuilder.Entity<UserStreak>(b =>
        {
            b.HasKey(s => s.Id);
            b.HasIndex(s => s.LastActiveDate);
        });

        // LearningStorageItem configuration
        modelBuilder.Entity<LearningStorageItem>(b =>
        {
            b.HasKey(lsi => lsi.Id);
            b.Property(lsi => lsi.Note).HasMaxLength(1000);
            b.HasIndex(lsi => lsi.ItemType);
            b.HasIndex(lsi => lsi.Status);
            b.HasIndex(lsi => lsi.NextReviewAt);
            b.HasIndex(lsi => lsi.RetentionProbability);
            b.HasIndex(lsi => new { lsi.ItemType, lsi.Status });
            b.HasIndex(lsi => new { lsi.ItemType, lsi.NextReviewAt });
            b.HasIndex(lsi => lsi.WordId).IsUnique().HasFilter("\"WordId\" IS NOT NULL");
            b.HasIndex(lsi => lsi.GrammarRuleId).IsUnique().HasFilter("\"GrammarRuleId\" IS NOT NULL");

            b.HasOne(lsi => lsi.Word)
                .WithMany()
                .HasForeignKey(lsi => lsi.WordId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasOne(lsi => lsi.GrammarRule)
                .WithMany()
                .HasForeignKey(lsi => lsi.GrammarRuleId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // HomophoneGroup configuration
        modelBuilder.Entity<HomophoneGroup>(b =>
        {
            b.HasKey(g => g.Id);
            b.Property(g => g.Title).IsRequired().HasMaxLength(200);
            b.Property(g => g.PhoneticIpa).HasMaxLength(100);
            b.Property(g => g.DifferentiationTip).HasMaxLength(2000);
            b.Property(g => g.Notes).HasMaxLength(2000);

            b.HasIndex(g => g.Title);
            b.HasIndex(g => g.Type);
            b.HasIndex(g => g.DifficultyLevel);
            b.HasIndex(g => g.ExamTag);
            b.HasIndex(g => g.CreatedAt);

            b.HasMany(g => g.Items)
                .WithOne(i => i.Group)
                .HasForeignKey(i => i.HomophoneGroupId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // HomophoneItem configuration
        modelBuilder.Entity<HomophoneItem>(b =>
        {
            b.HasKey(i => i.Id);
            b.Property(i => i.Term).IsRequired().HasMaxLength(150);
            b.Property(i => i.NormalizedTerm).IsRequired().HasMaxLength(150);
            b.Property(i => i.MeaningVi).IsRequired().HasMaxLength(1000);
            b.Property(i => i.MeaningEn).HasMaxLength(1000);
            b.Property(i => i.PhoneticSpecific).HasMaxLength(100);
            b.Property(i => i.ExampleSentence).HasMaxLength(2000);
            b.Property(i => i.ExampleTranslation).HasMaxLength(2000);
            b.Property(i => i.AudioPath).HasMaxLength(500);

            b.HasIndex(i => i.HomophoneGroupId);
            b.HasIndex(i => i.Term);
            b.HasIndex(i => i.NormalizedTerm);
        });

        // StudyRoadmap configuration
        modelBuilder.Entity<StudyRoadmap>(b =>
        {
            b.HasKey(r => r.Id);
            b.Property(r => r.Title).IsRequired().HasMaxLength(200);
            b.Property(r => r.Target).IsRequired();
            b.Property(r => r.StartingScore).IsRequired();
            b.Property(r => r.TargetScore).IsRequired();
            b.Property(r => r.TargetDate).IsRequired();
            b.Property(r => r.IsActive).IsRequired();

            b.HasIndex(r => r.Target);
            b.HasIndex(r => r.IsActive);
            b.HasIndex(r => r.CreatedAt);

            b.HasMany(r => r.Milestones)
                .WithOne(m => m.Roadmap)
                .HasForeignKey(m => m.RoadmapId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // RoadmapMilestone configuration
        modelBuilder.Entity<RoadmapMilestone>(b =>
        {
            b.HasKey(m => m.Id);
            b.Property(m => m.Title).IsRequired().HasMaxLength(200);
            b.Property(m => m.Description).HasMaxLength(1000);
            b.Property(m => m.OrderIndex).IsRequired();

            b.HasIndex(m => m.RoadmapId);
            b.HasIndex(m => m.OrderIndex);

            b.HasMany(m => m.Nodes)
                .WithOne(n => n.Milestone)
                .HasForeignKey(n => n.MilestoneId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // RoadmapNode configuration
        modelBuilder.Entity<RoadmapNode>(b =>
        {
            b.HasKey(n => n.Id);
            b.Property(n => n.Title).IsRequired().HasMaxLength(200);
            b.Property(n => n.Description).HasMaxLength(1000);
            b.Property(n => n.Type).IsRequired();
            b.Property(n => n.Status).IsRequired();
            b.Property(n => n.OrderIndex).IsRequired();
            b.Property(n => n.CanvasX).IsRequired();
            b.Property(n => n.CanvasY).IsRequired();
            b.Property(n => n.TargetItemCount).IsRequired();
            b.Property(n => n.CompletedItemCount).IsRequired();
            b.Property(n => n.EaseFactorWeight).IsRequired();
            b.Property(n => n.ReferenceName).HasMaxLength(200);

            b.HasIndex(n => n.MilestoneId);
            b.HasIndex(n => n.Status);
            b.HasIndex(n => n.Type);
            b.HasIndex(n => n.OrderIndex);
        });

        // ConversationPhrase configuration
        modelBuilder.Entity<ConversationPhrase>(b =>
        {
            b.HasKey(p => p.Id);
            b.Property(p => p.Category).IsRequired().HasMaxLength(100);
            b.Property(p => p.ContextTag).HasMaxLength(100);
            b.Property(p => p.PromptSentence).IsRequired().HasMaxLength(2000);
            b.Property(p => p.PromptTranslation).IsRequired().HasMaxLength(2000);
            b.Property(p => p.SampleResponse).IsRequired().HasMaxLength(3000);
            b.Property(p => p.ResponseTranslation).IsRequired().HasMaxLength(3000);
            b.Property(p => p.AdditionalSuggestions).HasMaxLength(4000);
            b.Property(p => p.Register).HasDefaultValue(Lexora.Domain.Enums.PhraseRegister.Neutral);
            b.Property(p => p.KeyPhrases).HasMaxLength(1000);
            b.Property(p => p.FormalVariation).HasMaxLength(2000);
            b.Property(p => p.CasualVariation).HasMaxLength(2000);
            b.Property(p => p.CommonMistakesVi).HasMaxLength(2000);
            b.Property(p => p.EaseFactor).HasDefaultValue(2.5);
            b.Property(p => p.NormalizedPrompt).HasMaxLength(2000);
            b.Property(p => p.NormalizedResponse).HasMaxLength(3000);

            b.HasIndex(p => p.Category);
            b.HasIndex(p => p.ContextTag);
            b.HasIndex(p => p.Register);
            b.HasIndex(p => p.ExamTarget);
            b.HasIndex(p => p.CefrLevel);
            b.HasIndex(p => p.IsFavorite);
            b.HasIndex(p => p.Status);
            b.HasIndex(p => p.NextReviewAt);
            b.HasIndex(p => p.CreatedAt);
            b.HasIndex(p => p.NormalizedPrompt);
            b.HasIndex(p => new { p.Category, p.CefrLevel, p.Register });
        });

        // MemoryTip configuration
        modelBuilder.ApplyConfiguration(new MemoryTipConfiguration());

        // ItemCalibration (IRT / Elo Adaptive Quiz) configuration
        modelBuilder.Entity<ItemCalibration>(b =>
        {
            b.HasKey(ic => ic.Id);
            b.Property(ic => ic.DifficultyB).HasDefaultValue(0.0);
            b.Property(ic => ic.DiscriminationA).HasDefaultValue(1.0);
            b.HasIndex(ic => ic.WordId).IsUnique().HasFilter("\"WordId\" IS NOT NULL");
            b.HasIndex(ic => ic.GrammarRuleId).IsUnique().HasFilter("\"GrammarRuleId\" IS NOT NULL");
            b.HasIndex(ic => ic.DifficultyB);
        });

        // LearningSignal (v2.0 Closed-Loop Error & At-Risk Tracking) configuration
        modelBuilder.Entity<LearningSignal>(b =>
        {
            b.HasKey(ls => ls.Id);
            b.Property(ls => ls.SourceModule).IsRequired().HasMaxLength(64);
            b.Property(ls => ls.TargetEntityType).IsRequired().HasMaxLength(64);
            b.Property(ls => ls.Severity).HasDefaultValue(1);
            b.Property(ls => ls.IsResolved).HasDefaultValue(false);
            b.HasIndex(ls => new { ls.TargetEntityType, ls.TargetEntityId, ls.IsResolved })
                .HasDatabaseName("IX_LearningSignals_Target");
            b.HasIndex(ls => ls.CreatedAtUtc)
                .HasDatabaseName("IX_LearningSignals_CreatedAtUtc");
        });

        modelBuilder.Entity<ReviewCard>(b =>
        {
            b.HasIndex(rc => new { rc.IsAtRisk, rc.NextReviewAt })
                .HasDatabaseName("IX_ReviewCards_IsAtRisk_NextReviewAt");
        });
    }
}
