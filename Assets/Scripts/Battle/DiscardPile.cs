using System.Collections.Generic;

public class DiscardPile
{
    public List<Card> cards = new List<Card>();

    public void Add(Card card)
    {
        cards.Add(card);
    }

    /// <summary>
    /// 将弃牌堆全部卡牌并入抽牌堆，再对抽牌堆整体洗牌，并清空弃牌堆。
    /// </summary>
    public void ShuffleIntoDrawPile(List<Card> drawPile, System.Random rng)
    {
        // TODO: 未来在调用此方法前，应先检查并扣除相应成本（行动点/血量/牺牲随从等），
        //       具体成本类型待定，可能因职业不同而设计不同方法。
        if (cards.Count == 0)
            return;

        drawPile.AddRange(cards);
        BattleUtils.Shuffle(drawPile, rng);
        cards.Clear();
    }
}
