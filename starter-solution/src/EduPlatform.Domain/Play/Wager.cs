using EduPlatform.Domain.Common;

namespace EduPlatform.Domain.Play;

/// <summary>
/// Confidence Betting (creative_feature.md §2.1): 1, 2 or 3 chips, placed before answering.
/// Each level declares a probability of being right; calibration compares that with reality.
/// </summary>
public readonly record struct Wager
{
    public const int MinChips = 1;
    public const int MaxChips = 3;

    public int Chips { get; }

    public Wager(int chips)
    {
        if (chips is < MinChips or > MaxChips)
            throw new DomainException($"A wager is {MinChips} to {MaxChips} chips.");
        Chips = chips;
    }

    /// <summary>1 chip = 50 %, 2 chips = 70 %, 3 chips = 90 % (roadmap §6).</summary>
    public double DeclaredProbability => Chips switch { 1 => 0.5, 2 => 0.7, _ => 0.9 };

    public static Wager Low => new(1);
    public static Wager Medium => new(2);
    public static Wager High => new(3);

    public override string ToString() => $"{Chips} chip{(Chips == 1 ? "" : "s")}";
}
