using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MergeDefense
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BattleController))]
    public sealed partial class BattleHud : MonoBehaviour
    {
        private readonly Dictionary<int, EnemyView> enemies = new();
        private readonly Stack<EnemyView> enemyPool = new();
        private readonly List<int> departed = new();
        private readonly int[,] enemyCounts = new int[BattleConfig.EnemyRows, BattleConfig.Columns];
        private readonly int[,] enemySlots = new int[BattleConfig.EnemyRows, BattleConfig.Columns];
        private readonly Texture2D[] towerIcons = new Texture2D[3];
        private readonly Texture2D[] enemyIcons = new Texture2D[3];
        private readonly Color[] towerColors = { Mint, Amber, Sky };
        private readonly Color[] enemyColors = { Coral, Rose, Orange };
        private static readonly string[] TowerNames = { "弩塔", "火塔", "雷塔" };
        private static readonly string[] EnemyNames = { "普通兵", "快袭兵", "重甲兵" };
        private static readonly string[] TowerSymbols = { "弩", "火", "雷" };
        private static readonly string[] EnemySymbols = { "圆", "快", "重" };

        private BattleController battle;
        private Font font;
        private bool ownsFont;
        private Sprite rounded;
        private Sprite tileShape;
        private RectTransform layout;
        private RectTransform enemyLayer;
        private RectTransform effectLayer;
        private RectTransform resultPanel;
        private Text resultTitle;
        private Text resultSummary;
        private Text turnLabel;
        private Text waveLabel;
        private Text healthLabel;
        private Text nextTurnLabel;
        private Text incomingLabel;
        private Text feedbackLabel;
        private Text orderLabel;
        private Text summonLabel;
        private Text summonSymbol;
        private Text phaseLabel;
        private Image phaseDot;
        private Image[] healthPips;
        private Image[] wavePips;
        private Image[] nextColumns;
        private Text[] nextNumbers;
        private Image[,] enemyTiles;
        private Image[] laneAlerts;
        private TowerCellView[,] towerCells;
        private Button summonButton;
        private Button waitButton;
        private Button cancelButton;
        private RawImage summonIcon;

        private void Awake()
        {
            battle = GetComponent<BattleController>();
            font = Font.CreateDynamicFontFromOSFont(new[]
            {
                "Microsoft YaHei UI", "Microsoft YaHei", "PingFang SC",
                "Noto Sans CJK SC", "WenQuanYi Zen Hei", "Arial Unicode MS"
            }, 24);
            ownsFont = font != null;
            if (font == null)
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            towerIcons[0] = Resources.Load<Texture2D>("BattleArt/Crossbow");
            towerIcons[1] = Resources.Load<Texture2D>("BattleArt/Flame");
            towerIcons[2] = Resources.Load<Texture2D>("BattleArt/Lightning");
            enemyIcons[0] = Resources.Load<Texture2D>("BattleArt/Soldier");
            enemyIcons[1] = Resources.Load<Texture2D>("BattleArt/Raider");
            enemyIcons[2] = Resources.Load<Texture2D>("BattleArt/Heavy");
            rounded = MakeShape(13);
            tileShape = MakeShape(7);
            BuildLayout();
        }

        private void OnEnable()
        {
            battle.Changed += Render;
            battle.StepPlayed += ShowStep;
            Render();
        }

        private void Start() => Render();

        private void OnDisable()
        {
            battle.Changed -= Render;
            battle.StepPlayed -= ShowStep;
        }

        private void OnDestroy()
        {
            DestroyShape(rounded);
            DestroyShape(tileShape);
            if (ownsFont)
                Destroy(font);
            foreach (AudioClip cue in cues)
                Destroy(cue);
        }

        private static void DestroyShape(Sprite sprite)
        {
            if (sprite == null)
                return;
            Destroy(sprite.texture);
            Destroy(sprite);
        }

        private void Update()
        {
            if (Mouse.current?.rightButton.wasPressedThisFrame == true ||
                Keyboard.current?.escapeKey.wasPressedThisFrame == true)
                battle.CancelSelection();

            foreach (EnemyView enemy in enemies.Values)
                enemy.Animate(Time.unscaledTime);
            AnimateEffects();
        }

        private void Render()
        {
            BattleState state = battle.State;
            if (state == null)
                return;

            bool planning = state.Phase == BattlePhase.Planning;
            bool finished = state.Phase == BattlePhase.Victory || state.Phase == BattlePhase.Defeat;
            turnLabel.text = state.Turn.ToString("00");
            waveLabel.text = $"{state.Wave} / {state.WaveCount}";
            healthLabel.text = $"{state.BaseHealth} / {state.MaxBaseHealth}";
            healthLabel.color = state.BaseHealth <= 2 ? Coral : Ink;
            for (int i = 0; i < healthPips.Length; i++)
            {
                bool filled = (float)i / healthPips.Length < (float)state.BaseHealth / state.MaxBaseHealth;
                healthPips[i].color = filled ? (state.BaseHealth <= 2 ? Coral : Mint) : Grid;
            }
            for (int i = 0; i < wavePips.Length; i++)
                wavePips[i].color = i < state.Wave ? Mint : Grid;

            RenderForecast(state, finished);
            RenderTowers(state, planning);
            RenderEnemies(state);

            int nextTower = (int)state.NextSummon;
            summonLabel.text = $"召唤 · {TowerNames[nextTower]} ★1";
            SetIcon(summonIcon, summonSymbol, towerIcons[nextTower], TowerSymbols[nextTower], Ink);
            summonButton.interactable = planning;
            waitButton.interactable = planning;
            cancelButton.gameObject.SetActive(planning && state.Selection != BattleSelection.None);
            summonButton.targetGraphic.color = state.Selection == BattleSelection.Summon ? Amber : Mint;
            phaseLabel.text = planning ? "等待行动" : finished ? "战斗结束" : "正在结算";
            phaseDot.color = planning ? Mint : finished ? Muted : Amber;
            orderLabel.text = state.Selection switch
            {
                BattleSelection.Summon => "选择一个空格放置塔。",
                BattleSelection.Tower => "点空格移动，点同类同星塔合成。",
                _ => "点塔选择移动或合成，或直接等待。"
            };
            feedbackLabel.text = state.Feedback.Length == 0 ? stepSummary : state.Feedback;

            resultPanel.gameObject.SetActive(finished);
            if (finished)
            {
                bool won = state.Phase == BattlePhase.Victory;
                resultTitle.text = won ? "防线守住了" : "防线失守";
                resultTitle.color = won ? Mint : Coral;
                resultSummary.text = $"第 {state.Turn} 回合结束   ·   基地剩余 {state.BaseHealth} / {state.MaxBaseHealth}";
            }
        }

        private void RenderForecast(BattleState state, bool finished)
        {
            nextTurnLabel.text = finished ? "战斗结束" : $"T{state.Turn + 1:00}";
            incomingLabel.text = "无增援";
            for (int col = 0; col < BattleConfig.Columns; col++)
            {
                nextColumns[col].color = Tile;
                nextNumbers[col].color = Soft;
            }
            if (finished || state.NextSpawns.Count == 0)
                return;

            var details = new System.Text.StringBuilder();
            foreach (EnemySpawn spawn in state.NextSpawns)
            {
                int kind = (int)spawn.Kind;
                nextColumns[spawn.Column].color = Color.Lerp(Tile, enemyColors[kind], 0.24f);
                nextNumbers[spawn.Column].color = enemyColors[kind];
                if (details.Length > 0)
                    details.Append("    ");
                details.Append($"{spawn.Column + 1} 列 {EnemyNames[kind]}");
            }
            incomingLabel.text = details.ToString();
        }

        private void RenderTowers(BattleState state, bool planning)
        {
            for (int column = 0; column < BattleConfig.Columns; column++)
            {
                bool covered = planning && state.IsColumnCovered(column);
                for (int row = 0; row < BattleConfig.EnemyRows; row++)
                    enemyTiles[row, column].color = covered ? Coverage : EnemyTile(row, column);

                for (int row = 0; row < BattleConfig.DefenderRows; row++)
                {
                    TowerCellView cell = towerCells[row, column];
                    var tower = state.GetTower(row, column);
                    CellTarget target = state.GetCellTarget(row, column);
                    bool selected = state.SelectedCell is BoardCell selection &&
                        selection.Row == row && selection.Column == column;

                    cell.Button.interactable = planning;
                    cell.Frame.color = selected ? Mint : target switch
                    {
                        CellTarget.Summon => Mint,
                        CellTarget.Move => Sky,
                        CellTarget.Merge => Amber,
                        _ => tower == null ? Grid : Color.Lerp(Grid, towerColors[(int)tower.Kind], 0.30f)
                    };
                    cell.Frame.color = Fade(cell.Frame.color, target == CellTarget.None || selected ? 1f : 0.67f);
                    cell.Surface.color = selected ? Selected : target switch
                    {
                        CellTarget.Summon => Coverage,
                        CellTarget.Move => MoveTile,
                        CellTarget.Merge => MergeTile,
                        _ => tower == null ? Tile : Occupied
                    };

                    cell.Unit.SetActive(tower != null);
                    cell.Mark.text = target switch
                    {
                        CellTarget.Merge => "合",
                        CellTarget.Move => "移",
                        CellTarget.Summon => "置",
                        _ => tower == null ? "+" : ""
                    };
                    cell.Mark.color = target == CellTarget.Merge ? Amber : target == CellTarget.None ? Grid : Soft;
                    if (tower != null)
                    {
                        int kind = (int)tower.Kind;
                        cell.Name.text = TowerNames[kind];
                        cell.Name.color = towerColors[kind];
                        cell.Stars.text = tower.Stars == 2 ? "★★" : "★";
                        SetIcon(cell.Icon, cell.Symbol, towerIcons[kind], TowerSymbols[kind], towerColors[kind]);
                    }
                }
            }
        }

        private void RenderEnemies(BattleState state)
        {
            Array.Clear(enemyCounts, 0, enemyCounts.Length);
            Array.Clear(enemySlots, 0, enemySlots.Length);
            foreach (EnemyView view in enemies.Values)
                view.Present = false;
            foreach (EnemyUnit enemy in state.Enemies)
                enemyCounts[enemy.Row, enemy.Column]++;

            foreach (Image alert in laneAlerts)
                alert.color = Grid;

            foreach (EnemyUnit enemy in state.Enemies)
            {
                int count = enemyCounts[enemy.Row, enemy.Column];
                int slot = enemySlots[enemy.Row, enemy.Column]++;
                bool atRisk = enemy.Row + enemy.Speed >= BattleConfig.EnemyRows;
                int columns = Mathf.Min(count, 2);
                int rows = (count + columns - 1) / columns;
                Rect tile = EnemyRect(enemy.Row, enemy.Column);
                float width = columns == 1 ? 114 : (tile.width - 8) / columns;
                float height = Mathf.Min(58, (tile.height - 4) / rows);
                var position = new Vector2(tile.center.x + (slot % columns - (columns - 1) * 0.5f) * width,
                    tile.center.y + (slot / columns - (rows - 1) * 0.5f) * height);

                if (!enemies.TryGetValue(enemy.Id, out EnemyView view))
                {
                    view = enemyPool.Count > 0 ? enemyPool.Pop() : BuildEnemy();
                    enemies.Add(enemy.Id, view);
                    view.Target = position;
                    view.Root.gameObject.SetActive(true);
                }
                view.Present = true;
                if (view.Target != position)
                {
                    view.Previous = view.Target;
                    view.Target = position;
                }
                view.Place(width, height);
                view.MoveUntil = 0;
                view.Snap();

                int kind = (int)enemy.Kind;
                SetIcon(view.Icon, view.Symbol, enemyIcons[kind], EnemySymbols[kind], enemyColors[kind]);
                view.Name.text = count == 1 ? EnemyNames[kind] : "";
                view.Health.text = count == 1 && enemy.Speed == 1 ? $"{enemy.Health} HP" : $"{enemy.Health}";
                view.Badge.text = enemy.Speed > 1 ? $">>{enemy.Speed}" : "";
                view.Health.color = atRisk ? Coral : Ink;
                view.Frame.color = atRisk ? Color.Lerp(Tile, Coral, 0.43f) : Color.Lerp(Tile, enemyColors[kind], 0.20f);
                if (atRisk)
                    laneAlerts[enemy.Column].color = Coral;
            }

            departed.Clear();
            foreach (var pair in enemies)
            {
                if (!pair.Value.Present)
                    departed.Add(pair.Key);
            }
            foreach (int id in departed)
            {
                EnemyView view = enemies[id];
                view.Root.gameObject.SetActive(false);
                enemyPool.Push(view);
                enemies.Remove(id);
            }
        }

        private static void SetIcon(RawImage image, Text symbol, Texture2D texture, string fallback, Color color)
        {
            image.texture = texture;
            image.enabled = texture != null;
            symbol.enabled = texture == null;
            symbol.text = texture == null ? fallback : string.Empty;
            symbol.color = color;
        }

        private sealed class TowerCellView
        {
            public Button Button;
            public Image Frame;
            public Image Surface;
            public GameObject Unit;
            public Text Name;
            public Text Stars;
            public Text Mark;
            public Text Symbol;
            public RawImage Icon;
        }

        private sealed class EnemyView
        {
            public RectTransform Root;
            public Image Frame;
            public RawImage Icon;
            public Text Symbol;
            public Text Name;
            public Text Health;
            public Text Badge;
            public Vector2 Previous;
            public Vector2 Target;
            public float MoveUntil;
            public bool Present;

            public void Place(float width, float height)
            {
                Root.sizeDelta = new Vector2(width - 4, height - 4);
                bool compact = width < 80;
                float iconSize = Mathf.Min(compact ? 38 : 52, height - 6);
                var iconRect = new Rect(compact ? 0 : 3, 1, iconSize, iconSize);
                PlaceRect(Icon.rectTransform, iconRect);
                PlaceRect(Symbol.rectTransform, iconRect);
                PlaceRect(Name.rectTransform, new Rect(52, 1, 57, 21));
                PlaceRect(Health.rectTransform, compact
                    ? new Rect(width - 26, 3, 20, 20)
                    : new Rect(52, 23, 55, 24));
                PlaceRect(Badge.rectTransform, compact
                    ? new Rect(width - 28, 20, 24, 17)
                    : new Rect(78, 26, 28, 18));
            }

            public void Snap() => Root.anchoredPosition = new Vector2(Target.x, -Target.y);

            public void Animate(float now)
            {
                if (MoveUntil <= 0)
                    return;
                float progress = Mathf.Clamp01(1f - (MoveUntil - now) / MoveDuration);
                Vector2 position = Vector2.Lerp(Previous, Target, Mathf.SmoothStep(0f, 1f, progress));
                Root.anchoredPosition = new Vector2(position.x, -position.y);
                if (progress >= 1)
                    MoveUntil = 0;
            }
        }
    }
}
