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
        private Texture2D battlefieldTexture;
        private readonly Color[] towerColors = { Sky, Orange, Hex(0x8175C5) };
        private readonly Color[] enemyColors = { Mint, Rose, Hex(0x6D6962) };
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
        private RawImage battlefieldBackdrop;
        private float backdropAspect;
        private RectTransform boardLayer;
        private RectTransform enemyLayer;
        private RectTransform effectLayer;
        private RectTransform resultPanel;
        private Text resultTitle;
        private Text resultSummary;
        private Text turnLabel;
        private Text waveLabel;
        private Text healthLabel;
        private Text nextTurnLabel;
        private Text feedbackLabel;
        private Text orderLabel;
        private Text summonLabel;
        private Text summonSymbol;
        private Text selectedTowerLabel;
        private Text phaseLabel;
        private RectTransform phasePlaque;
        private Image phaseDot;
        private Image[] healthPips;
        private Text[] healthHearts;
        private Image[] wavePips;
        private Image[] nextColumns;
        private Text[] nextNumbers;
        private Text[] nextDetails;
        private RawImage[] nextIcons;
        private Image[,] enemyTiles;
        private Image[] laneAlerts;
        private Text[] laneAlertLabels;
        private TowerCellView[,] towerCells;
        private Button summonButton;
        private Button waitButton;
        private Button cancelButton;
        private Button mergeButton;
        private Button soundButton;
        private RawImage summonIcon;

        private void Awake()
        {
            InitializeHud();
        }

        private void InitializeHud()
        {
            if (layout != null)
                return;

            battle = GetComponent<BattleController>();

            Transform previousCanvas = transform.Find("BattleCanvas");
            if (previousCanvas != null)
            {
                previousCanvas.gameObject.SetActive(false);
                Destroy(previousCanvas.gameObject);
            }

            font = Font.CreateDynamicFontFromOSFont(new[]
            {
                "Microsoft YaHei UI", "Microsoft YaHei", "PingFang SC",
                "Noto Sans CJK SC", "WenQuanYi Zen Hei", "Arial Unicode MS"
            }, 24);
            ownsFont = font != null;
            if (font == null)
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            battlefieldTexture = Resources.Load<Texture2D>("BattleUX/MeadowRelicsBattlefield");
            towerIcons[0] = Resources.Load<Texture2D>("BattleUX/Crossbow");
            towerIcons[1] = Resources.Load<Texture2D>("BattleUX/Flame");
            towerIcons[2] = Resources.Load<Texture2D>("BattleUX/Lightning");
            enemyIcons[0] = Resources.Load<Texture2D>("BattleUX/Soldier");
            enemyIcons[1] = Resources.Load<Texture2D>("BattleUX/Raider");
            enemyIcons[2] = Resources.Load<Texture2D>("BattleUX/Heavy");
            rounded = MakeShape(13);
            tileShape = MakeShape(7);
            BuildLayout();
        }

        private void OnEnable()
        {
            InitializeHud();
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
            UpdateBackdropCrop();

            if (Mouse.current?.rightButton.wasPressedThisFrame == true ||
                Keyboard.current?.escapeKey.wasPressedThisFrame == true)
                battle.CancelSelection();

            foreach (EnemyView enemy in enemies.Values)
                enemy.Animate(Time.unscaledTime);
            AnimateEffects();
        }

        private void UpdateBackdropCrop()
        {
            if (battlefieldBackdrop == null || battlefieldTexture == null || Screen.height <= 0)
                return;

            float aspect = Screen.width / (float)Screen.height;
            if (Mathf.Abs(aspect - backdropAspect) < 0.001f)
                return;

            backdropAspect = aspect;
            battlefieldBackdrop.uvRect = CenterCrop(aspect, battlefieldTexture);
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
                bool filled = i < state.BaseHealth;
                healthPips[i].color = new Color(PanelFrame.r, PanelFrame.g, PanelFrame.b, filled ? 0.72f : 0.42f);
                healthHearts[i].color = filled ? Coral : Muted;
            }
            for (int i = 0; i < wavePips.Length; i++)
                wavePips[i].color = i < state.Wave ? Mint : Grid;

            RenderForecast(state, finished);
            RenderTowers(state, planning);
            RenderEnemies(state);

            int nextTower = (int)state.NextSummon;
            summonLabel.text = $"召唤  {TowerNames[nextTower]}  ★1";
            SetIcon(summonIcon, summonSymbol, towerIcons[nextTower], TowerSymbols[nextTower], PanelFill);
            summonButton.interactable = planning;
            waitButton.interactable = planning;
            cancelButton.gameObject.SetActive(planning && state.Selection != BattleSelection.None);
            summonButton.targetGraphic.color = state.Selection == BattleSelection.Summon ? Amber : Mint;
            soundButton.interactable = !finished;
            mergeButton.interactable = planning && state.Selection == BattleSelection.Tower;
            phaseLabel.text = planning ? "布阵中" : finished ? "远征结束" : "交战中";
            phaseDot.color = planning ? Mint : finished ? Muted : Orange;
            RenderSelection(state);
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
            for (int col = 0; col < BattleConfig.Columns; col++)
            {
                nextColumns[col].color = new Color(PanelFrame.r, PanelFrame.g, PanelFrame.b, 0.86f);
                nextNumbers[col].color = Soft;
                nextDetails[col].text = "—";
                nextIcons[col].texture = null;
                nextIcons[col].enabled = false;
            }
            if (finished || state.NextSpawns.Count == 0)
                return;

            var counts = new int[BattleConfig.Columns, 3];
            var firstKind = new int[BattleConfig.Columns];
            Array.Fill(firstKind, -1);
            foreach (EnemySpawn spawn in state.NextSpawns)
            {
                int kind = (int)spawn.Kind;
                counts[spawn.Column, kind]++;
                if (firstKind[spawn.Column] < 0)
                    firstKind[spawn.Column] = kind;
                nextColumns[spawn.Column].color = Color.Lerp(PanelFrame, enemyColors[kind], 0.42f);
                nextNumbers[spawn.Column].color = enemyColors[kind];
            }

            for (int column = 0; column < BattleConfig.Columns; column++)
            {
                if (firstKind[column] < 0)
                    continue;
                int kind = firstKind[column];
                SetIcon(nextIcons[column], null, enemyIcons[kind], string.Empty, Color.white);
                var details = new System.Text.StringBuilder();
                for (int enemyKind = 0; enemyKind < 3; enemyKind++)
                {
                    if (counts[column, enemyKind] == 0)
                        continue;
                    if (details.Length > 0)
                        details.Append(' ');
                    details.Append(EnemyShortNames[enemyKind]).Append('×').Append(counts[column, enemyKind]);
                }
                nextDetails[column].text = details.ToString();
                nextNumbers[column].text = "!";
                nextNumbers[column].color = enemyColors[kind];
            }
        }

        private void RenderSelection(BattleState state)
        {
            if (state.Selection == BattleSelection.Summon)
            {
                selectedTowerLabel.text = "部署预览  ·  选择发亮空格放置预告塔";
                orderLabel.text = "占用格不可部署。右键、Esc 或取消选择可返回。";
                return;
            }

            if (state.SelectedCell is BoardCell selected)
            {
                TowerUnit tower = state.GetTower(selected.Row, selected.Column);
                if (tower != null)
                {
                    int kind = (int)tower.Kind;
                    int moveTargets = 0;
                    int mergeTargets = 0;
                    for (int row = 0; row < BattleConfig.DefenderRows; row++)
                    for (int column = 0; column < BattleConfig.Columns; column++)
                    {
                        if (state.GetCellTarget(row, column) == CellTarget.Move)
                            moveTargets++;
                        else if (state.GetCellTarget(row, column) == CellTarget.Merge)
                            mergeTargets++;
                    }

                    var columns = new System.Text.StringBuilder();
                    for (int column = 0; column < BattleConfig.Columns; column++)
                    {
                        if (!state.IsColumnCovered(column))
                            continue;
                        if (columns.Length > 0)
                            columns.Append('、');
                        columns.Append(column + 1);
                    }
                    selectedTowerLabel.text = $"{TowerNames[kind]}  ★{tower.Stars}  ·  攻击战线 {columns}  ·  可移 {moveTargets}  ·  可合 {mergeTargets}";
                    orderLabel.text = tower.Stars == 1
                        ? "点蓝色「移」格调位，点金色「合」塔释放升星技能。"
                        : "已达本关最高星级。点蓝色「移」格调位，或取消选择。";
                    return;
                }
            }

            selectedTowerLabel.text = "守住三波来袭，阻止敌军突破防线";
            orderLabel.text = "点塔查看攻击范围；召唤补位、移动调线、同类合成或等待。";
        }

        private void RenderTowers(BattleState state, bool planning)
        {
            for (int column = 0; column < BattleConfig.Columns; column++)
            {
                bool covered = planning && state.IsColumnCovered(column);
                for (int row = 0; row < BattleConfig.EnemyRows; row++)
                    enemyTiles[row, column].color = covered
                        ? new Color(Coverage.r, Coverage.g, Coverage.b, 0.22f)
                        : Color.clear;

                for (int row = 0; row < BattleConfig.DefenderRows; row++)
                {
                    TowerCellView cell = towerCells[row, column];
                    var tower = state.GetTower(row, column);
                    CellTarget target = state.GetCellTarget(row, column);
                    bool selected = state.SelectedCell is BoardCell selection &&
                        selection.Row == row && selection.Column == column;

                    cell.Button.interactable = planning;
                    cell.Frame.color = selected ? new Color(Amber.r, Amber.g, Amber.b, 0.78f) : target switch
                    {
                        CellTarget.Summon => new Color(Coverage.r, Coverage.g, Coverage.b, 0.50f),
                        CellTarget.Move => new Color(Sky.r, Sky.g, Sky.b, 0.60f),
                        CellTarget.Merge => new Color(Amber.r, Amber.g, Amber.b, 0.75f),
                        _ => tower == null ? new Color(Tile.r, Tile.g, Tile.b, 0.015f)
                            : new Color(towerColors[(int)tower.Kind].r, towerColors[(int)tower.Kind].g,
                                towerColors[(int)tower.Kind].b, 0.20f)
                    };
                    cell.Frame.color = Fade(cell.Frame.color, target == CellTarget.None || selected ? 0.86f : 0.92f);
                    cell.Surface.color = selected ? new Color(Selected.r, Selected.g, Selected.b, 0.20f) : target switch
                    {
                        CellTarget.Summon => new Color(Coverage.r, Coverage.g, Coverage.b, 0.12f),
                        CellTarget.Move => new Color(MoveTile.r, MoveTile.g, MoveTile.b, 0.28f),
                        CellTarget.Merge => new Color(MergeTile.r, MergeTile.g, MergeTile.b, 0.35f),
                        _ => new Color(Occupied.r, Occupied.g, Occupied.b, tower == null ? 0.0f : 0.10f)
                    };

                    cell.Unit.SetActive(tower != null);
                    cell.Mark.text = target switch
                    {
                        CellTarget.Merge => "合",
                        CellTarget.Move => "移",
                        CellTarget.Summon => "置",
                        _ => string.Empty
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

            var breachDamageByLane = new int[BattleConfig.Columns];
            foreach (Image alert in laneAlerts)
                alert.color = new Color(Mint.r, Mint.g, Mint.b, 0.14f);
            foreach (Text alertLabel in laneAlertLabels)
            {
                alertLabel.text = "防线稳固";
                alertLabel.color = Mint;
            }

            foreach (EnemyUnit enemy in state.Enemies)
            {
                int count = enemyCounts[enemy.Row, enemy.Column];
                int slot = enemySlots[enemy.Row, enemy.Column]++;
                bool atRisk = enemy.Row + enemy.Speed >= BattleConfig.EnemyRows;
                int columns = Mathf.Min(count, 2);
                int rows = (count + columns - 1) / columns;
                Rect tile = EnemyRect(enemy.Row, enemy.Column);
                float width = columns == 1 ? tile.width - 8 : (tile.width - 8) / columns;
                float height = Mathf.Min(84, (tile.height - 2) / rows);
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
                view.Health.text = count == 1 ? $"{enemy.Health}" : enemy.Health.ToString();
                view.Badge.text = enemy.Speed > 1 ? $">> {enemy.Speed}" : "";
                view.Danger.text = atRisk && count == 1 ? $"−{enemy.BreachDamage}" : "";
                view.Health.color = atRisk ? Coral : Ink;
                view.Frame.color = atRisk
                    ? new Color(Coral.r, Coral.g, Coral.b, 0.18f)
                    : new Color(PanelFrame.r, PanelFrame.g, PanelFrame.b, 0.08f);
                if (atRisk)
                    breachDamageByLane[enemy.Column] += enemy.BreachDamage;
            }

            for (int column = 0; column < BattleConfig.Columns; column++)
            {
                int damage = breachDamageByLane[column];
                if (damage <= 0)
                    continue;
                laneAlerts[column].color = new Color(Coral.r, Coral.g, Coral.b, 0.88f);
                laneAlertLabels[column].text = $"突破  −{damage}";
                laneAlertLabels[column].color = Hex(0xFFF5D5);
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
            if (image == null)
                return;
            image.texture = texture;
            image.enabled = texture != null;
            if (symbol != null)
            {
                symbol.enabled = texture == null;
                symbol.text = texture == null ? fallback : string.Empty;
                symbol.color = color;
            }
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
            public Text Danger;
            public Vector2 Previous;
            public Vector2 Target;
            public float MoveUntil;
            public bool Present;

            public void Place(float width, float height)
            {
                Root.sizeDelta = new Vector2(width - 4, height - 4);
                bool compact = width < 120;
                float iconSize = Mathf.Min(compact ? 29 : 62, height - 4);
                var iconRect = new Rect(1, 1, iconSize, iconSize);
                PlaceRect(Icon.rectTransform, iconRect);
                PlaceRect(Symbol.rectTransform, iconRect);
                PlaceRect(Name.rectTransform, new Rect(iconSize + 5, 0, width - iconSize - 10, 18));
                PlaceRect(Health.rectTransform, compact
                    ? new Rect(iconSize + 5, 17, width - iconSize - 10, 18)
                    : new Rect(iconSize + 5, 18, 58, 19));
                PlaceRect(Badge.rectTransform, compact
                    ? new Rect(width - 42, 0, 40, 16)
                    : new Rect(iconSize + 62, 18, width - iconSize - 66, 19));
                PlaceRect(Danger.rectTransform, new Rect(width - 40, height - 17, 38, 16));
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

        private static readonly string[] EnemyShortNames = { "普", "快", "重" };
    }
}
