using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class PileButtonView : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
{
    public Image background;
    public TMP_Text iconText;
    public TMP_Text pileNameText;
    public TMP_Text countText;

    private PileType pileType;
    private Color baseColor;

    public void Init(PileType type)
    {
        pileType = type;
        (string icon, string label, Color bg, _) = type switch
        {
            PileType.Graveyard => ("墓", "墓地", ColorConstants.PileButtonBg, ColorConstants.GraveyardAccent),
            PileType.Discard => ("弃", "弃牌堆", ColorConstants.PileButtonBg, ColorConstants.DiscardAccent),
            PileType.DrawPile => ("抽", "抽牌堆", ColorConstants.PileButtonBg, ColorConstants.DrawPileAccent),
            _ => ("洗", "洗牌", ColorConstants.ShuffleButtonColor, ColorConstants.ShuffleButtonColor)
        };

        baseColor = bg;
        background.color = baseColor;

        BattleUIFonts.Apply(iconText);
        BattleUIFonts.Apply(pileNameText);
        BattleUIFonts.Apply(countText);

        iconText.text = icon;
        pileNameText.text = label;
        countText.text = "0";
    }

    public void UpdateCount(int current, int capacity = -1)
    {
        BattleUIFonts.Apply(countText);
        countText.text = capacity > 0 ? $"{current}/{capacity}" : current.ToString();
    }

    public void OnPointerClick(PointerEventData _)
    {
        if (PilesPanelController.Instance == null)
            return;

        if (pileType == PileType.Shuffle)
            PilesPanelController.Instance.OnShuffleClicked();
        else
            PilesPanelController.Instance.OpenPilePopup(pileType);
    }

    public void OnPointerEnter(PointerEventData _) => background.color = ColorConstants.PileButtonHover;

    public void OnPointerExit(PointerEventData _) => background.color = baseColor;
}
