using UnityEngine;
using UnityEngine.UI;

namespace MergeDefense
{
    public sealed partial class BattleHud
    {
        private static readonly Color Background = Hex(0x526B3A);
        private static readonly Color PanelFrame = Hex(0x493E39);
        private static readonly Color PanelFill = Hex(0x79513A);
        private static readonly Color Tile = Hex(0xD8C397);
        private static readonly Color Grid = Hex(0x8B765B);
        private static readonly Color Occupied = Hex(0xF2E4BC);
        private static readonly Color Coverage = Hex(0xE8B94F);
        private static readonly Color MoveTile = Hex(0x79C8EF);
        private static readonly Color MergeTile = Hex(0xF2D477);
        private static readonly Color Selected = Hex(0xF6DE9A);
        private static readonly Color Ink = Hex(0x493E39);
        private static readonly Color Soft = Hex(0xF2E4BC);
        private static readonly Color Muted = Hex(0xD8C397);
        private static readonly Color Mint = Hex(0x526B3A);
        private static readonly Color Sky = Hex(0x4C9BB8);
        private static readonly Color Amber = Hex(0xE8B94F);
        private static readonly Color Coral = Hex(0xD94F4B);
        private static readonly Color Rose = Hex(0xC87B4C);
        private static readonly Color Orange = Hex(0xEA783C);

        private static readonly Vector2 ReferenceSize = new(1600, 900);
        private static readonly float[] TowerLaneCentersNormalized = { 0.233f, 0.335f, 0.446f, 0.556f, 0.669f, 0.772f };
        private static readonly float[] EnemyEntryCentersNormalized = { 0.278f, 0.368f, 0.458f, 0.547f, 0.634f, 0.721f };
        private static readonly float[] EnemyCentersNormalized = { 0.255f, 0.345f, 0.435f, 0.525f };
        private static readonly float[] TowerCentersNormalized = { 0.604f, 0.723f };
        private const float WallCenterNormalized = 0.776f;
        private const float LaneHeight = 54f;
        private const float TowerHeight = 74f;
        private const TextAnchor Left = TextAnchor.MiddleLeft;
        private const TextAnchor Center = TextAnchor.MiddleCenter;
        private const TextAnchor Right = TextAnchor.MiddleRight;

        private void BuildLayout()
        {
            var canvasObject = new GameObject("BattleCanvas", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ReferenceSize;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0f;
            scaler.referencePixelsPerUnit = 100f;

            RectTransform canvasRect = (RectTransform)canvasObject.transform;
            RawImage backdrop = Art(canvasRect, "MeadowRelicsBackground", default);
            Stretch(backdrop.rectTransform);
            backdrop.texture = battlefieldTexture;
            if (battlefieldTexture != null)
                backdrop.uvRect = CenterCrop(Screen.width / Mathf.Max(1f, Screen.height), battlefieldTexture);
            else
                backdrop.color = Background;

            layout = RectNode(canvasRect, "BattleOverlay", default);
            layout.anchorMin = layout.anchorMax = layout.pivot = new Vector2(0.5f, 0.5f);
            layout.sizeDelta = ReferenceSize;
            layout.anchoredPosition = Vector2.zero;

            Button deselectSurface = ButtonFor(Picture(RectNode(layout, "DeselectSurface", default), Color.clear),
                battle.CancelSelection, animate: false);
            Stretch(deselectSurface.GetComponent<RectTransform>());

            BuildHeader();
            BuildBattlefield();
            BuildCommandTray();
            BuildResult();
            BuildAudio();
        }

        private void BuildHeader()
        {
            Plate(layout, "LeftHeartPlaque", new Rect(28, 21, 318, 78), PanelFrame, tiled: true);
            Plate(layout, "LeftHeartInset", new Rect(32, 25, 310, 70), Fade(PanelFill, 0.92f), tiled: true);
            Label(layout, "Title", new Rect(48, 27, 185, 31), "合成防线", 26, Soft, bold: true);
            Label(layout, "LevelName", new Rect(50, 57, 181, 21), "林地遗迹", 13, Muted);
            healthLabel = Label(layout, "BaseHealth", new Rect(238, 34, 91, 29), "6 / 6", 20, Soft, Center, true);
            healthPips = new Image[6];
            healthHearts = new Text[6];
            for (int i = 0; i < healthPips.Length; i++)
                healthPips[i] = Plate(layout, $"BaseHeart{i + 1}", new Rect(240 + i * 14, 69, 12, 13), PanelFrame);
            for (int i = 0; i < healthPips.Length; i++)
                healthHearts[i] = Label(healthPips[i].rectTransform, "Heart", new Rect(0, -1, 12, 15), "♥", 13, Coral, Center, true);

            Plate(layout, "ProgressPlaque", new Rect(686, 18, 229, 83), PanelFrame, tiled: true);
            Plate(layout, "ProgressInset", new Rect(690, 22, 221, 75), Fade(PanelFill, 0.91f), tiled: true);
            Label(layout, "CurrentTurnCaption", new Rect(705, 30, 78, 18), "回合", 13, Muted, Center, true);
            turnLabel = Label(layout, "CurrentTurn", new Rect(705, 48, 78, 35), "01", 28, Soft, Center, true);
            Plate(layout, "HeaderDivider1", new Rect(790, 33, 2, 47), Hex(0x8B765B));

            Label(layout, "WaveCaption", new Rect(807, 29, 94, 18), "波次", 13, Muted, Center, true);
            waveLabel = Label(layout, "CurrentWave", new Rect(807, 48, 94, 27), "1 / 3", 20, Soft, Center, true);
            wavePips = new Image[3];
            for (int i = 0; i < wavePips.Length; i++)
                wavePips[i] = Plate(layout, $"WaveSegment{i + 1}", new Rect(813 + i * 28, 80, 21, 5), Grid, tiled: true);

            phasePlaque = Panel(layout, "PhasePlaque", new Rect(1370, 27, 194, 56));
            phaseDot = Plate(phasePlaque, "PhaseDot", new Rect(16, 17, 11, 11), Amber, tiled: true);
            phaseLabel = Label(phasePlaque, "BattlePhase", new Rect(37, 8, 140, 35), "布阵中", 16, Soft, bold: true);
            nextTurnLabel = Label(layout, "ForecastTurn", new Rect(611, 34, 60, 27), "T02", 17, Soft, Center, true);
        }

        private void BuildBattlefield()
        {
            boardLayer = RectNode(layout, "RoadAndTowerInteractions", new Rect(0, 0, ReferenceSize.x, ReferenceSize.y));
            enemyTiles = new Image[BattleConfig.EnemyRows, BattleConfig.Columns];
            towerCells = new TowerCellView[BattleConfig.DefenderRows, BattleConfig.Columns];
            laneAlerts = new Image[BattleConfig.Columns];
            laneAlertLabels = new Text[BattleConfig.Columns];
            nextColumns = new Image[BattleConfig.Columns];
            nextNumbers = new Text[BattleConfig.Columns];
            nextIcons = new RawImage[BattleConfig.Columns];
            nextDetails = new Text[BattleConfig.Columns];

            for (int column = 0; column < BattleConfig.Columns; column++)
            {
                float centerX = TowerLaneCenter(column);
                float laneWidth = LaneWidth(column);
                float entryX = EnemyEntryCentersNormalized[column] * ReferenceSize.x;
                Label(layout, $"LaneNumber{column + 1}",
                    new Rect(centerX - 21, 192, 42, 18), $"{column + 1}", 12, Soft, Center, true);
                float flagWidth = Mathf.Clamp(laneWidth * 0.82f, 78f, 124f);
                var flag = Plate(layout, $"ForecastFlag{column + 1}",
                    new Rect(entryX - flagWidth * 0.5f, 151, flagWidth, 30), Fade(PanelFrame, 0.84f), tiled: true);
                nextColumns[column] = flag;
                nextIcons[column] = Art(layout, $"ForecastIcon{column + 1}",
                    new Rect(entryX - flagWidth * 0.5f + 4, 153, 26, 26));
                nextDetails[column] = Label(layout, $"ForecastDetail{column + 1}",
                    new Rect(entryX - flagWidth * 0.5f + 31, 153, flagWidth - 52, 23), "—", 12, Soft, Center, true);
                nextNumbers[column] = Label(layout, $"ForecastCount{column + 1}",
                    new Rect(entryX + flagWidth * 0.5f - 24, 153, 18, 22), "", 12, Amber, Center, true);

                for (int row = 0; row < BattleConfig.EnemyRows; row++)
                {
                    Rect roadRect = EnemyRect(row, column);
                    var tint = Picture(RectNode(boardLayer, $"RoadTargetE{row + 1}C{column + 1}", roadRect),
                        Color.clear, tileShape);
                    tint.raycastTarget = false;
                    enemyTiles[row, column] = tint;
                }

                Rect wallWarning = new(centerX - laneWidth * 0.46f,
                    WallCenterNormalized * ReferenceSize.y - 10, laneWidth * 0.92f, 20);
                laneAlerts[column] = Plate(boardLayer, $"BreachWarning{column + 1}", wallWarning,
                    new Color(0.30f, 0.16f, 0.13f, 0.34f), tiled: true);
                laneAlertLabels[column] = Label(boardLayer, $"BreachWarningText{column + 1}", wallWarning,
                    "", 13, Soft, Center, true);

                for (int row = 0; row < BattleConfig.DefenderRows; row++)
                    towerCells[row, column] = BuildTower(row, column);
            }

            for (int row = 0; row < BattleConfig.EnemyRows; row++)
            {
                float centerY = EnemyCentersNormalized[row] * ReferenceSize.y;
                Label(layout, $"EnemyRow{row + 1}", new Rect(TowerLaneCenter(0) - LaneWidth(0) * 0.5f - 45,
                    centerY - 11, 40, 22), $"E{row + 1}", 14, row == BattleConfig.EnemyRows - 1 ? Coral : Soft,
                    Center, true);
            }
            for (int row = 0; row < BattleConfig.DefenderRows; row++)
            {
                float centerY = TowerCentersNormalized[row] * ReferenceSize.y;
                Label(layout, $"TowerRow{row + 1}", new Rect(TowerLaneCenter(0) - LaneWidth(0) * 0.5f - 45,
                    centerY - 12, 40, 24), $"D{row + 1}", 14, Amber, Center, true);
            }

            enemyLayer = RectNode(layout, "EnemyUnits", new Rect(0, 0, ReferenceSize.x, ReferenceSize.y));
            effectLayer = RectNode(layout, "CombatEffects", new Rect(0, 0, ReferenceSize.x, ReferenceSize.y));
        }

        private TowerCellView BuildTower(int row, int column)
        {
            Rect rect = TowerRect(row, column);
            Image frame = Plate(boardLayer, $"TowerSlotD{row + 1}C{column + 1}", rect,
                new Color(0.22f, 0.16f, 0.11f, 0.08f), tiled: true);
            RectTransform root = frame.rectTransform;
            var surface = Picture(RectNode(root, "SlotTint", new Rect(2, 2, rect.width - 4, rect.height - 4)),
                new Color(0.91f, 0.79f, 0.56f, 0.05f), tileShape);
            Button button = ButtonFor(frame, () => battle.ClickCell(row, column));
            button.targetGraphic = surface;
            Text mark = Label(root, "TargetMark", new Rect(rect.width - 24, 3, 20, 19), "", 14, Soft, Center, true);
            var unit = RectNode(root, "Tower", new Rect(0, 0, rect.width, rect.height));
            var iconRect = new Rect(3, 2, 58, 58);
            return new TowerCellView
            {
                Button = button,
                Frame = frame,
                Surface = surface,
                Mark = mark,
                Unit = unit.gameObject,
                Icon = Art(unit, "Icon", iconRect),
                Symbol = Label(unit, "Symbol", iconRect, "", 24, Sky, Center, true),
                Name = Label(unit, "TowerName", new Rect(63, 9, rect.width - 67, 22), "", 12, Soft, Left, true),
                Stars = Label(unit, "Stars", new Rect(63, 33, rect.width - 67, 18), "", 12, Amber, Left, true)
            };
        }

        private EnemyView BuildEnemy()
        {
            var root = RectNode(enemyLayer, "Enemy", default);
            root.pivot = new Vector2(0.5f, 0.5f);
            var frame = Picture(root, new Color(0.20f, 0.16f, 0.12f, 0.025f), tileShape);
            return new EnemyView
            {
                Root = root,
                Frame = frame,
                Icon = Art(root, "Icon", default),
                Symbol = Label(root, "Symbol", default, "", 18, Coral, Center, true),
                Name = Label(root, "EnemyName", default, "", 13, Soft, Left, true),
                Health = Label(root, "EnemyHealth", default, "", 13, Soft, Left, true),
                Badge = Label(root, "Speed", default, "", 12, Coral, Center, true),
                Danger = Label(root, "Danger", default, "", 13, Coral, Center, true)
            };
        }

        private void BuildCommandTray()
        {
            Plate(layout, "BottomCommandRail", new Rect(18, 790, 1564, 88), PanelFrame, tiled: true);
            Plate(layout, "BottomWoodInset", new Rect(22, 794, 1556, 80), Fade(PanelFill, 0.97f), tiled: true);

            Label(layout, "RosterCaption", new Rect(34, 796, 135, 15), "出战塔", 11, Muted, bold: true);
            for (int kind = 0; kind < 3; kind++)
            {
                float x = 44 + kind * 58;
                var icon = Art(layout, $"RosterTowerIcon{kind}", new Rect(x, 812, 34, 34));
                icon.texture = towerIcons[kind];
                var symbol = Label(layout, $"RosterTowerSymbol{kind}", new Rect(x, 812, 34, 34), TowerSymbols[kind], 19,
                    towerColors[kind], Center, true);
                symbol.enabled = icon.texture == null;
                Label(layout, $"RosterTowerName{kind}", new Rect(x - 4, 846, 46, 15), TowerNames[kind], 10, Soft, Center, true);
            }
            Plate(layout, "TrayDividerRoster", new Rect(225, 804, 2, 56), Grid);

            var summon = Plate(layout, "SummonButton", new Rect(247, 805, 224, 57), Mint, tiled: true);
            summonButton = ButtonFor(summon, battle.ClickSummon);
            summonIcon = Art(summon.rectTransform, "SummonIcon", new Rect(5, 5, 45, 45));
            summonSymbol = Label(summon.rectTransform, "SummonSymbol", new Rect(5, 5, 45, 45), "", 23, Soft, Center, true);
            summonLabel = Label(summon.rectTransform, "SummonPreview", new Rect(54, 4, 163, 48), "", 16, Soft, Left, true);

            feedbackLabel = Label(layout, "BattleFeedback", new Rect(498, 799, 414, 19), "", 12, Soft, Left, true);
            selectedTowerLabel = Label(layout, "SelectedTowerInfo", new Rect(498, 819, 414, 18), "", 12, Soft, Left, true);
            orderLabel = Label(layout, "OrderHelp", new Rect(498, 838, 414, 18), "", 11, Muted, Left);
            phaseSegments = new Image[4];
            phaseSegments[0] = BuildStage(layout, 950, "行动");
            phaseSegments[1] = BuildStage(layout, 1040, "攻击");
            phaseSegments[2] = BuildStage(layout, 1130, "推进");
            phaseSegments[3] = BuildStage(layout, 1220, "突破");

            soundButton = ActionButton(layout, "SoundButton", new Rect(950, 798, 63, 29), "音效", PanelFill, Soft,
                ToggleSound, 12);
            soundLabel = soundButton.GetComponentInChildren<Text>(true);
            cancelButton = ActionButton(layout, "CancelButton", new Rect(1018, 798, 63, 29), "取消", PanelFill, Soft,
                battle.CancelSelection, 12);
            mergeButton = ActionButton(layout, "MergeButton", new Rect(1086, 798, 76, 29), "合成", Hex(0xA77931), Soft,
                MergeSelectedTower, 13);
            waitButton = ActionButton(layout, "WaitButton", new Rect(1167, 798, 76, 29), "等待", PanelFrame, Soft,
                battle.ClickWait, 13);
            Label(layout, "ActionCaption", new Rect(1255, 800, 275, 23), "一回合 · 一项行动", 13, Soft, Right, true);
        }

        private void BuildResult()
        {
            resultPanel = RectNode(layout, "BattleResult", new Rect(0, 0, ReferenceSize.x, ReferenceSize.y));
            Image veil = Picture(resultPanel, Fade(Hex(0x182014), 0.72f));
            veil.raycastTarget = true;
            Plate(resultPanel, "ResultPlaque", new Rect(530, 325, 540, 255), PanelFrame, tiled: true);
            Plate(resultPanel, "ResultWood", new Rect(536, 331, 528, 243), PanelFill, tiled: true);
            Label(resultPanel, "ResultHeading", new Rect(565, 352, 470, 28), "远征结算", 18, Muted, Center, true);
            resultTitle = Label(resultPanel, "ResultTitle", new Rect(555, 390, 490, 60), "", 39, Soft, Center, true);
            resultSummary = Label(resultPanel, "ResultSummary", new Rect(555, 452, 490, 34), "", 18, Soft, Center);
            ActionButton(resultPanel, "RestartButton", new Rect(690, 514, 220, 48), "再战一局", Mint, Soft,
                RestartBattle, 18);
            resultPanel.gameObject.SetActive(false);
        }

        private Image BuildStage(RectTransform parent, float x, string description)
        {
            Label(parent, description + "StageLabel", new Rect(x, 839, 78, 13), description, 10, Muted, Center, true);
            return Plate(parent, description + "Stage", new Rect(x, 854, 78, 5), Tile, tiled: true);
        }

        private void MergeSelectedTower()
        {
            if (battle.State.SelectedCell is not BoardCell selected)
                return;

            BoardCell? mergeTarget = null;
            for (int row = 0; row < BattleConfig.DefenderRows; row++)
            for (int column = 0; column < BattleConfig.Columns; column++)
            {
                if (battle.State.GetCellTarget(row, column) != CellTarget.Merge)
                    continue;
                if (mergeTarget.HasValue)
                {
                    feedbackLabel.text = "点击金色目标选择合成位置";
                    return;
                }
                mergeTarget = new BoardCell(row, column);
            }

            if (mergeTarget is BoardCell target)
                battle.ClickCell(target.Row, target.Column);
            else if (battle.State.GetTower(selected.Row, selected.Column) == null)
                battle.CancelSelection();
            else
                feedbackLabel.text = "当前没有可合成目标";
        }

        private void RestartBattle()
        {
            ClearEffects();
            battle.Restart();
        }

        private Text Label(RectTransform parent, string name, Rect rect, string value, int size, Color color,
            TextAnchor alignment = Left, bool bold = false)
        {
            var node = RectNode(parent, name, rect);
            var label = node.gameObject.AddComponent<Text>();
            label.raycastTarget = false;
            label.font = font;
            label.fontSize = size;
            label.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            label.alignment = alignment;
            label.color = color;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            label.supportRichText = false;
            label.text = value;
            return label;
        }

        private Button ActionButton(RectTransform parent, string name, Rect rect, string label, Color fill,
            Color ink, UnityEngine.Events.UnityAction onClick, int textSize)
        {
            var surface = Plate(parent, name, rect, fill, tiled: true);
            Label(surface.rectTransform, "Label", new Rect(0, 0, rect.width, rect.height), label, textSize, ink,
                Center, true);
            return ButtonFor(surface, onClick);
        }

        private static Button ButtonFor(Image surface, UnityEngine.Events.UnityAction onClick, bool animate = true)
        {
            var button = surface.gameObject.AddComponent<Button>();
            surface.raycastTarget = true;
            button.targetGraphic = surface;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.transition = animate ? Selectable.Transition.ColorTint : Selectable.Transition.None;
            button.colors = new ColorBlock
            {
                normalColor = Color.white,
                selectedColor = Hex(0xF2E4BC),
                highlightedColor = Hex(0xFFF5D5),
                pressedColor = Hex(0xE8B94F),
                disabledColor = Hex(0xA79A7F),
                colorMultiplier = 1f,
                fadeDuration = 0.12f
            };
            button.onClick.AddListener(onClick);
            return button;
        }

        private Image Plate(RectTransform parent, string name, Rect rect, Color color, bool tiled = false)
        {
            return Picture(RectNode(parent, name, rect), color, tiled ? tileShape : null);
        }

        private RectTransform Panel(RectTransform parent, string name, Rect rect)
        {
            RectTransform frame = RectNode(parent, name, rect);
            Picture(frame, PanelFrame, tileShape);
            Picture(RectNode(frame, "Inset", new Rect(3, 3, rect.width - 6, rect.height - 6)),
                Fade(PanelFill, 0.92f), tileShape);
            return frame;
        }

        private static Image Picture(RectTransform rect, Color color, Sprite sprite = null)
        {
            var picture = rect.gameObject.AddComponent<Image>();
            picture.raycastTarget = false;
            picture.color = color;
            if (sprite != null)
            {
                picture.sprite = sprite;
                picture.type = Image.Type.Sliced;
            }
            return picture;
        }

        private static RawImage Art(RectTransform parent, string name, Rect rect)
        {
            var art = RectNode(parent, name, rect).gameObject.AddComponent<RawImage>();
            art.raycastTarget = false;
            return art;
        }

        private static RectTransform RectNode(RectTransform parent, string name, Rect rect)
        {
            var node = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            node.SetParent(parent, false);
            PlaceRect(node, rect);
            return node;
        }

        private static void PlaceRect(RectTransform node, Rect rect)
        {
            node.anchorMin = node.anchorMax = node.pivot = Vector2.up;
            node.anchoredPosition = new Vector2(rect.x, -rect.y);
            node.sizeDelta = rect.size;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private Rect EnemyRect(int row, int column)
        {
            float width = LaneWidth(column) * 0.82f;
            float height = Mathf.Min(48f, LaneHeight * 0.88f);
            float centerY = SourceToCanvasY(EnemyCentersNormalized[row]);
            float progress = row / (float)(BattleConfig.EnemyRows - 1);
            float centerX = Mathf.Lerp(EnemyEntryCenter(column), TowerLaneCenter(column), progress);
            return new Rect(centerX - width * 0.5f, centerY - height * 0.5f, width, height);
        }

        private Rect TowerRect(int row, int column)
        {
            float width = LaneWidth(column) * 0.82f;
            float centerY = SourceToCanvasY(TowerCentersNormalized[row]);
            return new Rect(TowerLaneCenter(column) - width * 0.5f, centerY - TowerHeight * 0.5f, width, TowerHeight);
        }

        private float TowerLaneCenter(int column) => SourceToCanvasX(TowerLaneCentersNormalized[column]);

        private float EnemyEntryCenter(int column) => SourceToCanvasX(EnemyEntryCentersNormalized[column]);

        private float SourceToCanvasX(float sourceX)
        {
            if (battlefieldBackdrop == null || battlefieldTexture == null)
                return sourceX * ReferenceSize.x;
            Rect uv = battlefieldBackdrop.uvRect;
            return Mathf.InverseLerp(uv.xMin, uv.xMax, sourceX) * ReferenceSize.x;
        }

        private float SourceToCanvasY(float sourceY)
        {
            if (battlefieldBackdrop == null || battlefieldTexture == null)
                return sourceY * ReferenceSize.y;
            Rect uv = battlefieldBackdrop.uvRect;
            return (1f - Mathf.InverseLerp(uv.yMin, uv.yMax, sourceY)) * ReferenceSize.y;
        }

        private float LaneWidth(int column)
        {
            float leftGap = column == 0
                ? TowerLaneCenter(1) - TowerLaneCenter(0)
                : TowerLaneCenter(column) - TowerLaneCenter(column - 1);
            float rightGap = column == BattleConfig.Columns - 1
                ? TowerLaneCenter(column) - TowerLaneCenter(column - 1)
                : TowerLaneCenter(column + 1) - TowerLaneCenter(column);
            return Mathf.Min(leftGap, rightGap);
        }

        private static Color Hex(int rgb) =>
            new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

        private static Color Fade(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }

        private static Rect CenterCrop(float screenAspect, Texture2D texture)
        {
            float imageAspect = texture.width / (float)texture.height;
            float viewportAspect = screenAspect > 0f ? screenAspect : imageAspect;
            if (viewportAspect > imageAspect)
            {
                float height = imageAspect / viewportAspect;
                return new Rect(0f, (1f - height) * 0.5f, 1f, height);
            }

            float width = viewportAspect / imageAspect;
            return new Rect((1f - width) * 0.5f, 0f, width, 1f);
        }

        private static Sprite MakeShape(int radius)
        {
            const int size = 16;
            int cut = Mathf.Clamp(radius / 2, 2, 5);
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Meadow pixel stepped frame",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Point
            };
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                bool inCorner = (x < cut && y < cut && x + y < cut) ||
                    (x < cut && y >= size - cut && x + size - y - 1 < cut) ||
                    (x >= size - cut && y < cut && size - x - 1 + y < cut) ||
                    (x >= size - cut && y >= size - cut && size - x - 1 + size - y - 1 < cut);
                pixels[y * size + x] = inCorner ? Color.clear : Color.white;
            }
            texture.SetPixels(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100, 0,
                SpriteMeshType.FullRect, new Vector4(cut, cut, cut, cut));
        }
    }
}
