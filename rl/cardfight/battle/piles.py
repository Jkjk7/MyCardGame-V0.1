"""Graveyard and discard pile."""

from __future__ import annotations

from dataclasses import dataclass, field
import random

from cardfight.battle.card import Card


@dataclass
class GraveyardEntry:
    card: Card
    turns_remaining: int


@dataclass
class Graveyard:
    capacity: int
    entries: list[GraveyardEntry] = field(default_factory=list)

    def try_add(self, card: Card, revive_turns: int) -> bool:
        if len(self.entries) >= self.capacity:
            return False
        self.entries.append(GraveyardEntry(card=card, turns_remaining=revive_turns))
        return True

    def tick_and_collect_revived(self) -> list[Card]:
        revived: list[Card] = []
        remaining: list[GraveyardEntry] = []
        for entry in self.entries:
            entry.turns_remaining -= 1
            if entry.turns_remaining <= 0:
                revived.append(entry.card)
            else:
                remaining.append(entry)
        self.entries = remaining
        return revived


@dataclass
class DiscardPile:
    cards: list[Card] = field(default_factory=list)

    def add(self, card: Card) -> None:
        self.cards.append(card)

    def shuffle_into_draw_pile(self, draw_pile: list[Card], rng: random.Random) -> None:
        draw_pile.extend(self.cards)
        self.cards.clear()
        rng.shuffle(draw_pile)
