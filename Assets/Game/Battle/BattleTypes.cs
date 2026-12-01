using System;
using System.Collections.Generic;

namespace MergeDefense
{
    public enum TowerKind { Crossbow, Fire, Lightning }
    public enum EnemyKind { Soldier, Raider, Heavy }
    public enum BattlePhase { Planning, Resolving, Victory, Defeat }
    public enum BattleSelection { None, Tower, Summon }
    public enum CellTarget { None, Move, Merge, Summon }
    public enum BattleAction { Summon, Move, Merge, Wait }

    public enum BattleStepKind
    {
        Action,
        MergeSkill,
        TowerAttack,
        EnemyAdvance,
        Breach,
        Reinforcements,
        TurnReady,
        Victory,
        Defeat
    }

    public readonly struct BoardCell
    {
        public int Row { get; }
        public int Column { get; }

        public BoardCell(int row, int column)
        {
            Row = row;
            Column = column;
        }
    }

    public sealed class TowerUnit
    {
        public TowerKind Kind { get; }
        public int Stars { get; }

        internal TowerUnit(TowerKind kind, int stars)
        {
            Kind = kind;
            Stars = stars;
        }
    }

    public readonly struct EnemySpawn
    {
        public EnemyKind Kind { get; }
        public int Column { get; }

        internal EnemySpawn(EnemyKind kind, int column)
        {
            Kind = kind;
            Column = column;
        }
    }

    public sealed class EnemyUnit
    {
        public int Id { get; }
        public EnemyKind Kind { get; }
        public int Row { get; }
        public int Column { get; }
        public int Health { get; }
        public int Speed { get; }
        internal int BreachDamage { get; }

        internal EnemyUnit(int id, EnemySpawn spawn, EnemyStats stats)
        {
            Id = id;
            Kind = spawn.Kind;
            Column = spawn.Column;
            Health = stats.Health;
            Speed = stats.Speed;
            BreachDamage = stats.BreachDamage;
        }

        private EnemyUnit(EnemyUnit source, int row, int health)
        {
            Id = source.Id;
            Kind = source.Kind;
            Row = row;
            Column = source.Column;
            Health = health;
            Speed = source.Speed;
            BreachDamage = source.BreachDamage;
        }

        internal EnemyUnit AtRow(int row) => new EnemyUnit(this, row, Health);
        internal EnemyUnit WithHealth(int health) => new EnemyUnit(this, Row, health);
    }

    public readonly struct BattleHit
    {
        public int EnemyId { get; }
        public int Row { get; }
        public int Column { get; }
        public int Damage { get; }
        public int HealthBefore { get; }
        public int HealthAfter { get; }
        public bool Defeated => HealthAfter == 0;

        internal BattleHit(EnemyUnit enemy, int damage)
        {
            EnemyId = enemy.Id;
            Row = enemy.Row;
            Column = enemy.Column;
            Damage = damage;
            HealthBefore = enemy.Health;
            HealthAfter = Math.Max(0, enemy.Health - damage);
        }
    }

    public readonly struct EnemyMove
    {
        public int EnemyId { get; }
        public int Column { get; }
        public int FromRow { get; }
        public int ToRow { get; }

        internal EnemyMove(EnemyUnit enemy)
        {
            EnemyId = enemy.Id;
            Column = enemy.Column;
            FromRow = enemy.Row;
            ToRow = enemy.Row + enemy.Speed;
        }
    }

    public sealed class BattleStep
    {
        public BattleStepKind Kind { get; }
        public BattleAction? Action { get; }
        public BoardCell? TowerCell { get; }
        public BoardCell? SourceCell { get; }
        public TowerKind? TowerKind { get; }
        public IReadOnlyList<BattleHit> Hits { get; }
        public IReadOnlyList<EnemyMove> Moves { get; }
        public int BaseDamage { get; }
        public IReadOnlyList<EnemyUnit> SpawnedEnemies { get; }

        internal BattleStep(
            BattleStepKind kind,
            BattleAction? action = null,
            BoardCell? towerCell = null,
            BoardCell? sourceCell = null,
            TowerKind? towerKind = null,
            IReadOnlyList<BattleHit> hits = null,
            IReadOnlyList<EnemyMove> moves = null,
            int baseDamage = 0,
            IReadOnlyList<EnemyUnit> spawnedEnemies = null)
        {
            Kind = kind;
            Action = action;
            TowerCell = towerCell;
            SourceCell = sourceCell;
            TowerKind = towerKind;
            Hits = hits ?? Array.Empty<BattleHit>();
            Moves = moves ?? Array.Empty<EnemyMove>();
            BaseDamage = baseDamage;
            SpawnedEnemies = spawnedEnemies ?? Array.Empty<EnemyUnit>();
        }
    }
}
