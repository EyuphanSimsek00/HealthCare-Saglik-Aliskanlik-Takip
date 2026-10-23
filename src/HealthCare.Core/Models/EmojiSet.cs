namespace HealthCare.Core.Models;

/// <summary>Emoji tipinin 5 emojisi. Veri tabanında 1-5 sayı olarak saklanır; sıra değeri belirler.</summary>
public static class EmojiSet
{
    public static IReadOnlyList<string> Faces { get; } = ["😢", "🙁", "😐", "🙂", "😁"];

    /// <summary>1-5 değerinin emojisi.</summary>
    public static string ForValue(int value) =>
        value is >= 1 and <= 5 ? Faces[value - 1] : throw new ArgumentOutOfRangeException(nameof(value));
}
