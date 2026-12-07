public sealed class CardContext
{
    public PlayerStats Stats { get; }
    public PlayerHitEffects HitEffects { get; }

    public CardContext(PlayerStats stats, PlayerHitEffects hitEffects)
    {
        Stats = stats;
        HitEffects = hitEffects;
    }
}
