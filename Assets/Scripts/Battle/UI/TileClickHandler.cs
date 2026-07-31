using UnityEngine;
using UnityEngine.EventSystems;

public class TileClickHandler : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
{
    public Vector2Int gridPos;
    public bool isPlayerSide;

    public void OnPointerClick(PointerEventData _)
    {
        CardTooltipController.Instance?.ForceHide();
        if (BattleInputController.Instance != null)
            BattleInputController.Instance.OnTileClicked(gridPos, isPlayerSide);
    }

    public void OnPointerEnter(PointerEventData _)
    {
        BattleManager manager = BattleManager.Instance;
        if (manager?.board == null)
            return;

        Unit unit = manager.board.GetUnitAt(gridPos);
        if (unit?.card == null)
            return;

        CardTooltipController.Instance?.RequestShow(this, unit.card, transform as RectTransform, unit);
    }

    public void OnPointerExit(PointerEventData _)
    {
        CardTooltipController.Instance?.RequestHide(this);
    }
}
