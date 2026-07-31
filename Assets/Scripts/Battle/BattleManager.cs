using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public partial class BattleManager : MonoBehaviour
{
    public static BattleManager Instance { get; private set; }

    private const int MaxRounds = 30;
    internal const int StartingBossHp = 100;
    private const int ActionPointsPerTurn = 3;
    internal const int MaxActionPointsPerTurn = ActionPointsPerTurn;
    private const int StartingHandSize = 3;
    private const int GraveyardCapacity = 2;
    private const int CardsDrawnPerTurn = 1;
    private const int FatigueDamageStep = 4;
    internal const int UnitMoveApCost = 1;

    internal enum SpellTargetState
    {
        None,
        AwaitingUnit,
        AwaitingPosition
    }

    internal Board board;
    internal int playerHp;
    internal int bossHp;
    internal int bossMaxHp = StartingBossHp;
    internal int actionPoints;
    internal int movePoints;
    internal int currentRound;
    internal bool battleEnded;

    internal readonly List<Card> hand = new List<Card>();
    internal readonly List<Card> drawPile = new List<Card>();
    internal Graveyard graveyard;
    internal DiscardPile discardPile;
    internal int fatigueCounter;

    internal int? selectedHandIndex;
    internal Vector2Int? selectedBoardPos;

    internal SpellTargetState spellTargetState = SpellTargetState.None;
    internal int? pendingSpellHandIndex;
    internal Unit pendingTargetUnit;
    internal Vector2Int? pendingTargetPos;

    internal System.Random rng = new System.Random();

    private PlayerState playerState;

    private BattleInputPanel inputPanel;
    private BattleInputController battleInputController;
    private string pendingCommand;
    private bool commandReceived;

    private void Awake() => Instance = this;

    /*
    private void EnsureInputPanel()
    {
        inputPanel = GetComponent<BattleInputPanel>();
        if (inputPanel == null)
            inputPanel = gameObject.AddComponent<BattleInputPanel>();
        inputPanel.Initialize(this);
    }
    */

    /*
    private IEnumerator WaitForPlayerCommand()
    {
        commandReceived = false;
        pendingCommand = null;
        inputPanel.BeginWaiting("> 等待输入...");
        Debug.Log("> 等待输入...（请在 Game 视图底部输入框操作）");

        while (!commandReceived)
            yield return null;
    }
    */

    internal void EnsureBattleInputController()
    {
        battleInputController = GetComponent<BattleInputController>();
        if (battleInputController == null)
            battleInputController = gameObject.AddComponent<BattleInputController>();

        battleInputController.EnsureReferences();
        if (battleInputController.boardView == null)
            EnsureBoardView();
        battleInputController.boardView = boardView;
        if (boardView != null)
        {
            battleInputController.handView = boardView.handView;
            WireHandButtons();
        }
    }

    private void WireHandButtons()
    {
        if (boardView?.handView == null || battleInputController == null)
            return;

        HandView hand = boardView.handView;
        if (hand.endTurnButton != null)
        {
            hand.endTurnButton.onClick.RemoveAllListeners();
            hand.endTurnButton.onClick.AddListener(battleInputController.OnEndTurnClicked);
        }

        if (hand.cancelButton != null)
        {
            hand.cancelButton.onClick.RemoveAllListeners();
            hand.cancelButton.onClick.AddListener(battleInputController.OnCancelClicked);
        }
    }

    private void InitHandAndDrawPile(List<string> deckIds)
    {
        hand.Clear();
        drawPile.Clear();

        foreach (string id in deckIds)
            drawPile.Add(CardRegistry.Clone(id));

        BattleUtils.Shuffle(drawPile, rng);

        int initialDraw = System.Math.Min(StartingHandSize, drawPile.Count);
        for (int i = 0; i < initialDraw; i++)
        {
            hand.Add(drawPile[0]);
            drawPile.RemoveAt(0);
        }

        Debug.Log($"卡组洗牌完成：起始手牌 {hand.Count} 张，抽牌堆 {drawPile.Count} 张");
    }

    public void AddMovePoints(int amount) => movePoints += amount;

    private IEnumerator RunPlayerPhaseCoroutine()
    {
        actionPoints = ActionPointsPerTurn;
        movePoints = 0;
        ResetAttackFlags(playerSide: true);
        ClearSelection();
        CancelPendingSpell();

        ProcessGraveyardRevivals();
        ProcessEntangleAtTurnStart();
        ProcessDangerPhaseAtTurnStart();
        EventBus.Emit(GameEvent.OnTurnStart);

        if (currentRound > 1)
        {
            DrawCards();
            if (CheckBattleEnd())
            {
                // inputPanel?.EndWaiting("战斗结束");
                yield break;
            }
        }

        LogPlayerTurnHeader();
        LogInputHelp();
        PrintBoardState();
        SyncBoardViewAll();
        SyncHandView();
        SyncActionPointsView();
        yield return WaitForPlayerTurnEndCoroutine();
    }

    internal void SubmitPlayerCommand(string command)
    {
        if (commandReceived)
            return;

        pendingCommand = command;
        commandReceived = true;
    }

    internal void DrawCards(int count = -1)
    {
        if (count < 0)
            count = CardsDrawnPerTurn;

        for (int i = 0; i < count; i++)
        {
            if (drawPile.Count == 0)
            {
                fatigueCounter++;
                int damage = fatigueCounter * FatigueDamageStep;
                playerHp -= damage;
                Debug.Log($"[疲劳] 抽牌堆已空！受到 {damage} 点疲劳伤害（玩家剩余 {System.Math.Max(0, playerHp)} 血）");
                SyncBoardViewHP();
                continue;
            }

            Card drawn = drawPile[0];
            drawPile.RemoveAt(0);
            hand.Add(drawn);
            Debug.Log($"抽牌: {drawn.name}（抽牌堆剩余 {drawPile.Count} 张）");
        }

        SyncHandView();
        SyncPilesView();
    }

    private void ProcessGraveyardRevivals()
    {
        foreach (Card card in graveyard.TickAndCollectRevived())
        {
            discardPile.Add(card);
            Debug.Log($"[墓地] {card.name} 复活倒计时结束，进入弃牌堆");
        }

        SyncPilesView();
    }

    internal void ShuffleDiscardIntoDrawPile()
    {
        // TODO: 未来在此处检查并扣除洗入成本（行动点/血量/牺牲随从等），成本类型可能因职业而异。
        int discardCount = discardPile.cards.Count;
        if (discardCount == 0)
        {
            Debug.Log("[洗入] 弃牌堆为空，无可洗入的卡牌");
            return;
        }

        discardPile.ShuffleIntoDrawPile(drawPile, rng);
        Debug.Log($"[洗入] 弃牌堆 {discardCount} 张卡牌洗入抽牌堆（抽牌堆现共 {drawPile.Count} 张）");
        SyncPilesView();
    }

    internal BattleContext CreateBattleContext(bool isPlayerSide = true)
    {
        return new BattleContext(this, isPlayerSide);
    }

    internal void NotifyUnitMoved(Unit unit, Vector2Int from, Vector2Int to)
    {
        EventBus.Emit(GameEvent.OnUnitMoved, new UnitMovedEventData
        {
            unit = unit,
            from = from,
            to = to
        });
    }

    private void EndPlayerTurn()
    {
        EventBus.Emit(GameEvent.OnTurnEnd);
        CancelPendingSpell();
        ClearSelection();
        Debug.Log("玩家结束回合");
        BattleLog.Info("玩家结束回合");
    }

    internal void ClearSelection()
    {
        selectedHandIndex = null;
        selectedBoardPos = null;
    }

    internal void CancelPendingSpell()
    {
        if (pendingSpellHandIndex.HasValue && pendingSpellHandIndex.Value >= 0 && pendingSpellHandIndex.Value < hand.Count)
            ClearSummonPendingPositions(hand[pendingSpellHandIndex.Value]);

        spellTargetState = SpellTargetState.None;
        pendingSpellHandIndex = null;
        pendingTargetUnit = null;
        pendingTargetPos = null;
    }

    internal void ClearSummonPendingPositions(Card card)
    {
        if (card?.effects == null)
            return;

        foreach (SpellEffect effect in card.effects)
        {
            if (effect is SummonEffect summon)
                summon.pendingPositions.Clear();
        }
    }

    internal SummonEffect GetSummonEffectAwaitingPositions(Card card)
    {
        if (card?.effects == null)
            return null;

        foreach (SpellEffect effect in card.effects)
        {
            if (effect is SummonEffect summon && summon.RemainingPositionsNeeded() > 0)
                return summon;
        }

        return null;
    }

    internal bool UsesMultiStepSummonPositions(Card card)
    {
        if (card?.effects == null)
            return false;

        foreach (SpellEffect effect in card.effects)
        {
            if (effect is SummonEffect summon && summon.needsTargetPosition)
                return true;
        }

        return false;
    }
}
