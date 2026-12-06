using MongoDB.Bson;

namespace Reviews.Domain.Common;

/// <summary>
/// Основа кореневих документів. Версія потрібна для оптимістичної конкурентності:
/// репозиторій оновлює документ лише тоді, коли в базі лежить та версія, яку ми прочитали.
/// </summary>
public abstract class BaseEntity
{
    public ObjectId Id { get; protected set; } = ObjectId.GenerateNewId();
    public DateTime CreatedAt { get; protected set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; protected set; }
    public int Version { get; protected set; } = 1;

    protected void Touch() => UpdatedAt = DateTime.UtcNow;

    /// <summary>Викликає репозиторій перед записом змін.</summary>
    public void BumpVersion() => Version++;
}
