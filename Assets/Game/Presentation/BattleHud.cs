using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace MergeDefense
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BattleController))]
    public sealed partial class BattleHud : MonoBehaviour
    {
        private const string ArtPath = "BattleUX/";
        private const int EnemyFrameCount = 4;
        private static readonly string[] TowerNames = { "弩塔", "火塔", "雷塔" };
        private static readonly string[] TowerSymbols = { "弩", "火", "雷" };
        private static readonly string[] TowerResources = { "Crossbow", "Flame", "Lightning" };
        private static readonly string[] EnemyNames = { "普通兵", "快袭兵", "重甲兵" };
        private static readonly string[] EnemyShortNames = { "普", "快", "重" };
        private static readonly string[] EnemyResources = { "Soldier", "Raider", "Heavy" };
        private readonly Color[] towerColors = { Sky, Orange, Hex(0xD5AEFF) };
        private readonly Color[] enemyColors = { Hex(0x4E7255), Rose, Hex(0x66576E) };
        private readonly Texture2D[] towerIcons = new Texture2D[TowerNames.Length];
        private readonly Texture2D[] enemyIcons = new Texture2D[EnemyNames.Length];
        private readonly Texture2D[] enemyFrames = new Texture2D[EnemyNames.Length];
        private readonly Dictionary<int, EnemyView> enemies = new();
        private readonly Stack<EnemyView> enemyPool = new();
        private readonly List<int> departed = new();
        private readonly int[,] enemyCounts = new int[BattleConfig.EnemyRows, BattleConfig.Columns];
        private readonly int[,] enemySlots = new int[BattleConfig.EnemyRows, BattleConfig.Columns];
        private readonly int[] breachDamageByLane = new int[BattleConfig.Columns];
        private readonly RawImage[] upcomingIcons = new RawImage[2];
        private readonly TextMeshProUGUI[] upcomingLabels = new TextMeshProUGUI[2];

        private BattleController battle;
        private TMP_FontAsset font;
        private bool ownsFont;
        private Sprite tileShape;
        private Sprite woodGrain;
        private Sprite defenseFillShape;
        private Sprite defenseOutlineShape;
        private Sprite heartShape;
        private readonly RawImage[] sceneryEdges = new RawImage[4];
        private Vector2 backdropScreenSize;
        private Texture2D battlefieldTexture;
        private Texture2D defenseTexture;
        private RectTransform layout;
        private RectTransform boardLayer;
        private RectTransform enemyLayer;
        private RectTransform enemyStatusLayer;
        private RectTransform effectLayer;
        private RectTransform resultPanel;
        private RectTransform ghostLayer;
        private RawImage ghostIcon;
        private TextMeshProUGUI ghostSymbol;
        private Image ghostBadge;
        private TextMeshProUGUI ghostLabel;
        private TextMeshProUGUI resultTitle;
        private TextMeshProUGUI resultSummary;
        private TextMeshProUGUI turnLabel;
        private TextMeshProUGUI waveLabel;
        private TextMeshProUGUI healthLabel;
        private TextMeshProUGUI nextTurnLabel;
        private TextMeshProUGUI feedbackLabel;
        private TextMeshProUGUI summonLabel;
        private TextMeshProUGUI summonTowerLabel;
        private TextMeshProUGUI summonSymbol;
        private TextMeshProUGUI selectedTowerLabel;
        private TextMeshProUGUI phaseLabel;
        private Image phaseDot;
        private Image[] healthPips;
        private Image[] wavePips;
        private Rect[] forecastRects;
        private RectTransform[] forecastCards;
        private RectTransform[] laneNumbers;
        private Image[] nextColumns;
        private TextMeshProUGUI[] nextDetails;
        private RawImage[] nextIcons;
        private BattleLaneHighlight[,] enemyTiles;
        private Image[] laneAlerts;
        private TextMeshProUGUI[] laneAlertLabels;
        private TowerCellView[,] towerCells;
        private Button summonButton;
        private Button waitButton;
        private Button cancelButton;
        private Button mergeButton;
        private Button soundButton;
        private RawImage summonIcon;

        private void Awake() => battle = GetComponent<BattleController>();

        private void OnEnable()
        {
            battle.Changed += Render;
            battle.StepPlayed += ShowStep;
            if (layout != null)
                Render();
        }

        private void Start()
        {
            TMP_Settings settings = Resources.Load<TMP_Settings>("TMP Settings");
            font = settings != null ? TMP_Settings.defaultFontAsset : null;
            if (font == null)
            {
                Font source = Resources.Load<Font>("BattleFonts/BattleSansSC");
                if (source != null)
                {
                    font = TMP_FontAsset.CreateFontAsset(source, 52, 6, GlyphRenderMode.SDFAA, 1024, 1024);
                    ownsFont = font != null;
                }
            }

            battlefieldTexture = Resources.Load<Texture2D>(ArtPath + "MeadowRelicsBattlefieldClean")
                ?? Resources.Load<Texture2D>(ArtPath + "MeadowRelicsBattlefield");
            defenseTexture = Resources.Load<Texture2D>(ArtPath + "DefenseStoneTile");
            for (int i = 0; i < towerIcons.Length; i++)
                towerIcons[i] = Resources.Load<Texture2D>(ArtPath + TowerResources[i]);
            for (int i = 0; i < enemyIcons.Length; i++)
            {
                enemyIcons[i] = Resources.Load<Texture2D>(ArtPath + EnemyResources[i]);
                Texture2D atlas = Resources.Load<Texture2D>(ArtPath + EnemyResources[i] + "Walk");
                if (atlas != null && atlas.width == atlas.height * EnemyFrameCount)
                    enemyFrames[i] = atlas;
            }

            tileShape = MakeShape();
            woodGrain = MakeWoodGrain();
            defenseFillShape = MakeDefenseShape(outline: false);
            defenseOutlineShape = MakeDefenseShape(outline: true);
            heartShape = MakeHeart();
            BuildLayout();
            Render();
        }

        private void OnDisable()
        {
            battle.Changed -= Render;
            battle.StepPlayed -= ShowStep;
            dragActive = false;
        }

        private void OnDestroy()
        {
            DestroyShape(tileShape);
            DestroyShape(woodGrain);
            DestroyShape(defenseFillShape);
            DestroyShape(defenseOutlineShape);
            DestroyShape(heartShape);
            if (ownsFont)
            {
                foreach (Texture2D atlas in font.atlasTextures)
                    Destroy(atlas);
                Destroy(font.material);
                Destroy(font);
            }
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
            if (layout == null)
                return;
            UpdateSceneryEdges();
            Mouse mouse = Mouse.current;
            if (mouse?.rightButton.wasPressedThisFrame == true || Keyboard.current?.escapeKey.wasPressedThisFrame == true)
            {
                suppressLeftGesture = mouse?.leftButton.isPressed == true;
                CancelInteraction();
            }
            if (suppressLeftGesture && (mouse == null || (!mouse.leftButton.isPressed && !mouse.leftButton.wasReleasedThisFrame)))
                suppressLeftGesture = false;

            float now = Time.unscaledTime;
            foreach (EnemyView enemy in enemies.Values)
                enemy.Animate(now);
            AnimateEffects();
            UpdatePointerFeedback();
        }

        private void Render()
        {
            if (layout == null)
                return;
            BattleState state = battle.State;
            bool planning = state.Phase == BattlePhase.Planning;
            bool finished = state.Phase is BattlePhase.Victory or BattlePhase.Defeat;
            turnLabel.text = state.Turn.ToString("00");
            waveLabel.text = $"{state.Wave} / {state.WaveCount}";
            healthLabel.text = $"{state.BaseHealth} / {state.MaxBaseHealth}";
            healthLabel.color = state.BaseHealth <= 2 ? Coral : Soft;
            for (int i = 0; i < healthPips.Length; i++)
                healthPips[i].color = i < state.BaseHealth ? Coral : Hex(0x9C695A);
            for (int i = 0; i < wavePips.Length; i++)
                wavePips[i].color = i < state.Wave ? Amber : WoodEdge;

            RenderForecast(state, finished);
            RenderTowers(state, planning);
            RenderEnemies(state);

            int next = (int)state.NextSummon;
            summonLabel.text = state.Selection == BattleSelection.Summon ? "选择空格" : "召唤";
            summonTowerLabel.text = $"{TowerNames[next]}   ★1";
            SetIcon(summonIcon, summonSymbol, towerIcons[next], TowerSymbols[next], Soft);
            for (int i = 0; i < upcomingIcons.Length; i++)
            {
                int kind = (int)state.GetUpcomingSummon(i + 1);
                SetIcon(upcomingIcons[i], null, towerIcons[kind], "", Soft);
                upcomingLabels[i].text = TowerNames[kind];
            }

            summonButton.interactable = planning;
            waitButton.interactable = planning;
            cancelButton.gameObject.SetActive(planning && state.Selection != BattleSelection.None);
            summonButton.targetGraphic.color = state.Selection == BattleSelection.Summon ? Hex(0x806130) : Hex(0x3C6944);
            soundButton.interactable = !finished;
            mergeButton.gameObject.SetActive(planning && state.Selection == BattleSelection.Tower && HasMergeTarget(state));
            phaseLabel.text = planning ? "布阵中" : finished ? "战斗结束" : "结算中";
            phaseDot.color = planning ? Mint : finished ? Muted : Orange;

            InvalidatePointerFeedback();
            resultPanel.gameObject.SetActive(finished);
            if (finished)
            {
                bool won = state.Phase == BattlePhase.Victory;
                resultTitle.text = won ? "防线守住了" : "防线失守";
                resultTitle.color = won ? Mint : Coral;
                resultSummary.text = $"第 {state.Turn} 回合结束  ·  基地生命 {state.BaseHealth} / {state.MaxBaseHealth}";
            }
        }

        private void RenderForecast(BattleState state, bool finished)
        {
            nextTurnLabel.text = finished ? "来敌结束" : $"来敌 T{state.Turn + 1:00}";
            for (int column = 0; column < BattleConfig.Columns; column++)
            {
                nextColumns[column].color = PanelFill;
                nextDetails[column].text = "—";
                nextIcons[column].enabled = false;
                forecastCards[column].gameObject.SetActive(false);
                laneNumbers[column].gameObject.SetActive(true);
                if (finished)
                    continue;

                int count = 0;
                EnemyKind first = default;
                bool mixed = false;
                foreach (EnemySpawn spawn in state.NextSpawns)
                {
                    if (spawn.Column != column)
                        continue;
                    if (count == 0)
                        first = spawn.Kind;
                    else if (first != spawn.Kind)
                        mixed = true;
                    count++;
                }
                if (count == 0)
                    continue;

                int kind = (int)first;
                forecastCards[column].gameObject.SetActive(true);
                laneNumbers[column].gameObject.SetActive(false);
                nextColumns[column].color = Color.Lerp(PanelFill, enemyColors[kind], 0.6f);
                nextDetails[column].text = mixed ? $"{count} 名" : $"{EnemyShortNames[kind]}×{count}";
                SetIcon(nextIcons[column], null, enemyIcons[kind], "", Soft);
            }
        }

        private void RenderTowers(BattleState state, bool planning)
        {
            for (int row = 0; row < BattleConfig.DefenderRows; row++)
            for (int column = 0; column < BattleConfig.Columns; column++)
            {
                TowerCellView cell = towerCells[row, column];
                TowerUnit tower = state.GetTower(row, column);
                CellTarget target = state.GetCellTarget(row, column);
                bool selected = IsSameCell(state.SelectedCell, new BoardCell(row, column));
                Color color = selected ? Soft : TargetColor(target);
                cell.Button.interactable = planning;
                cell.Frame.color = color;
                cell.Surface.color = Fade(color, selected ? 0.18f : target == CellTarget.None ? 0f : 0.25f);
                cell.Mark.text = target switch
                {
                    CellTarget.Merge => "合",
                    CellTarget.Move => "移",
                    CellTarget.Summon => "放",
                    _ => selected ? "选" : ""
                };
                cell.Mark.color = color;
                cell.MarkPlate.gameObject.SetActive(cell.Mark.text.Length != 0);
                cell.Unit.SetActive(tower != null);
                if (tower == null)
                    continue;

                int kind = (int)tower.Kind;
                cell.Name.text = TowerNames[kind];
                cell.Stars.text = $"★{tower.Stars}";
                SetIcon(cell.Icon, cell.Symbol, towerIcons[kind], TowerSymbols[kind], towerColors[kind]);
            }
        }

        private void RenderEnemies(BattleState state)
        {
            Array.Clear(enemyCounts, 0, enemyCounts.Length);
            Array.Clear(enemySlots, 0, enemySlots.Length);
            Array.Clear(breachDamageByLane, 0, breachDamageByLane.Length);
            foreach (EnemyView view in enemies.Values)
                view.Present = false;
            foreach (EnemyUnit unit in state.Enemies)
                enemyCounts[unit.Row, unit.Column]++;

            foreach (EnemyUnit unit in state.Enemies)
            {
                int count = enemyCounts[unit.Row, unit.Column];
                int slot = enemySlots[unit.Row, unit.Column]++;
                bool atRisk = unit.Row + unit.Speed >= BattleConfig.EnemyRows;
                Rect tile = EnemyRect(unit.Row, unit.Column);
                if (!enemies.TryGetValue(unit.Id, out EnemyView view))
                {
                    view = enemyPool.Count > 0 ? enemyPool.Pop() : BuildEnemy();
                    enemies.Add(unit.Id, view);
                    view.Initialize(unit.Row, unit.Column);
                }

                int kind = (int)unit.Kind;
                view.Present = true;
                view.Walk = enemyFrames[kind];
                view.Portrait = enemyIcons[kind];
                view.RowChanged = unit.Row != view.Row;
                view.Row = unit.Row;
                view.Column = unit.Column;
                view.Unit = unit;
                bool singleFastEnemy = count == 1 && unit.Speed > 1;
                view.Place(tile, count, slot, singleFastEnemy ? 112f : 91f);
                view.Figure.SetAsLastSibling();
                view.Status.SetAsLastSibling();
                string gap = singleFastEnemy ? " " : "  ";
                string speed = unit.Speed > 1 ? $"{gap}>>{unit.Speed}" : "";
                string danger = atRisk ? $"{gap}−{unit.BreachDamage}" : "";
                view.Details.text = $"{(count == 1 ? "血 " : "")}{unit.Health}{speed}{danger}";
                view.Badge.color = atRisk ? Hex(0x642D23) : Hex(0x26271D);
                view.Details.color = atRisk ? Hex(0xFFE5BC) : Soft;
                view.Details.fontSize = count == 1 ? 16 : 15;
                view.Symbol.enabled = view.Walk == null && view.Portrait == null;
                view.Symbol.text = view.Symbol.enabled ? EnemyShortNames[kind] : "";
                view.Symbol.color = enemyColors[kind];
                view.Icon.enabled = !view.Symbol.enabled;
                view.Animate(Time.unscaledTime);

                if (atRisk)
                    breachDamageByLane[unit.Column] += unit.BreachDamage;
            }

            for (int column = 0; column < BattleConfig.Columns; column++)
            {
                int damage = breachDamageByLane[column];
                laneAlerts[column].gameObject.SetActive(damage > 0);
                laneAlertLabels[column].text = damage > 0 ? $"突破 −{damage}" : "";
            }

            departed.Clear();
            foreach (var pair in enemies)
                if (!pair.Value.Present)
                    departed.Add(pair.Key);
            foreach (int id in departed)
            {
                EnemyView view = enemies[id];
                view.Figure.gameObject.SetActive(false);
                view.Status.gameObject.SetActive(false);
                enemyPool.Push(view);
                enemies.Remove(id);
            }
        }

        private static void SetIcon(RawImage image, TextMeshProUGUI symbol, Texture2D texture, string fallback, Color color)
        {
            image.texture = texture;
            image.enabled = texture != null;
            if (symbol == null)
                return;
            symbol.enabled = texture == null;
            symbol.text = texture == null ? fallback : "";
            symbol.color = color;
        }

        private sealed class TowerCellView
        {
            public Button Button;
            public Image Frame;
            public Image Surface;
            public Image MarkPlate;
            public GameObject Unit;
            public TextMeshProUGUI Name;
            public TextMeshProUGUI Stars;
            public TextMeshProUGUI Mark;
            public TextMeshProUGUI Symbol;
            public RawImage Icon;
        }

        private sealed class EnemyView
        {
            public RectTransform Figure;
            public RectTransform Status;
            public Image Badge;
            public RawImage Icon;
            public TextMeshProUGUI Symbol;
            public TextMeshProUGUI Details;
            public Texture2D Portrait;
            public Texture2D Walk;
            public EnemyUnit Unit;
            public int Row;
            public int Column;
            public bool RowChanged;
            public bool Present;

            private Vector2 previousPosition;
            private Vector2 targetPosition;
            private float moveUntil;
            private Vector2 badgeOffset;
            private float spriteSize;
            private float badgeWidth;
            private Vector2 currentPosition;

            public void Initialize(int row, int column)
            {
                Row = row;
                Column = column;
                moveUntil = 0;
                Figure.gameObject.SetActive(true);
                Status.gameObject.SetActive(true);
            }

            public void Place(Rect tile, int count, int slot, float singleBadgeWidth)
            {
                previousPosition = currentPosition;
                int slotsInRow = Mathf.Min(count, 2);
                float separation = Mathf.Min(73f, tile.width * 0.52f);
                int line = slot / slotsInRow;
                int countInLine = Mathf.Min(slotsInRow, count - line * slotsInRow);
                float slotOffset = (slot % slotsInRow - (countInLine - 1) * 0.5f);
                targetPosition = new Vector2(tile.center.x + slotOffset * separation * 0.68f,
                    tile.yMax - 1 - line * 18);
                spriteSize = tile.width * (count == 1 ? 0.81f : 0.69f);
                badgeWidth = count == 1 ? singleBadgeWidth : separation - 1;
                badgeOffset = new Vector2(slotOffset * separation * 0.32f, -line * 5f);
                if (!RowChanged && moveUntil <= 0)
                    previousPosition = targetPosition;
            }

            public void StartMarch(float now)
            {
                if (!RowChanged)
                    return;
                moveUntil = now + MoveDuration;
                RowChanged = false;
                Animate(now);
            }

            public bool Contains(Vector2 point) => new Rect(currentPosition.x - spriteSize * 0.41f,
                currentPosition.y - spriteSize * 0.78f, spriteSize * 0.82f, spriteSize * 0.78f + 22f).Contains(point);

            public void Animate(float now)
            {
                float march = moveUntil <= 0 ? 1f : Mathf.Clamp01(1f - (moveUntil - now) / MoveDuration);
                if (march >= 1f)
                    moveUntil = 0;
                currentPosition = RowChanged ? previousPosition
                    : Vector2.Lerp(previousPosition, targetPosition, Mathf.SmoothStep(0f, 1f, march));
                float footFraction = Walk != null ? 0.875f : 0.91f;
                Rect figure = new(currentPosition.x - spriteSize * 0.5f, currentPosition.y - spriteSize * footFraction,
                    spriteSize, spriteSize);
                var status = new Rect(currentPosition.x + badgeOffset.x - badgeWidth * 0.5f,
                    currentPosition.y + badgeOffset.y - 4f, badgeWidth, 22f);
                PlaceRect(Figure, figure);
                PlaceRect(Status, status);
                PlaceRect(Icon.rectTransform, new Rect(Vector2.zero, figure.size));
                PlaceRect(Symbol.rectTransform, new Rect(Vector2.zero, figure.size));
                PlaceRect(Badge.rectTransform, new Rect(Vector2.zero, status.size));
                PlaceRect(Details.rectTransform, new Rect(Vector2.zero, status.size));

                if (Walk != null)
                {
                    float frameWidth = 1f / EnemyFrameCount;
                    int frame = Mathf.Min((int)(march * EnemyFrameCount), EnemyFrameCount - 1);
                    if (moveUntil <= 0)
                        frame = 0;
                    Rect uv = new(frame * frameWidth, 0f, frameWidth, 1f);
                    if (Icon.texture != Walk)
                        Icon.texture = Walk;
                    if (Icon.uvRect != uv)
                        Icon.uvRect = uv;
                }
                else if (Icon.texture != Portrait || Icon.uvRect != new Rect(0f, 0f, 1f, 1f))
                {
                    Icon.texture = Portrait;
                    Icon.uvRect = new Rect(0f, 0f, 1f, 1f);
                }
            }
        }
    }
}
