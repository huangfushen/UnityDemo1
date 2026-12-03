using System;
using System.Collections.Generic;

namespace MergeDefense
{
    public sealed class BattleState
    {
        private readonly BattleConfig config;
        private readonly int lastSpawnTurn;
        private readonly TowerUnit[,] towers = new TowerUnit[BattleConfig.DefenderRows, BattleConfig.Columns];
        private readonly List<EnemyUnit> enemies = new List<EnemyUnit>();
        private readonly Dictionary<int, IReadOnlyList<EnemySpawn>> spawnsByTurn;

        private int summonIndex;
        private int lastEnemyId;
        private IEnumerator<BattleStep> resolution;

        public int Turn { get; private set; } = 1;
        public int Wave { get; private set; } = 1;
        public int WaveCount => config.WaveStartTurns.Length;
        public int BaseHealth { get; private set; }
        public int MaxBaseHealth => config.StartingBaseHealth;
        public BattlePhase Phase { get; private set; } = BattlePhase.Planning;
        public BattleSelection Selection { get; private set; }
        public BoardCell? SelectedCell { get; private set; }
        public TowerKind NextSummon => GetUpcomingSummon(0);
        public IReadOnlyList<EnemySpawn> NextSpawns { get; private set; }
        public IReadOnlyList<EnemyUnit> Enemies { get; }
        public string Feedback { get; private set; } = string.Empty;

        public TowerKind GetUpcomingSummon(int offset)
        {
            if (offset < 0)
                throw new ArgumentOutOfRangeException(nameof(offset));

            int queueLength = config.SummonQueue.Length;
            return config.SummonQueue[(summonIndex + offset % queueLength) % queueLength];
        }

        public TowerStats GetTowerStats(TowerKind kind) => config.GetTowerStats(kind);

        public EnemyStats GetEnemyStats(EnemyKind kind) => config.GetEnemyStats(kind);

        public BattleState(BattleConfig config = null)
        {
            this.config = (config ?? new BattleConfig()).Copy();
            if (this.config.SummonQueue.Length == 0 || this.config.WaveStartTurns.Length == 0)
                throw new ArgumentException("The summon queue and wave schedule require at least one entry.", nameof(config));

            BaseHealth = MaxBaseHealth;
            Enemies = enemies.AsReadOnly();

            foreach (var placement in this.config.StartingTowers)
                towers[placement.RowNumber - 1, placement.ColumnNumber - 1] = new TowerUnit(placement.Kind, 1);

            var schedule = new Dictionary<int, List<EnemySpawn>>();
            foreach (var entry in this.config.EnemySchedule)
            {
                if (!schedule.TryGetValue(entry.Turn, out var spawns))
                {
                    spawns = new List<EnemySpawn>();
                    schedule.Add(entry.Turn, spawns);
                }

                spawns.Add(new EnemySpawn(entry.Kind, entry.ColumnNumber - 1));
                lastSpawnTurn = Math.Max(lastSpawnTurn, entry.Turn);
            }

            spawnsByTurn = new Dictionary<int, IReadOnlyList<EnemySpawn>>();
            foreach (var entry in schedule)
                spawnsByTurn.Add(entry.Key, entry.Value.AsReadOnly());

            SpawnEnemies(GetSpawns(Turn));
            NextSpawns = GetSpawns(Turn + 1);
        }

        public TowerUnit GetTower(int row, int column)
        {
            return IsDefenderCell(row, column) ? towers[row, column] : null;
        }

        public CellTarget GetCellTarget(int row, int column)
        {
            if (Phase != BattlePhase.Planning || !IsDefenderCell(row, column))
                return CellTarget.None;

            var target = towers[row, column];
            if (Selection == BattleSelection.Summon)
                return target == null ? CellTarget.Summon : CellTarget.None;

            if (!SelectedCell.HasValue)
                return CellTarget.None;

            var from = SelectedCell.Value;
            if (from.Row == row && from.Column == column)
                return CellTarget.None;

            if (target == null)
                return CellTarget.Move;

            var source = towers[from.Row, from.Column];
            return source.Kind == target.Kind && source.Stars == 1 && target.Stars == 1
                ? CellTarget.Merge
                : CellTarget.None;
        }

        public bool IsColumnCovered(int column)
        {
            if (!SelectedCell.HasValue || column < 0 || column >= BattleConfig.Columns)
                return false;

            var from = SelectedCell.Value;
            var stats = config.GetTowerStats(towers[from.Row, from.Column].Kind);
            return InRange(from.Column, column, stats.AttackRadius);
        }

        public bool ClickSummon()
        {
            if (Phase != BattlePhase.Planning)
                return false;

            if (Selection == BattleSelection.Summon)
                return CancelSelection();

            foreach (var tower in towers)
            {
                if (tower == null)
                {
                    Selection = BattleSelection.Summon;
                    SelectedCell = null;
                    Feedback = string.Empty;
                    return true;
                }
            }

            return SetFeedback("布阵区已满。");
        }

        public bool ClickCell(int row, int column)
        {
            if (Phase != BattlePhase.Planning || !IsDefenderCell(row, column))
                return false;

            var cell = new BoardCell(row, column);
            var tower = towers[row, column];
            var from = SelectedCell;

            switch (GetCellTarget(row, column))
            {
                case CellTarget.Summon:
                    var kind = NextSummon;
                    towers[row, column] = new TowerUnit(kind, 1);
                    summonIndex = (summonIndex + 1) % config.SummonQueue.Length;
                    return BeginResolution(BattleAction.Summon, cell, towerKind: kind);

                case CellTarget.Move:
                    var source = from.Value;
                    var movingTower = towers[source.Row, source.Column];
                    towers[source.Row, source.Column] = null;
                    towers[row, column] = movingTower;
                    return BeginResolution(BattleAction.Move, cell, source, movingTower.Kind);

                case CellTarget.Merge:
                    var mergeSource = from.Value;
                    towers[mergeSource.Row, mergeSource.Column] = null;
                    towers[row, column] = new TowerUnit(tower.Kind, 2);
                    return BeginResolution(BattleAction.Merge, cell, mergeSource, tower.Kind);
            }

            if (Selection == BattleSelection.Summon)
                return SetFeedback("只能在空格召唤。");

            if (from.HasValue)
            {
                var selected = from.Value;
                if (selected.Row == row && selected.Column == column)
                    return CancelSelection();

                var selectedTower = towers[selected.Row, selected.Column];
                if (selectedTower.Kind != tower.Kind)
                    return SetFeedback("只能合成同类塔。");
                if (selectedTower.Stars != tower.Stars)
                    return SetFeedback("只能合成同星级的塔。");
                return SetFeedback("已达最高星级。");
            }

            if (tower == null)
                return SetFeedback("请先选择塔或召唤。");

            Selection = BattleSelection.Tower;
            SelectedCell = cell;
            Feedback = string.Empty;
            return true;
        }

        public bool ClickWait()
        {
            return Phase == BattlePhase.Planning && BeginResolution(BattleAction.Wait);
        }

        public bool CancelSelection()
        {
            if (Phase != BattlePhase.Planning || (Selection == BattleSelection.None && Feedback.Length == 0))
                return false;

            ClearSelection();
            return true;
        }

        public bool TryAdvanceResolution(out BattleStep step)
        {
            step = null;
            if (resolution == null)
                return false;

            if (!resolution.MoveNext())
                throw new InvalidOperationException("Battle resolution must finish with a terminal or turn-ready step.");

            step = resolution.Current;
            switch (step.Kind)
            {
                case BattleStepKind.TurnReady:
                    Phase = BattlePhase.Planning;
                    break;
                case BattleStepKind.Victory:
                    Phase = BattlePhase.Victory;
                    break;
                case BattleStepKind.Defeat:
                    Phase = BattlePhase.Defeat;
                    break;
                default:
                    return true;
            }

            resolution.Dispose();
            resolution = null;
            return true;
        }

        private bool BeginResolution(
            BattleAction action, BoardCell? towerCell = null, BoardCell? sourceCell = null, TowerKind? towerKind = null)
        {
            ClearSelection();
            Phase = BattlePhase.Resolving;
            var step = new BattleStep(BattleStepKind.Action, action, towerCell, sourceCell, towerKind);
            resolution = ResolveTurn(step).GetEnumerator();
            return true;
        }

        private IEnumerable<BattleStep> ResolveTurn(BattleStep action)
        {
            yield return action;

            if (action.Action == BattleAction.Merge)
            {
                var resultCell = action.TowerCell.Value;
                var kind = action.TowerKind.Value;
                var stats = config.GetTowerStats(kind);
                var hits = DamageEnemies(stats.MergeDamage, enemy =>
                    InRange(resultCell.Column, enemy.Column, stats.MergeRadius));
                yield return new BattleStep(BattleStepKind.MergeSkill, towerCell: resultCell, towerKind: kind, hits: hits);
            }

            for (int row = 0; row < BattleConfig.DefenderRows; row++)
            {
                for (int column = 0; column < BattleConfig.Columns; column++)
                {
                    var tower = towers[row, column];
                    if (tower == null)
                        continue;

                    var stats = config.GetTowerStats(tower.Kind);
                    var target = PickTarget(column, stats.AttackRadius);
                    if (target == null)
                        continue;

                    int damage = tower.Stars == 1 ? stats.OneStarDamage : stats.TwoStarDamage;
                    int towerColumn = column;
                    var hits = DamageEnemies(damage, enemy => stats.AttackSameRow
                        ? enemy.Row == target.Row && InRange(towerColumn, enemy.Column, stats.AttackRadius)
                        : enemy.Id == target.Id);
                    yield return new BattleStep(BattleStepKind.TowerAttack, towerCell: new BoardCell(row, column),
                        towerKind: tower.Kind, hits: hits);
                }
            }

            var moves = new List<EnemyMove>();
            var breaching = new List<EnemyUnit>();
            for (int index = 0; index < enemies.Count; index++)
            {
                var enemy = enemies[index];
                var move = new EnemyMove(enemy);
                if (move.ToRow >= BattleConfig.EnemyRows)
                {
                    breaching.Add(enemy);
                    continue;
                }

                enemies[index] = enemy.AtRow(move.ToRow);
                moves.Add(move);
            }

            if (moves.Count > 0)
                yield return new BattleStep(BattleStepKind.EnemyAdvance, moves: moves.AsReadOnly());

            foreach (var enemy in breaching)
            {
                enemies.Remove(enemy);
                BaseHealth = Math.Max(0, BaseHealth - enemy.BreachDamage);
                yield return new BattleStep(BattleStepKind.Breach, moves: Array.AsReadOnly(new[] { new EnemyMove(enemy) }),
                    baseDamage: enemy.BreachDamage);
            }

            if (BaseHealth == 0 || (Turn >= lastSpawnTurn && enemies.Count == 0))
            {
                NextSpawns = Array.Empty<EnemySpawn>();
                yield return new BattleStep(BaseHealth == 0 ? BattleStepKind.Defeat : BattleStepKind.Victory);
                yield break;
            }

            Turn++;
            while (Wave < WaveCount && Turn >= config.WaveStartTurns[Wave])
                Wave++;

            var spawned = SpawnEnemies(NextSpawns);
            NextSpawns = GetSpawns(Turn + 1);
            if (spawned.Count > 0)
                yield return new BattleStep(BattleStepKind.Reinforcements, spawnedEnemies: spawned);

            yield return new BattleStep(BattleStepKind.TurnReady);
        }

        private EnemyUnit PickTarget(int column, int radius)
        {
            EnemyUnit best = null;
            foreach (var enemy in enemies)
            {
                if (!InRange(column, enemy.Column, radius))
                    continue;

                // The list stays in spawn order, so an exact tie keeps the earlier enemy.
                if (best == null || enemy.Row > best.Row || (enemy.Row == best.Row && enemy.Column < best.Column))
                    best = enemy;
            }

            return best;
        }

        private IReadOnlyList<BattleHit> DamageEnemies(int damage, Predicate<EnemyUnit> canHit)
        {
            var hits = new List<BattleHit>();
            for (int index = 0; index < enemies.Count;)
            {
                var enemy = enemies[index];
                if (!canHit(enemy))
                {
                    index++;
                    continue;
                }

                var hit = new BattleHit(enemy, damage);
                hits.Add(hit);
                if (hit.Defeated)
                    enemies.RemoveAt(index);
                else
                {
                    enemies[index] = enemy.WithHealth(hit.HealthAfter);
                    index++;
                }
            }

            return hits.AsReadOnly();
        }

        private IReadOnlyList<EnemySpawn> GetSpawns(int turn)
        {
            return spawnsByTurn.TryGetValue(turn, out var spawns) ? spawns : Array.Empty<EnemySpawn>();
        }

        private IReadOnlyList<EnemyUnit> SpawnEnemies(IReadOnlyList<EnemySpawn> spawns)
        {
            var spawned = new List<EnemyUnit>(spawns.Count);
            foreach (var spawn in spawns)
            {
                var enemy = new EnemyUnit(++lastEnemyId, spawn, config.GetEnemyStats(spawn.Kind));
                enemies.Add(enemy);
                spawned.Add(enemy);
            }

            return spawned.AsReadOnly();
        }

        private void ClearSelection()
        {
            Selection = BattleSelection.None;
            SelectedCell = null;
            Feedback = string.Empty;
        }

        private bool SetFeedback(string feedback)
        {
            Feedback = feedback;
            return true;
        }

        private static bool IsDefenderCell(int row, int column)
        {
            return row >= 0 && row < BattleConfig.DefenderRows && column >= 0 && column < BattleConfig.Columns;
        }

        private static bool InRange(int source, int target, int radius)
        {
            return Math.Abs(target - source) <= radius;
        }
    }
}
