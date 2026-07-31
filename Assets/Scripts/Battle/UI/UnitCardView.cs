using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UnitCardView : MonoBehaviour
{
    public Image cardBackground;
    public Image cardBorder;
    public Image healthBadge;
    public TMP_Text nameText;
    public TMP_Text attackText;
    public TMP_Text healthText;

    private int baseMaxHealth;
    private bool isPlayerSide;

    public void SetUnit(Unit unit)
    {
        isPlayerSide = unit.isPlayerSide;
        baseMaxHealth = unit.card.health;

        BattleUIFonts.Apply(nameText);
        BattleUIFonts.Apply(attackText);
        BattleUIFonts.Apply(healthText);

        nameText.text = unit.card.name;
        attackText.text = unit.currentAttack.ToString();
        UpdateHealth(unit.currentHealth);

        cardBackground.color = unit.isPlayerSide
            ? ColorConstants.UnitCardPlayer
            : ColorConstants.UnitCardEnemy;

        cardBorder.color = unit.isPlayerSide
            ? ColorConstants.CardBorderNormal
            : ColorConstants.CardBorderEnemy;

        if (healthBadge != null)
            healthBadge.color = ColorConstants.HealthBadge;
    }

    public void UpdateHealth(int current)
    {
        healthText.text = current.ToString();
        healthText.color = current < baseMaxHealth
            ? ColorConstants.HPDamaged
            : ColorConstants.TextPrimary;
    }

    public void SetHighlight(bool selected)
    {
        cardBorder.color = selected
            ? ColorConstants.CardBorderSelected
            : isPlayerSide
                ? ColorConstants.CardBorderNormal
                : ColorConstants.CardBorderEnemy;

        float scale = selected ? 1.06f : 1.0f;
        transform.localScale = Vector3.one * scale;
    }
}
