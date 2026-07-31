using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class HPBarView : MonoBehaviour
{
    public Image barBackground;
    public Image barFill;
    public TMP_Text hpText;
    public TMP_Text nameText;

    private float targetFill;

    public void Configure(string displayName, Color fillColor)
    {
        BattleUIFonts.Apply(nameText);
        BattleUIFonts.Apply(hpText);

        if (nameText != null)
            nameText.text = displayName;

        if (barFill != null)
            barFill.color = fillColor;
    }

    public void SetHP(int current, int max)
    {
        max = Mathf.Max(1, max);
        current = Mathf.Max(0, current);
        targetFill = (float)current / max;

        if (hpText != null)
            hpText.text = $"{current} / {max}";
    }

    private void Update()
    {
        if (barFill == null)
            return;

        barFill.fillAmount = Mathf.Lerp(barFill.fillAmount, targetFill, Time.deltaTime * 8f);
    }
}
