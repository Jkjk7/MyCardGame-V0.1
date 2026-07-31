using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PopupCardEntryView : MonoBehaviour
{
    public Image rowBackground;
    public TMP_Text cardNameText;
    public TMP_Text cardTypeText;
    public TMP_Text statsText;
    public TMP_Text reviveText;

    public void SetRowStyle(int index)
    {
        if (rowBackground != null)
            rowBackground.color = index % 2 == 0 ? ColorConstants.PopupEntryEven : ColorConstants.PopupEntryOdd;
    }

    public void SetCard(Card card)
    {
        BattleUIFonts.Apply(cardNameText);
        BattleUIFonts.Apply(cardTypeText);
        BattleUIFonts.Apply(statsText);

        cardNameText.text = card.name;
        bool isUnit = card.cardType == CardType.Unit;
        cardTypeText.text = isUnit ? "随从" : "法术";
        statsText.text = isUnit
            ? CardDisplay.GetAttackHealthLine(card)
            : $"{card.cost}费";

        string description = CardDisplay.GetDescription(card);
        reviveText.gameObject.SetActive(isUnit && CardDisplay.HasDescription(card));
        if (reviveText.gameObject.activeSelf)
            reviveText.text = description;
    }

    public void SetGraveyardEntry(GraveyardEntry entry)
    {
        BattleUIFonts.Apply(cardNameText);
        BattleUIFonts.Apply(cardTypeText);
        BattleUIFonts.Apply(statsText);
        BattleUIFonts.Apply(reviveText);

        cardNameText.text = entry.card.name;
        cardTypeText.text = "随从";
        statsText.text = CardDisplay.GetAttackHealthLine(entry.card);
        reviveText.gameObject.SetActive(true);
        reviveText.text = $"复活倒计时：{entry.reviveCounter} 回合";
    }
}
