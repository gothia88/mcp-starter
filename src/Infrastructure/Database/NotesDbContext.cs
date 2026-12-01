using System.Text.Json;
using McpStarter.Application.Abstractions.Data;
using McpStarter.Domain.Notes;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace McpStarter.Infrastructure.Database;

public sealed class NotesDbContext(DbContextOptions<NotesDbContext> options)
    : DbContext(options), INotesDbContext
{
    public DbSet<Note> Notes => Set<Note>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(NotesDbContext).Assembly);
    }
}

internal sealed class NoteConfiguration : IEntityTypeConfiguration<Note>
{
    private static readonly ValueConverter<List<string>, string> TagsConverter = new(
        tags => JsonSerializer.Serialize(tags, (JsonSerializerOptions?)null),
        json => JsonSerializer.Deserialize<List<string>>(json, (JsonSerializerOptions?)null) ?? new List<string>());

    private static readonly ValueComparer<List<string>> TagsComparer = new(
        (left, right) => left != null && right != null && left.SequenceEqual(right),
        tags => tags.Aggregate(0, (hash, tag) => HashCode.Combine(hash, tag.GetHashCode(StringComparison.Ordinal))),
        tags => tags.ToList());

    public void Configure(EntityTypeBuilder<Note> builder)
    {
        builder.ToTable("notes");
        builder.HasKey(note => note.Id);

        builder.Property(note => note.Title).HasMaxLength(Note.MaxTitleLength).IsRequired();
        builder.Property(note => note.Content).IsRequired();
        builder.Property(note => note.Tags)
            .HasConversion(TagsConverter, TagsComparer)
            .HasColumnType("TEXT");

        builder.HasIndex(note => note.UpdatedAtUtc);
        builder.HasIndex(note => note.Title);
    }
}
