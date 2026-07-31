using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class HandView : MonoBehaviour
{
    public GameObject handCardPrefab;
    public Transform handRoot;
    public float cardSpacing = 100f;
    public Button endTurnButton;
    public Button cancelButton;

    private readonly List<HandCardView> cardViews = new();

    public void RefreshHand(List<Card> hand)
    {
        foreach (HandCardView view in cardViews)
        {
            if (view != null)
                Destroy(view.gameObject);
        }

        cardViews.Clear();

        if (handCardPrefab == null || handRoot == null)
            return;

        if (hand == null || hand.Count == 0)
            return;

        float totalWidth = (hand.Count - 1) * cardSpacing;
        float startX = -totalWidth / 2f;

        for (int i = 0; i < hand.Count; i++)
        {
            GameObject go = Instantiate(handCardPrefab, handRoot);
            go.SetActive(true);
            var view = go.GetComponent<HandCardView>();
            go.transform.localPosition = new Vector3(startX + i * cardSpacing, 0f, 0f);
            view.SetCard(hand[i], i);
            cardViews.Add(view);
        }
    }

    public void SetCardSelected(int index, bool selected)
    {
        if (index >= 0 && index < cardViews.Count)
            cardViews[index].SetSelected(selected);
    }

    public void ClearAllSelected()
    {
        foreach (HandCardView view in cardViews)
            view.SetSelected(false);
    }
}
