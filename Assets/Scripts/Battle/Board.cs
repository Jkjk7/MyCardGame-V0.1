using System.Collections.Generic;
using UnityEngine;

public class Board
{
    public const int DefaultTotalRows = 4;
    public const int DefaultRowsPerSide = 2;
    public const int DefaultCols = 4;

    public int rowCount = DefaultTotalRows;
    public int columnCount = DefaultCols;

    private readonly Dictionary<Vector2Int, Unit> cells = new Dictionary<Vector2Int, Unit>();
    private readonly Dictionary<Vector2Int, TileState> tiles = new Dictionary<Vector2Int, TileState>();

    public int RowsPerSide => Mathf.Max(1, rowCount / 2);

    public int GetTerritoryMinRow(bool isPlayerSide) => isPlayerSide ? 0 : rowCount / 2;

    public int GetTerritoryMaxRow(bool isPlayerSide) => isPlayerSide ? rowCount / 2 - 1 : rowCount - 1;

    public int GetPlayerBackRow() => GetTerritoryMinRow(true);

    public int GetEnemyBackRow() => GetTerritoryMaxRow(false);

    public int GetFrontRow(bool isPlayerSide) => isPlayerSide ? GetTerritoryMaxRow(true) : GetTerritoryMinRow(false);

    public TileState GetTile(Vector2Int pos)
    {
        if (!tiles.TryGetValue(pos, out TileState tile))
        {
            tile = new TileState();
            tiles[pos] = tile;
        }

        return tile;
    }

    public void SetTile(Vector2Int pos, TileType type)
    {
        TileState tile = GetTile(pos);
        if (type == TileType.Entangle)
            tile.ApplyEntangle();
        else
            tile.type = type;
    }

    public bool IsEntanglingTile(Vector2Int pos) => GetTile(pos).type == TileType.Entangle;

    public bool BlocksNormalMovement(Unit unit) =>
        unit != null && IsEntanglingTile(unit.gridPosition);

    public List<Vector2Int> GetAllPositions()
    {
        var result = new List<Vector2Int>();
        for (int y = 0; y < rowCount; y++)
        {
            for (int x = 0; x < columnCount; x++)
                result.Add(new Vector2Int(x, y));
        }

        return result;
    }

    public List<Vector2Int> GetEntangleTilePositions()
    {
        var result = new List<Vector2Int>();
        foreach (Vector2Int pos in GetAllPositions())
        {
            if (GetTile(pos).type == TileType.Entangle)
                result.Add(pos);
        }

        return result;
    }

    public void ShrinkColumns(int newColumnCount)
    {
        if (newColumnCount < 1)
            newColumnCount = 1;

        var unitsToRemove = new List<Unit>();
        foreach (Unit unit in GetAllUnits())
        {
            if (unit.gridPosition.x >= newColumnCount)
                unitsToRemove.Add(unit);
        }

        foreach (Unit unit in unitsToRemove)
            BattleManager.Instance.HandleUnitDeath(unit);

        var cellKeys = new List<Vector2Int>(cells.Keys);
        foreach (Vector2Int pos in cellKeys)
        {
            if (pos.x >= newColumnCount)
                cells.Remove(pos);
        }

        var tileKeys = new List<Vector2Int>(tiles.Keys);
        foreach (Vector2Int pos in tileKeys)
        {
            if (pos.x >= newColumnCount)
                tiles.Remove(pos);
        }

        columnCount = newColumnCount;
        Debug.Log($"[棋盘] 缩减至 {rowCount}x{newColumnCount}");
    }

    public Unit GetUnitAt(Vector2Int pos)
    {
        return cells.TryGetValue(pos, out Unit unit) ? unit : null;
    }

    public bool IsEmpty(Vector2Int pos)
    {
        return IsValidPosition(pos) && !cells.ContainsKey(pos);
    }

    public bool IsPlayerTerritory(Vector2Int pos)
    {
        return pos.y >= GetTerritoryMinRow(true) && pos.y <= GetTerritoryMaxRow(true);
    }

    public bool IsEnemyTerritory(Vector2Int pos)
    {
        return pos.y >= GetTerritoryMinRow(false) && pos.y <= GetTerritoryMaxRow(false);
    }

    public bool IsFrontRow(Vector2Int pos, bool isPlayerSide)
    {
        if (isPlayerSide && !IsPlayerTerritory(pos))
            return false;

        if (!isPlayerSide && !IsEnemyTerritory(pos))
            return false;

        return pos.y == GetFrontRow(isPlayerSide);
    }

    public bool IsOrthogonallyAdjacent(Vector2Int from, Vector2Int to)
    {
        return Mathf.Abs(from.x - to.x) + Mathf.Abs(from.y - to.y) == 1;
    }

    public bool PlaceUnit(Unit unit, Vector2Int pos)
    {
        if (!IsEmpty(pos))
            return false;

        if (unit.isPlayerSide && !IsPlayerTerritory(pos))
            return false;

        if (!unit.isPlayerSide && !IsEnemyTerritory(pos))
            return false;

        unit.gridPosition = pos;
        cells[pos] = unit;
        unit.OnEnterField();
        ProcessTerrainOnEnter(unit, pos);
        return true;
    }

    public bool MoveUnit(Vector2Int from, Vector2Int to)
    {
        if (!IsValidPosition(from) || !IsValidPosition(to))
            return false;

        if (!cells.TryGetValue(from, out Unit unit))
            return false;

        if (!IsEmpty(to))
            return false;

        if (unit.isPlayerSide && !IsPlayerTerritory(to))
            return false;

        if (!unit.isPlayerSide && !IsEnemyTerritory(to))
            return false;

        cells.Remove(from);
        unit.gridPosition = to;
        cells[to] = unit;
        ProcessTerrainOnEnter(unit, to);
        return true;
    }

    private static void ProcessTerrainOnEnter(Unit unit, Vector2Int pos)
    {
        if (BattleManager.Instance != null)
            BattleManager.Instance.ProcessTerrainOnEnter(unit, pos);
    }

    public void RemoveUnit(Unit unit)
    {
        unit.OnLeaveField();
        if (cells.ContainsKey(unit.gridPosition))
            cells.Remove(unit.gridPosition);
    }

    public List<Unit> GetAllUnits()
    {
        return new List<Unit>(cells.Values);
    }

    public int CountUnits(bool playerSide)
    {
        int count = 0;
        foreach (Unit unit in cells.Values)
        {
            if (unit.isPlayerSide == playerSide)
                count++;
        }

        return count;
    }

    public int CountEnemyUnits() => CountUnits(false);

    public List<Vector2Int> GetEmptyCells(bool playerSide, bool backRowOnly = false)
    {
        var result = new List<Vector2Int>();
        int minRow = GetTerritoryMinRow(playerSide);
        int maxRow = GetTerritoryMaxRow(playerSide);

        if (backRowOnly)
            minRow = maxRow = playerSide ? GetTerritoryMinRow(true) : GetTerritoryMaxRow(false);

        for (int y = minRow; y <= maxRow; y++)
        {
            for (int x = 0; x < columnCount; x++)
            {
                var pos = new Vector2Int(x, y);
                if (IsEmpty(pos))
                    result.Add(pos);
            }
        }

        return result;
    }

    public int EnemyFrontRow => GetFrontRow(isPlayerSide: false);

    public Unit GetFrontPlayerUnit(int col)
    {
        if (col < 0 || col >= columnCount)
            return null;

        return GetUnitAt(new Vector2Int(col, GetFrontRow(isPlayerSide: true)));
    }

    /// <summary>获取某列当前最靠前的防守单位（前排优先，前排死亡后返回后排）。</summary>
    public Unit GetNextUnitInColumn(int col, bool isPlayerSide)
    {
        if (col < 0 || col >= columnCount)
            return null;

        int frontRow = GetFrontRow(isPlayerSide);
        Unit front = GetUnitAt(new Vector2Int(col, frontRow));
        if (front != null)
            return front;

        int minRow = GetTerritoryMinRow(isPlayerSide);
        int maxRow = GetTerritoryMaxRow(isPlayerSide);
        for (int y = minRow; y <= maxRow; y++)
        {
            if (y == frontRow)
                continue;

            Unit back = GetUnitAt(new Vector2Int(col, y));
            if (back != null)
                return back;
        }

        return null;
    }

    public List<Vector2Int> GetReachablePositions(Unit unit, int moveCost)
    {
        var result = new List<Vector2Int>();
        if (moveCost <= 0 || BlocksNormalMovement(unit))
            return result;

        var visited = new HashSet<Vector2Int> { unit.gridPosition };
        var queue = new Queue<(Vector2Int pos, int cost)>();
        queue.Enqueue((unit.gridPosition, 0));

        while (queue.Count > 0)
        {
            (Vector2Int pos, int cost) current = queue.Dequeue();
            if (current.cost > 0)
                result.Add(current.pos);

            if (current.cost >= moveCost)
                continue;

            foreach (Vector2Int next in GetAdjacentEmptyCells(current.pos, unit.isPlayerSide))
            {
                if (visited.Add(next))
                    queue.Enqueue((next, current.cost + 1));
            }
        }

        return result;
    }

    public List<Vector2Int> GetAdjacentEmptyEnemyPositions(Vector2Int from)
    {
        return GetAdjacentEmptyCells(from, playerSide: false);
    }

    public List<Vector2Int> GetAdjacentEmptyCells(Vector2Int from, bool playerSide)
    {
        var result = new List<Vector2Int>();
        var directions = new[]
        {
            new Vector2Int(0, 1),
            new Vector2Int(0, -1),
            new Vector2Int(1, 0),
            new Vector2Int(-1, 0)
        };

        foreach (Vector2Int dir in directions)
        {
            Vector2Int to = from + dir;
            if (playerSide && IsPlayerTerritory(to) && IsEmpty(to))
                result.Add(to);
            else if (!playerSide && IsEnemyTerritory(to) && IsEmpty(to))
                result.Add(to);
        }

        return result;
    }

    public List<Unit> GetAdjacentUnits(Vector2Int from, bool isPlayerSide, bool includeSelf = false)
    {
        var result = new List<Unit>();
        var directions = new[]
        {
            new Vector2Int(0, 1),
            new Vector2Int(0, -1),
            new Vector2Int(1, 0),
            new Vector2Int(-1, 0)
        };

        foreach (Vector2Int dir in directions)
        {
            Unit unit = GetUnitAt(from + dir);
            if (unit == null || unit.isPlayerSide != isPlayerSide)
                continue;

            result.Add(unit);
        }

        if (includeSelf)
        {
            Unit self = GetUnitAt(from);
            if (self != null && self.isPlayerSide == isPlayerSide && !result.Contains(self))
                result.Add(self);
        }

        return result;
    }

    public int GetBackRow(bool isPlayerSide) =>
        isPlayerSide ? GetPlayerBackRow() : GetEnemyBackRow();

    public bool CanKnockbackUnit(Unit unit)
    {
        if (unit == null)
            return false;

        int backRow = GetBackRow(unit.isPlayerSide);
        if (unit.gridPosition.y == backRow)
            return false;

        Vector2Int dest = GetKnockbackDestination(unit);
        return IsValidPosition(dest) && IsEmpty(dest);
    }

    public bool TryKnockbackUnit(Unit unit)
    {
        if (!CanKnockbackUnit(unit))
            return false;

        Vector2Int from = unit.gridPosition;
        Vector2Int to = GetKnockbackDestination(unit);
        return MoveUnit(from, to);
    }

    private Vector2Int GetKnockbackDestination(Unit unit)
    {
        int direction = unit.isPlayerSide ? -1 : 1;
        return unit.gridPosition + new Vector2Int(0, direction);
    }

    private bool IsValidPosition(Vector2Int pos)
    {
        return pos.x >= 0 && pos.x < columnCount && pos.y >= 0 && pos.y < rowCount;
    }
}
