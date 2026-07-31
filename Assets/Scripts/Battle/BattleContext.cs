using System.Collections.Generic;
using UnityEngine;

public class BattleContext
{
    public Board board;
    public List<Card> hand;
    public List<Card> drawPile;
    public bool isPlayerSide;
    public BattleManager battleManager;
    public Card playingCard;

    public BattleContext(BattleManager battleManager, bool isPlayerSide = true)
    {
        this.battleManager = battleManager;
        this.isPlayerSide = isPlayerSide;
        board = battleManager.board;
        hand = battleManager.hand;
        drawPile = battleManager.drawPile;
    }
}
