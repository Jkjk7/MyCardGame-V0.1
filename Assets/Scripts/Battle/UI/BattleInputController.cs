using UnityEngine;

public class BattleInputController : MonoBehaviour
{
    public static BattleInputController Instance { get; private set; }

    [Header("References")]
    public BoardView boardView;
    public HandView handView;
    public PlayerInputHandler inputHandler;

    private bool inputEnabled = true;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
        EnsureReferences();
    }

    public void SetInputEnabled(bool enabled) => inputEnabled = enabled;

    public void EnsureReferences()
    {
        if (boardView == null)
            boardView = FindAnyObjectByType<BoardView>();

        if (handView == null)
            handView = FindAnyObjectByType<HandView>();

        if (inputHandler == null)
            inputHandler = GetComponent<PlayerInputHandler>();

        if (inputHandler == null)
            inputHandler = gameObject.AddComponent<PlayerInputHandler>();
    }

    public void OnHandCardClicked(int handIndex)
    {
        if (!inputEnabled || inputHandler == null)
            return;

        handView?.ClearAllSelected();
        boardView?.ClearAllHighlights();

        inputHandler.SelectHandCard(handIndex);
        handView?.SetCardSelected(handIndex, true);

        Card card = inputHandler.GetPendingCard();
        if (card != null && card.cardType == CardType.Unit)
            HighlightValidPlacements();
    }

    public void OnTileClicked(Vector2Int pos, bool isPlayerSide)
    {
        if (!inputEnabled || inputHandler == null)
            return;

        InputState state = inputHandler.GetInputState();

        if (state == InputState.AwaitingUnit)
        {
            inputHandler.FeedTargetUnit(pos);
            boardView?.SetTileHighlight(pos, isPlayerSide, TileView.HighlightState.Selected);
            RefreshHighlightsAfterSpellStep();
            return;
        }

        if (state == InputState.AwaitingPosition)
        {
            inputHandler.FeedTargetPosition(pos);
            boardView?.ClearAllHighlights();
            handView?.ClearAllSelected();
            return;
        }

        Card pendingCard = inputHandler.GetPendingCard();
        if (pendingCard != null && !inputHandler.IsSpellInProgress())
        {
            if (pendingCard.cardType == CardType.Unit)
            {
                if (isPlayerSide && boardView != null && boardView.IsEmpty(pos) && inputHandler.CanPlaceUnitAt(pos))
                {
                    inputHandler.UseCard(pos);
                    handView?.ClearAllSelected();
                    boardView.ClearAllHighlights();
                }
            }
            else
            {
                inputHandler.BeginSpellUse();
                TryFeedSpellClick(pos, isPlayerSide);
                RefreshHighlightsAfterSpellStep();
            }

            return;
        }

        Unit selectedUnit = inputHandler.GetSelectedUnit();
        if (selectedUnit != null)
        {
            if (!isPlayerSide && inputHandler.CanAttackTargetAt(pos, isPlayerSide))
            {
                inputHandler.AttackTarget(pos);
                boardView?.ClearAllHighlights();
                return;
            }

            if (isPlayerSide && inputHandler.CanMoveTo(pos))
            {
                inputHandler.MoveUnit(pos);
                boardView?.ClearAllHighlights();
                return;
            }
        }

        if (state == InputState.None && isPlayerSide)
        {
            boardView?.ClearAllHighlights();
            inputHandler.SelectBoardUnit(pos);
            if (inputHandler.GetSelectedUnit() != null)
            {
                boardView.SetTileHighlight(pos, true, TileView.HighlightState.Selected);
                HighlightAttackableTargets();
                HighlightMovablePositions();
            }
        }
        else if (state == InputState.None && !isPlayerSide && inputHandler.GetSelectedUnit() != null)
        {
            if (inputHandler.CanAttackTargetAt(pos, isPlayerSide))
            {
                inputHandler.AttackTarget(pos);
                boardView?.ClearAllHighlights();
            }
        }
    }

    public void OnEndTurnClicked()
    {
        if (!inputEnabled || inputHandler == null)
            return;

        handView?.ClearAllSelected();
        boardView?.ClearAllHighlights();
        inputHandler.EndTurn();
    }

    public void OnCancelClicked()
    {
        if (!inputEnabled || inputHandler == null)
            return;

        handView?.ClearAllSelected();
        boardView?.ClearAllHighlights();
        inputHandler.Cancel();
    }

    private void TryFeedSpellClick(Vector2Int pos, bool isPlayerSide)
    {
        InputState state = inputHandler.GetInputState();
        if (state == InputState.AwaitingUnit)
            inputHandler.FeedTargetUnit(pos);
        else if (state == InputState.AwaitingPosition && isPlayerSide)
            inputHandler.FeedTargetPosition(pos);
    }

    private void RefreshHighlightsAfterSpellStep()
    {
        if (inputHandler.GetInputState() == InputState.AwaitingUnit)
        {
            boardView?.ClearAllHighlights();
            HighlightValidTargetUnits();
        }
        else if (inputHandler.GetInputState() == InputState.AwaitingPosition)
        {
            boardView?.ClearAllHighlights();
            HighlightValidTargetPositions();
        }
        else if (inputHandler.GetInputState() == InputState.None)
        {
            boardView?.ClearAllHighlights();
            handView?.ClearAllSelected();
        }
    }

    private void HighlightValidPlacements()
    {
        if (boardView == null)
            return;

        foreach (Vector2Int pos in inputHandler.GetValidPlacements())
            boardView.SetTileHighlight(pos, true, TileView.HighlightState.Selectable);
    }

    private void HighlightValidTargetPositions()
    {
        if (boardView == null)
            return;

        foreach (Vector2Int pos in inputHandler.GetValidTargetPositions())
            boardView.SetTileHighlight(pos, true, TileView.HighlightState.Selectable);
    }

    private void HighlightValidTargetUnits()
    {
        if (boardView == null)
            return;

        foreach ((Vector2Int pos, bool side) in inputHandler.GetValidTargetUnits())
            boardView.SetTileHighlight(pos, side, TileView.HighlightState.Selectable);
    }

    private void HighlightAttackableTargets()
    {
        if (boardView == null)
            return;

        foreach ((Vector2Int pos, bool side) in inputHandler.GetAttackableTargets())
            boardView.SetTileHighlight(pos, side, TileView.HighlightState.Selectable);
    }

    private void HighlightMovablePositions()
    {
        if (boardView == null)
            return;

        foreach (Vector2Int pos in inputHandler.GetMovablePositions())
            boardView.SetTileHighlight(pos, true, TileView.HighlightState.Selectable);
    }
}
