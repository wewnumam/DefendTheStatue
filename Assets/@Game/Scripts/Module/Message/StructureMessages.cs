using UnityEngine;

namespace ProjectTA.Message
{
    /// <summary>
    /// GDD §7/§9: monsters chew walls and towers. The monster pool names the structure by its build
    /// slot, never by list index, so a destroyed-and-rebuilt structure cannot inherit old health.
    /// </summary>
    public struct RequestTowerDamageMessage
    {
        public RequestTowerDamageMessage(int territoryIndex, int cornerIndex, float amount, Vector2 hitPosition)
        {
            TerritoryIndex = territoryIndex;
            CornerIndex = cornerIndex;
            Amount = amount;
            HitPosition = hitPosition;
        }

        public int TerritoryIndex { get; }
        public int CornerIndex { get; }
        public float Amount { get; }
        public Vector2 HitPosition { get; }
    }

    public struct RequestWallDamageMessage
    {
        public RequestWallDamageMessage(int territoryIndex, int segmentIndex, float amount, Vector2 hitPosition)
        {
            TerritoryIndex = territoryIndex;
            SegmentIndex = segmentIndex;
            Amount = amount;
            HitPosition = hitPosition;
        }

        public int TerritoryIndex { get; }
        public int SegmentIndex { get; }
        public float Amount { get; }
        public Vector2 HitPosition { get; }
    }

    public struct TowerDamagedMessage
    {
        public TowerDamagedMessage(int territoryIndex, int cornerIndex, Vector2 position, float health, float maxHealth)
        {
            TerritoryIndex = territoryIndex;
            CornerIndex = cornerIndex;
            Position = position;
            Health = health;
            MaxHealth = maxHealth;
        }

        public int TerritoryIndex { get; }
        public int CornerIndex { get; }
        public Vector2 Position { get; }
        public float Health { get; }
        public float MaxHealth { get; }
    }

    public struct TowerDestroyedMessage
    {
        public TowerDestroyedMessage(int territoryIndex, int cornerIndex, Vector2 position)
        {
            TerritoryIndex = territoryIndex;
            CornerIndex = cornerIndex;
            Position = position;
        }

        public int TerritoryIndex { get; }
        public int CornerIndex { get; }
        public Vector2 Position { get; }
    }

    public struct WallDamagedMessage
    {
        public WallDamagedMessage(int territoryIndex, int segmentIndex, Vector2 position, float health, float maxHealth)
        {
            TerritoryIndex = territoryIndex;
            SegmentIndex = segmentIndex;
            Position = position;
            Health = health;
            MaxHealth = maxHealth;
        }

        public int TerritoryIndex { get; }
        public int SegmentIndex { get; }
        public Vector2 Position { get; }
        public float Health { get; }
        public float MaxHealth { get; }
    }

    public struct WallDestroyedMessage
    {
        public WallDestroyedMessage(int territoryIndex, int segmentIndex, Vector2 position)
        {
            TerritoryIndex = territoryIndex;
            SegmentIndex = segmentIndex;
            Position = position;
        }

        public int TerritoryIndex { get; }
        public int SegmentIndex { get; }
        public Vector2 Position { get; }
    }
}
