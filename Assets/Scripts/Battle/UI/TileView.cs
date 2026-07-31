using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TileView : MonoBehaviour
{
    public Image background;
    public Image border;
    public TMP_Text terrainLabel;
    public GameObject unitSlot;

    private UnitCardView currentUnitCard;
    private GameObject unitCardPrefab;

    public void Configure(GameObject unitPrefab)
    {
        unitCardPrefab = unitPrefab;
    }

    public void SetTileState(TileState tileState)
    {
        background.color = tileState.type switch
        {
            TileType.Lava => ColorConstants.TileLava,
            TileType.Entangle => ColorConstants.TileEntangle,
            _ => ColorConstants.TileNormal
        };

        bool hasLabel = tileState.type != TileType.Normal;
        terrainLabel.gameObject.SetActive(hasLabel);
        if (hasLabel)
        {
            BattleUIFonts.Apply(terrainLabel);
            terrainLabel.text = tileState.type == TileType.Lava
                ? "[L]"
                : $"[缠{tileState.remainingTurns}]";
        }
    }

    public void SetUnit(Unit unit, GameObject prefab = null)
    {
        GameObject cardPrefab = prefab ?? unitCardPrefab;
        if (cardPrefab == null)
            return;

        if (currentUnitCard == null)
        {
            GameObject go = Instantiate(cardPrefab, unitSlot.transform);
            go.SetActive(true);
            currentUnitCard = go.GetComponent<UnitCardView>();
            DisableRaycasts(go);
        }

        unitSlot.SetActive(true);
        currentUnitCard.SetUnit(unit);
    }

    public void ClearUnit()
    {
        if (currentUnitCard != null)
        {
            Destroy(currentUnitCard.gameObject);
            currentUnitCard = null;
        }

        unitSlot.SetActive(false);
    }

    public UnitCardView DetachUnitCardForAnimation()
    {
        if (currentUnitCard == null)
            return null;

        UnitCardView card = currentUnitCard;
        currentUnitCard = null;
        unitSlot.SetActive(false);
        return card;
    }

    public IEnumerator PlaySummonPop(float duration)
    {
        if (currentUnitCard == null)
            yield break;

        Transform cardTransform = currentUnitCard.transform;
        Vector3 originalScale = cardTransform.localScale;
        cardTransform.localScale = originalScale * 0.2f;

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / duration);
            cardTransform.localScale = Vector3.Lerp(originalScale * 0.2f, originalScale, t);
            yield return null;
        }

        cardTransform.localScale = originalScale;
    }

    public enum HighlightState
    {
        None,
        Selectable,
        Selected
    }

    public void SetHighlight(HighlightState state)
    {
        border.color = state switch
        {
            HighlightState.Selected => ColorConstants.TileSelected,
            HighlightState.Selectable => ColorConstants.TileHighlight,
            _ => ColorConstants.TileBorder
        };

        if (currentUnitCard != null)
            currentUnitCard.SetHighlight(state == HighlightState.Selected);
    }

    private static void DisableRaycasts(GameObject root)
    {
        foreach (Graphic graphic in root.GetComponentsInChildren<Graphic>(true))
            graphic.raycastTarget = false;
    }
}
