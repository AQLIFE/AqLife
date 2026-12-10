namespace Core.Metadata;

/// <summary>
/// Shared helpers for replacing metadata relationship collections.
/// Keeps File and Favorite tag replacement semantics consistent.
/// </summary>
public static class MetadataRelationshipUpdater
{
    /// <summary>
    /// Replaces tag relationships, ignoring empty IDs and duplicate IDs.
    /// </summary>
    public static void ReplaceTags<TRelationship>(
        ICollection<TRelationship> current,
        IEnumerable<Guid>? tagIds,
        Func<Guid, TRelationship> createRelationship)
    {
        current.Clear();

        foreach (var tagId in (tagIds ?? [])
            .Where(id => id != Guid.Empty)
            .Distinct())
        {
            current.Add(createRelationship(tagId));
        }
    }
}
