using System;
using System.Collections.Generic;

public class ShopCardOffer
{
    public string cardId;

    public int Price => CardPoolRegistry.GetPrice(cardId);
    public string RarityLabel => CardPoolRegistry.GetRarityLabel(cardId);
}

public class ShopInventory
{
    public List<ShopCardOffer> cards = new List<ShopCardOffer>();
    public List<RelicDefinition> relics = new List<RelicDefinition>();

    public static ShopInventory Generate(int seed, List<string> ownedRelics)
    {
        var rng = new Random(seed);
        var inventory = new ShopInventory();

        var cardPool = new List<string>(CardPoolRegistry.GetAllIds());

        while (inventory.cards.Count < 3 && cardPool.Count > 0)
        {
            int index = rng.Next(cardPool.Count);
            string cardId = cardPool[index];
            cardPool.RemoveAt(index);
            inventory.cards.Add(new ShopCardOffer { cardId = cardId });
        }

        var relicPool = new List<RelicDefinition>(RelicRegistry.GetAll());
        relicPool.RemoveAll(r => ownedRelics != null && ownedRelics.Contains(r.id));

        while (inventory.relics.Count < 2 && relicPool.Count > 0)
        {
            int index = rng.Next(relicPool.Count);
            inventory.relics.Add(relicPool[index]);
            relicPool.RemoveAt(index);
        }

        return inventory;
    }
}
