using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class HandCardView : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
{
    public Image cardBackground;
    public Image cardBorder;
    public TMP_Text costText;
    public TMP_Text nameText;
    public TMP_Text typeLabel;
    public GameObject statsGroup;
    public TMP_Text attackText;
    public TMP_Text healthText;
    public TMP_Text effectText;

    private Card card;
    private int handIndex;
    private bool isSelected;
    private Vector3 basePosition;

    public void SetCard(Card card, int index)
    {
        this.card = card;
        handIndex = index;
        basePosition = transform.localPosition;

        BattleUIFonts.Apply(costText);
        BattleUIFonts.Apply(nameText);
        BattleUIFonts.Apply(typeLabel);
        BattleUIFonts.Apply(attackText);
        BattleUIFonts.Apply(healthText);
        BattleUIFonts.Apply(effectText);

        costText.text = card.cost.ToString();
        nameText.text = card.name;

        bool isUnit = card.cardType == CardType.Unit;
        typeLabel.text = CardDisplay.GetTypeLabel(card);

        string description = CardDisplay.GetDescription(card);
        bool showUnitDescription = isUnit && CardDisplay.HasDescription(card);

        statsGroup.SetActive(isUnit);
        effectText.gameObject.SetActive(!isUnit || showUnitDescription);

        if (isUnit)
        {
            attackText.text = $"攻 {CardDisplay.GetAttack(card)}";
            healthText.text = $"血 {card.health}";
            cardBackground.color = ColorConstants.HandCardUnit;

            if (showUnitDescription)
            {
                effectText.text = description;
                effectText.fontSize = 10;
                RectTransform effectRect = effectText.rectTransform;
                effectRect.anchorMin = new Vector2(0.08f, 0.30f);
                effectRect.anchorMax = new Vector2(0.92f, 0.46f);
                effectRect.offsetMin = Vector2.zero;
                effectRect.offsetMax = Vector2.zero;
            }
        }
        else
        {
            effectText.text = CardDisplay.GetEffectSummary(card);
            effectText.fontSize = 11;
            RectTransform effectRect = effectText.rectTransform;
            effectRect.anchorMin = new Vector2(0.08f, 0.08f);
            effectRect.anchorMax = new Vector2(0.92f, 0.42f);
            effectRect.offsetMin = Vector2.zero;
            effectRect.offsetMax = Vector2.zero;
            cardBackground.color = ColorConstants.HandCardSpell;
        }

        SetSelected(false);
    }

    public void SetSelected(bool selected)
    {
        isSelected = selected;
        if (card == null)
            return;

        cardBorder.color = selected
            ? ColorConstants.CardBorderSelected
            : ColorConstants.CardBorderNormal;

        cardBackground.color = selected
            ? ColorConstants.HandCardSelected
            : card.cardType == CardType.Unit
                ? ColorConstants.HandCardUnit
                : ColorConstants.HandCardSpell;

        transform.localPosition = basePosition + (selected ? Vector3.up * 20f : Vector3.zero);
    }

    public void OnPointerClick(PointerEventData _)
    {
        CardTooltipController.Instance?.ForceHide();
        if (BattleInputController.Instance != null)
            BattleInputController.Instance.OnHandCardClicked(handIndex);
    }

    public void OnPointerEnter(PointerEventData _)
    {
        if (!isSelected)
            transform.localPosition = basePosition + Vector3.up * 8f;

        if (card != null)
            CardTooltipController.Instance?.RequestShow(this, card, transform as RectTransform);
    }

    public void OnPointerExit(PointerEventData _)
    {
        if (!isSelected)
            transform.localPosition = basePosition;

        CardTooltipController.Instance?.RequestHide(this);
    }
}
