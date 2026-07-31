using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BattleActionPointsView : MonoBehaviour
{
    private const float RowHeight = 40f;

    private RectTransform hudRoot;
    private TextMeshProUGUI labelText;
    private TextMeshProUGUI extraText;

    public void Build(Transform parent)
    {
        if (hudRoot != null)
            Destroy(hudRoot.gameObject);

        var root = new GameObject("ActionPointsHud", typeof(RectTransform));
        root.transform.SetParent(parent, false);
        hudRoot = root.GetComponent<RectTransform>();

        hudRoot.anchorMin = new Vector2(1f, 0f);
        hudRoot.anchorMax = new Vector2(1f, 0f);
        hudRoot.pivot = new Vector2(1f, 0f);
        hudRoot.anchoredPosition = new Vector2(-16f, 16f);
        hudRoot.sizeDelta = new Vector2(200f, RowHeight);

        var bg = root.AddComponent<Image>();
        bg.color = new Color(0.08f, 0.1f, 0.14f, 0.92f);
        UISetup.DisableRaycast(bg);

        var layout = root.AddComponent<VerticalLayoutGroup>();
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = true;
        layout.padding = new RectOffset(6, 6, 2, 2);

        labelText = UISetup.CreateText(root.transform, "Label", 18, TextAlignmentOptions.Center);
        labelText.text = "行动点 0/0";

        extraText = UISetup.CreateText(root.transform, "ExtraLabel", 16, TextAlignmentOptions.Center);
        extraText.color = ColorConstants.ActionPointsExtra;
        extraText.text = "额外行动点 0";
        extraText.gameObject.SetActive(false);
    }

    public void SetValues(int current, int max)
    {
        if (labelText != null)
            labelText.text = $"行动点 {current}/{max}";
    }

    public void SetExtra(bool show, int extra)
    {
        if (extraText == null)
            return;

        extraText.gameObject.SetActive(show);
        if (show)
            extraText.text = $"额外行动点 {extra}";

        if (hudRoot != null)
            hudRoot.sizeDelta = new Vector2(200f, show ? RowHeight * 2f : RowHeight);
    }

    public bool IsReady => hudRoot != null && labelText != null;
}
