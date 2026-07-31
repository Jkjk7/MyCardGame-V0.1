public enum TileType
{
    Normal,
    Lava,
    Entangle
}

public class TileState
{
    public TileType type = TileType.Normal;
    public int remainingTurns = 0;

    public const int EntangleDamage = 5;
    public const int EntangleDuration = 2;

    public bool IsHazard => type != TileType.Normal;

    /// <summary>岩浆优先级高于缠绕，已是岩浆的格子不会被缠绕覆盖。</summary>
    public bool CanBeEntangled => type != TileType.Lava;

    public void ApplyEntangle()
    {
        if (!CanBeEntangled)
            return;

        type = TileType.Entangle;
        remainingTurns = EntangleDuration;
    }

    public void Tick()
    {
        if (type == TileType.Entangle && remainingTurns > 0)
        {
            remainingTurns--;
            if (remainingTurns <= 0)
                type = TileType.Normal;
        }
    }
}
