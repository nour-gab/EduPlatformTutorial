namespace EduPlatform.Domain.Play;

/// <summary>
/// Strategy for turning (wager, correct?) into points. One table today; rooms may bring their own later.
/// </summary>
public interface IPayoutTable
{
    int Payout(Wager wager, bool correct);
}

/// <summary>
/// The asymmetric table from creative_feature.md §2.1:
/// confident-and-right pays most, confident-and-wrong costs most, cautious-and-wrong is nearly free.
/// </summary>
public sealed class DefaultPayoutTable : IPayoutTable
{
    public int Payout(Wager wager, bool correct) => (wager.Chips, correct) switch
    {
        (1, true)  => 10,
        (1, false) => -2,
        (2, true)  => 25,
        (2, false) => -10,
        (3, true)  => 50,
        _          => -30,
    };
}
