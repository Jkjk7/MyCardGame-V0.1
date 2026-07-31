using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class PilesPanelController : MonoBehaviour
{
    public static PilesPanelController Instance { get; private set; }

    [Header("Side Buttons")]
    public PileButtonView graveyardButton;
    public PileButtonView discardButton;
    public PileButtonView shuffleButton;
    public PileButtonView drawPileButton;

    [Header("Popup")]
    public GameObject pilePopup;
    public TMP_Text popupTitle;
    public Transform cardListContent;
    public GameObject popupCardEntryPrefab;
    public TMP_Text emptyText;
    public Button closeButton;
    public Button overlayButton;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;

        if (pilePopup != null)
        {
            pilePopup.SetActive(false);
            EnsurePopupOnCanvas();
        }

        graveyardButton?.Init(PileType.Graveyard);
        discardButton?.Init(PileType.Discard);
        shuffleButton?.Init(PileType.Shuffle);
        drawPileButton?.Init(PileType.DrawPile);

        WirePopupButtons();
    }

    private void Start()
    {
        WirePopupButtons();
    }

    public void WirePopupButtons()
    {
        if (closeButton != null)
        {
            closeButton.onClick.RemoveListener(ClosePopup);
            closeButton.onClick.AddListener(ClosePopup);
        }

        if (overlayButton != null)
        {
            overlayButton.onClick.RemoveListener(ClosePopup);
            overlayButton.onClick.AddListener(ClosePopup);
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public void RefreshCounts(int graveyardCount, int graveyardCapacity, int discardCount, int drawPileCount)
    {
        graveyardButton?.UpdateCount(graveyardCount, graveyardCapacity);
        discardButton?.UpdateCount(discardCount);
        drawPileButton?.UpdateCount(drawPileCount);
    }

    public void RefreshCountsFromManager()
    {
        BattleManager manager = BattleManager.Instance;
        if (manager == null)
            return;

        BattleStateSnapshot state = manager.GetBattleState();
        RefreshCounts(
            state.GraveyardEntries.Count,
            state.GraveyardCapacity,
            state.DiscardCards.Count,
            state.DrawPileCards.Count);
    }

    public void OpenPilePopup(PileType type)
    {
        if (pilePopup == null || cardListContent == null || popupCardEntryPrefab == null)
            return;

        CardTooltipController.Instance?.ForceHide();
        ClearCardList();

        BattleManager manager = BattleManager.Instance;
        if (manager == null)
            return;

        BattleStateSnapshot state = manager.GetBattleState();
        int entryIndex = 0;

        switch (type)
        {
            case PileType.Graveyard:
                BattleUIFonts.Apply(popupTitle);
                popupTitle.text = $"墓地（{state.GraveyardEntries.Count}/{state.GraveyardCapacity}）";
                foreach (GraveyardEntry entry in state.GraveyardEntries)
                {
                    PopupCardEntryView row = CreateEntry(entryIndex++);
                    row.SetGraveyardEntry(entry);
                }
                break;

            case PileType.Discard:
                BattleUIFonts.Apply(popupTitle);
                popupTitle.text = $"弃牌堆（{state.DiscardCards.Count}）";
                foreach (Card card in state.DiscardCards)
                {
                    PopupCardEntryView row = CreateEntry(entryIndex++);
                    row.SetCard(card);
                }
                break;

            case PileType.DrawPile:
                BattleUIFonts.Apply(popupTitle);
                popupTitle.text = $"抽牌堆（{state.DrawPileCards.Count}）";
                foreach (Card card in state.DrawPileCards)
                {
                    PopupCardEntryView row = CreateEntry(entryIndex++);
                    row.SetCard(card);
                }
                break;
        }

        if (emptyText != null)
            emptyText.gameObject.SetActive(cardListContent.childCount == 0);

        ScrollRect scrollRect = cardListContent.GetComponentInParent<ScrollRect>();
        if (scrollRect != null)
            scrollRect.verticalNormalizedPosition = 1f;

        EnsurePopupOnCanvas();
        pilePopup.transform.SetAsLastSibling();
        pilePopup.SetActive(true);
        BattleInputController.Instance?.SetInputEnabled(false);
    }

    private void EnsurePopupOnCanvas()
    {
        if (pilePopup == null)
            return;

        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null || pilePopup.transform.parent == canvas.transform)
            return;

        RectTransform popupRect = pilePopup.GetComponent<RectTransform>();
        pilePopup.transform.SetParent(canvas.transform, false);
        if (popupRect != null)
        {
            popupRect.anchorMin = Vector2.zero;
            popupRect.anchorMax = Vector2.one;
            popupRect.offsetMin = Vector2.zero;
            popupRect.offsetMax = Vector2.zero;
        }
    }

    public void OnShuffleClicked()
    {
        BattleManager.Instance?.ShuffleDiscardIntoDraw();
    }

    public void ClosePopup()
    {
        if (pilePopup != null)
            pilePopup.SetActive(false);

        BattleInputController.Instance?.SetInputEnabled(true);
    }

    private void Update()
    {
        if (pilePopup == null || !pilePopup.activeSelf)
            return;

        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            ClosePopup();
    }

    private void ClearCardList()
    {
        for (int i = cardListContent.childCount - 1; i >= 0; i--)
            Destroy(cardListContent.GetChild(i).gameObject);
    }

    private PopupCardEntryView CreateEntry(int index)
    {
        GameObject go = Instantiate(popupCardEntryPrefab, cardListContent);
        go.SetActive(true);
        PopupCardEntryView view = go.GetComponent<PopupCardEntryView>();
        view.SetRowStyle(index);
        return view;
    }
}
