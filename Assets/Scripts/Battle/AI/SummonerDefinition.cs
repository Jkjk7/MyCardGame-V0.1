using System.Collections.Generic;

public class SummonerDefinition
{
    public string summonerId;
    public string displayName;
    public List<SummonerActionDef> actionPool = new List<SummonerActionDef>();
    public List<string> passiveIds = new List<string>();

    /// <summary>场上最多同时存在的敌方随从数；≤0 表示不限制。</summary>
    public int maxUnitsOnField;

    /// <summary>危险节点提前几回合预警（展示用，实际节奏以 dangerPhase 为准）。</summary>
    public int warningTurnsAhead = 1;

    /// <summary>危险节点循环配置。</summary>
    public DangerPhase dangerPhase;

    /// <summary>半血后可选的加速危险节点配置（如邪恶大树）。</summary>
    public DangerPhase phase2DangerPhase;

    /// <summary>上回合刚执行过的行动，下回合权重乘以此系数（&lt;1 降低重复概率）。</summary>
    public float repeatPenalty = 0.25f;

    /// <summary>上回合执行过某行动后，其余行动权重乘以此系数（&gt;1 提高轮换概率）。</summary>
    public float varietyBonus = 1.6f;
}
