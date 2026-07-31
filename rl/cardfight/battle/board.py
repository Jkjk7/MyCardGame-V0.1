"""Board grid logic."""

from __future__ import annotations

from dataclasses import dataclass, field
from enum import Enum, auto
from typing import Optional

from cardfight.battle.unit import Unit


class TileType(Enum):
    Normal = auto()
    Entangle = auto()


@dataclass
class TileState:
    tile_type: TileType = TileType.Normal


@dataclass
class Board:
    row_count: int = 4
    column_count: int = 4
    cells: dict[tuple[int, int], Unit] = field(default_factory=dict)
    tiles: dict[tuple[int, int], TileState] = field(default_factory=dict)

    @property
    def rows_per_side(self) -> int:
        return max(1, self.row_count // 2)

    def territory_min_row(self, player_side: bool) -> int:
        return 0 if player_side else self.row_count // 2

    def territory_max_row(self, player_side: bool) -> int:
        return self.row_count // 2 - 1 if player_side else self.row_count - 1

    def front_row(self, player_side: bool) -> int:
        return self.territory_max_row(player_side) if player_side else self.territory_min_row(False)

    def back_row(self, player_side: bool) -> int:
        return self.territory_min_row(player_side) if player_side else self.territory_max_row(False)

    def is_valid(self, x: int, y: int) -> bool:
        return 0 <= x < self.column_count and 0 <= y < self.row_count

    def is_player_territory(self, x: int, y: int) -> bool:
        return self.territory_min_row(True) <= y <= self.territory_max_row(True)

    def is_enemy_territory(self, x: int, y: int) -> bool:
        return self.territory_min_row(False) <= y <= self.territory_max_row(False)

    def is_front_row(self, x: int, y: int, player_side: bool) -> bool:
        if player_side and not self.is_player_territory(x, y):
            return False
        if not player_side and not self.is_enemy_territory(x, y):
            return False
        return y == self.front_row(player_side)

    def get_unit_at(self, x: int, y: int) -> Optional[Unit]:
        return self.cells.get((x, y))

    def is_empty(self, x: int, y: int) -> bool:
        return self.is_valid(x, y) and (x, y) not in self.cells

    def get_empty_cells(self, player_side: bool) -> list[tuple[int, int]]:
        result: list[tuple[int, int]] = []
        for y in range(self.territory_min_row(player_side), self.territory_max_row(player_side) + 1):
            for x in range(self.column_count):
                if self.is_empty(x, y):
                    result.append((x, y))
        return result

    def get_all_units(self) -> list[Unit]:
        return list(self.cells.values())

    def count_enemy_units(self) -> int:
        return sum(1 for u in self.cells.values() if not u.is_player_side)

    def place_unit(self, unit: Unit, x: int, y: int) -> bool:
        if not self.is_empty(x, y):
            return False
        if unit.is_player_side and not self.is_player_territory(x, y):
            return False
        if not unit.is_player_side and not self.is_enemy_territory(x, y):
            return False
        unit.grid_x, unit.grid_y = x, y
        self.cells[(x, y)] = unit
        return True

    def move_unit(self, fx: int, fy: int, tx: int, ty: int) -> bool:
        unit = self.get_unit_at(fx, fy)
        if not unit or not self.is_empty(tx, ty):
            return False
        if unit.is_player_side and not self.is_player_territory(tx, ty):
            return False
        if not unit.is_player_side and not self.is_enemy_territory(tx, ty):
            return False
        del self.cells[(fx, fy)]
        unit.grid_x, unit.grid_y = tx, ty
        self.cells[(tx, ty)] = unit
        return True

    def remove_unit(self, unit: Unit) -> None:
        pos = (unit.grid_x, unit.grid_y)
        if pos in self.cells:
            del self.cells[pos]

    def get_adjacent_empty_cells(self, x: int, y: int, player_side: bool) -> list[tuple[int, int]]:
        dirs = [(0, 1), (0, -1), (1, 0), (-1, 0)]
        result: list[tuple[int, int]] = []
        for dx, dy in dirs:
            nx, ny = x + dx, y + dy
            if player_side and self.is_player_territory(nx, ny) and self.is_empty(nx, ny):
                result.append((nx, ny))
            elif not player_side and self.is_enemy_territory(nx, ny) and self.is_empty(nx, ny):
                result.append((nx, ny))
        return result

    def get_next_unit_in_column(self, col: int, player_side: bool) -> Optional[Unit]:
        front = self.front_row(player_side)
        u = self.get_unit_at(col, front)
        if u:
            return u
        for y in range(self.territory_min_row(player_side), self.territory_max_row(player_side) + 1):
            if y == front:
                continue
            u = self.get_unit_at(col, y)
            if u:
                return u
        return None

    def can_knockback_unit(self, unit: Unit) -> bool:
        back = self.back_row(unit.is_player_side)
        if unit.grid_y == back:
            return False
        direction = -1 if unit.is_player_side else 1
        dest = (unit.grid_x, unit.grid_y + direction)
        return self.is_valid(*dest) and self.is_empty(*dest)

    def try_knockback_unit(self, unit: Unit) -> bool:
        if not self.can_knockback_unit(unit):
            return False
        direction = -1 if unit.is_player_side else 1
        return self.move_unit(unit.grid_x, unit.grid_y, unit.grid_x, unit.grid_y + direction)
