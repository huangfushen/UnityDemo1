using System;

namespace MergeDefense
{
    [Serializable]
    public sealed class BattleConfig
    {
        public const int Columns = 6;
        public const int DefenderRows = 2;
        public const int EnemyRows = 4;

        public int StartingBaseHealth = 6;

        public TowerStats Crossbow = new TowerStats(0, 2, 3, false, 0, 2);
        public TowerStats Fire = new TowerStats(1, 1, 2, true, 1, 2);
        public TowerStats Lightning = new TowerStats(2, 1, 2, false, Columns - 1, 1);

        public EnemyStats Soldier = new EnemyStats(4, 1, 1);
        public EnemyStats Raider = new EnemyStats(3, 2, 1);
        public EnemyStats Heavy = new EnemyStats(8, 1, 2);

        public TowerPlacement[] StartingTowers =
        {
            new TowerPlacement(TowerKind.Crossbow, 1, 3),
            new TowerPlacement(TowerKind.Fire, 1, 4)
        };

        public TowerKind[] SummonQueue =
        {
            TowerKind.Crossbow, TowerKind.Fire, TowerKind.Lightning,
            TowerKind.Crossbow, TowerKind.Lightning, TowerKind.Fire
        };

        public int[] WaveStartTurns = { 1, 6, 10 };

        public ScheduledEnemy[] EnemySchedule =
        {
            new ScheduledEnemy(1, EnemyKind.Soldier, 3),
            new ScheduledEnemy(2, EnemyKind.Soldier, 4),
            new ScheduledEnemy(3, EnemyKind.Raider, 2),
            new ScheduledEnemy(4, EnemyKind.Soldier, 5),
            new ScheduledEnemy(6, EnemyKind.Heavy, 3),
            new ScheduledEnemy(7, EnemyKind.Raider, 6),
            new ScheduledEnemy(8, EnemyKind.Soldier, 1),
            new ScheduledEnemy(8, EnemyKind.Soldier, 4),
            new ScheduledEnemy(9, EnemyKind.Heavy, 5),
            new ScheduledEnemy(10, EnemyKind.Raider, 2),
            new ScheduledEnemy(10, EnemyKind.Soldier, 5),
            new ScheduledEnemy(11, EnemyKind.Soldier, 3),
            new ScheduledEnemy(11, EnemyKind.Soldier, 4),
            new ScheduledEnemy(12, EnemyKind.Heavy, 2),
            new ScheduledEnemy(12, EnemyKind.Raider, 6),
            new ScheduledEnemy(13, EnemyKind.Soldier, 1),
            new ScheduledEnemy(13, EnemyKind.Heavy, 5)
        };

        internal TowerStats GetTowerStats(TowerKind kind)
        {
            switch (kind)
            {
                case TowerKind.Crossbow: return Crossbow;
                case TowerKind.Fire: return Fire;
                case TowerKind.Lightning: return Lightning;
                default: throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }

        internal EnemyStats GetEnemyStats(EnemyKind kind)
        {
            switch (kind)
            {
                case EnemyKind.Soldier: return Soldier;
                case EnemyKind.Raider: return Raider;
                case EnemyKind.Heavy: return Heavy;
                default: throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }

        internal BattleConfig Copy()
        {
            var copy = (BattleConfig)MemberwiseClone();
            copy.StartingTowers = (TowerPlacement[])StartingTowers.Clone();
            copy.SummonQueue = (TowerKind[])SummonQueue.Clone();
            copy.WaveStartTurns = (int[])WaveStartTurns.Clone();
            copy.EnemySchedule = (ScheduledEnemy[])EnemySchedule.Clone();
            return copy;
        }
    }

    [Serializable]
    public struct TowerStats
    {
        public int AttackRadius;
        public int OneStarDamage;
        public int TwoStarDamage;
        public bool AttackSameRow;
        public int MergeRadius;
        public int MergeDamage;

        public TowerStats(
            int attackRadius, int oneStarDamage, int twoStarDamage,
            bool attackSameRow, int mergeRadius, int mergeDamage)
        {
            AttackRadius = attackRadius;
            OneStarDamage = oneStarDamage;
            TwoStarDamage = twoStarDamage;
            AttackSameRow = attackSameRow;
            MergeRadius = mergeRadius;
            MergeDamage = mergeDamage;
        }
    }

    [Serializable]
    public struct EnemyStats
    {
        public int Health;
        public int Speed;
        public int BreachDamage;

        public EnemyStats(int health, int speed, int breachDamage)
        {
            Health = health;
            Speed = speed;
            BreachDamage = breachDamage;
        }
    }

    [Serializable]
    public struct TowerPlacement
    {
        public TowerKind Kind;
        public int RowNumber;
        public int ColumnNumber;

        public TowerPlacement(TowerKind kind, int rowNumber, int columnNumber)
        {
            Kind = kind;
            RowNumber = rowNumber;
            ColumnNumber = columnNumber;
        }
    }

    [Serializable]
    public struct ScheduledEnemy
    {
        public int Turn;
        public EnemyKind Kind;
        public int ColumnNumber;

        public ScheduledEnemy(int turn, EnemyKind kind, int columnNumber)
        {
            Turn = turn;
            Kind = kind;
            ColumnNumber = columnNumber;
        }
    }
}
