using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MergeDefense
{
    public sealed partial class BattleHud
    {
        private static readonly Color Background = Hex(0x202819);
        private static readonly Color PanelFrame = Hex(0x39251C);
        private static readonly Color PanelFill = Hex(0x553928);
        private static readonly Color WoodEdge = Hex(0x976541);
        private static readonly Color Tile = Hex(0x9A8360);
        private static readonly Color Grid = Hex(0x785D41);
        private static readonly Color Ink = Hex(0x2E241B);
        private static readonly Color Soft = Hex(0xFFF3D7);
        private static readonly Color Muted = Hex(0xDEC8A5);
        private static readonly Color Mint = Hex(0x8DE8A1);
        private static readonly Color Sky = Hex(0x81DFFF);
        private static readonly Color Amber = Hex(0xFFD27C);
        private static readonly Color Coral = Hex(0xFF9385);
        private static readonly Color Rose = Hex(0xA6513B);
        private static readonly Color Orange = Hex(0xFFB276);

        private static readonly Vector2 ReferenceSize = new(1600, 900);
        private static readonly float[] DefenderCenters = { 373, 536, 714, 890, 1070, 1235 };
        private static readonly int[,] RoadEdges =
        {
            { 361, 508, 661, 806, 951, 1098, 1246 },
            { 339, 498, 652, 807, 960, 1113, 1270 },
            { 316, 484, 646, 808, 969, 1130, 1295 },
            { 295, 472, 641, 809, 976, 1142, 1318 }
        };
        private const float TowerWidth = 154f;
        private const float TowerHeight = 106f;
        private const int DefenseTextureWidth = 192;
        private const int DefenseTextureHeight = 132;
        private const float FirstTowerTop = 505f;
        private const float TowerRowPitch = 116f;
        private const float FirstEnemyFoot = 235f;
        private const float RoadEntranceFloorY = 214f;
        private const float EnemyRowPitch = 74f;
        private const float ThreatY = 485f;
        private const TextAlignmentOptions Left = TextAlignmentOptions.MidlineLeft;
        private const TextAlignmentOptions Center = TextAlignmentOptions.Midline;
        private const TextAlignmentOptions Right = TextAlignmentOptions.MidlineRight;

        private void BuildLayout()
        {
            var canvasObject = new GameObject("BattleCanvas", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1;

            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ReferenceSize;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            var canvasRect = (RectTransform)canvasObject.transform;
            Image outer = Plate(canvasRect, "FrameBackground", default, Background);
            Stretch(outer.rectTransform);
            ButtonFor(outer, CancelInteraction, animate: false);

            layout = RectNode(canvasRect, "BattleOverlay", default);
            layout.anchorMin = layout.anchorMax = layout.pivot = new Vector2(0.5f, 0.5f);
            layout.sizeDelta = ReferenceSize;
            layout.anchoredPosition = Vector2.zero;
            if (battlefieldTexture != null)
            {
                for (int i = 0; i < sceneryEdges.Length; i++)
                {
                    sceneryEdges[i] = Art(layout, $"SceneryEdge{i + 1}", default);
                    sceneryEdges[i].texture = battlefieldTexture;
                }
                UpdateSceneryEdges();
            }
            RawImage backdrop = Art(layout, "MeadowRelicsBackground", new Rect(Vector2.zero, ReferenceSize));
            backdrop.texture = battlefieldTexture;
            backdrop.color = battlefieldTexture != null ? Color.white : Hex(0x586342);

            BuildBattlefield();
            BuildHeader();
            BuildCommandTray();
            ghostLayer = RectNode(layout, "PlacementPreview", new Rect(Vector2.zero, ReferenceSize));
            ghostIcon = Art(ghostLayer, "TowerGhost", default);
            ghostSymbol = Label(ghostLayer, "TowerSymbol", default, "", 26, Soft, Center, true);
            ghostBadge = Plate(ghostLayer, "DragTarget", default, Ink, tileShape);
            ghostLabel = Label(ghostBadge.rectTransform, "Label", default, "", 15, Soft, Center, true);
            Stretch(ghostLabel.rectTransform);
            ghostLayer.gameObject.SetActive(false);
            BuildResult();
            BuildAudio();
        }

        private void UpdateSceneryEdges()
        {
            if (battlefieldTexture == null || Screen.width <= 0 || Screen.height <= 0)
                return;

            Vector2 screenSize = new(Screen.width, Screen.height);
            if (screenSize == backdropScreenSize)
                return;
            backdropScreenSize = screenSize;
            float scale = Mathf.Min(screenSize.x / ReferenceSize.x, screenSize.y / ReferenceSize.y);
            Vector2 padding = (screenSize / scale - ReferenceSize) * 0.5f;
            float sampleX = Mathf.Min(padding.x / ReferenceSize.x, 0.025f);
            float sampleY = Mathf.Min(padding.y / ReferenceSize.y, 0.025f);
            PlaceSceneryEdge(0, new Rect(-padding.x, 0, padding.x, ReferenceSize.y), new Rect(sampleX, 0, -sampleX, 1));
            PlaceSceneryEdge(1, new Rect(ReferenceSize.x, 0, padding.x, ReferenceSize.y), new Rect(1, 0, -sampleX, 1));
            PlaceSceneryEdge(2, new Rect(0, -padding.y, ReferenceSize.x, padding.y), new Rect(0, 1, 1, -sampleY));
            PlaceSceneryEdge(3, new Rect(0, ReferenceSize.y, ReferenceSize.x, padding.y), new Rect(0, sampleY, 1, -sampleY));
        }

        private void PlaceSceneryEdge(int index, Rect rect, Rect uv)
        {
            RawImage edge = sceneryEdges[index];
            bool visible = rect.width > 0.01f && rect.height > 0.01f;
            edge.gameObject.SetActive(visible);
            if (!visible)
                return;
            edge.uvRect = uv;
            PlaceRect(edge.rectTransform, rect);
        }

        private void BuildHeader()
        {
            RectTransform basePlaque = Panel(layout, "BasePlaque", new Rect(28, 23, 265, 86), wood: true);
            Label(basePlaque, "Title", new Rect(17, 10, 134, 28), "合成防线", 25, Soft, bold: true);
            Label(basePlaque, "Level", new Rect(18, 41, 104, 22), "林地遗迹", 16, Muted);
            healthLabel = Label(basePlaque, "BaseHealth", new Rect(142, 11, 104, 30), "", 27, Soft, Right, true);
            healthPips = new Image[battle.State.MaxBaseHealth];
            for (int i = 0; i < healthPips.Length; i++)
                healthPips[i] = Plate(basePlaque, $"Heart{i + 1}", new Rect(136 + i * 18, 46, 15, 15), Coral, heartShape,
                    Image.Type.Simple);

            RectTransform progress = Panel(layout, "ProgressPlaque", new Rect(655, 22, 290, 80), wood: true);
            Label(progress, "TurnCaption", new Rect(14, 8, 97, 22), "回合", 16, Muted, Center);
            turnLabel = Label(progress, "CurrentTurn", new Rect(14, 33, 97, 31), "", 29, Soft, Center, true);
            Plate(progress, "Divider", new Rect(126, 15, 2, 44), WoodEdge);
            Label(progress, "WaveCaption", new Rect(148, 8, 127, 22), "波次", 16, Muted, Center);
            waveLabel = Label(progress, "Wave", new Rect(148, 31, 127, 29), "", 27, Soft, Center, true);
            wavePips = new Image[battle.State.WaveCount];
            float pipWidth = 76f / wavePips.Length;
            for (int i = 0; i < wavePips.Length; i++)
                wavePips[i] = Plate(progress, $"WavePip{i + 1}", new Rect(174 + i * pipWidth, 66, pipWidth - 4, 6), Grid, tileShape);

            RectTransform status = Panel(layout, "StatusPlaque", new Rect(1260, 23, 312, 74), wood: true);
            phaseDot = Plate(status, "PhaseLamp", new Rect(17, 23, 12, 12), Mint, tileShape);
            phaseLabel = Label(status, "Stage", new Rect(39, 10, 133, 36), "", 21, Soft, bold: true);
            Label(status, "Goal", new Rect(17, 45, 162, 19), "守住三波，保住基地", 15, Muted);
            soundButton = ActionButton(status, "SoundButton", new Rect(195, 12, 101, 49), "音效 开", Grid, Soft, ToggleSound, 17);
            soundLabel = soundButton.GetComponentInChildren<TextMeshProUGUI>();
        }

        private void BuildBattlefield()
        {
            boardLayer = RectNode(layout, "Battlefield", new Rect(Vector2.zero, ReferenceSize));
            enemyTiles = new BattleLaneHighlight[BattleConfig.EnemyRows, BattleConfig.Columns];
            towerCells = new TowerCellView[BattleConfig.DefenderRows, BattleConfig.Columns];
            laneAlerts = new Image[BattleConfig.Columns];
            laneAlertLabels = new TextMeshProUGUI[BattleConfig.Columns];
            forecastRects = new Rect[BattleConfig.Columns];
            forecastCards = new RectTransform[BattleConfig.Columns];
            laneNumbers = new RectTransform[BattleConfig.Columns];
            nextColumns = new Image[BattleConfig.Columns];
            nextIcons = new RawImage[BattleConfig.Columns];
            nextDetails = new TextMeshProUGUI[BattleConfig.Columns];

            RectTransform forecast = Panel(boardLayer, "ForecastTurnPlaque", new Rect(270, 104, 103, 42));
            nextTurnLabel = Label(forecast, "NextTurn", new Rect(3, 0, 97, 42), "", 17, Soft, Center, true);

            for (int row = 0; row < BattleConfig.EnemyRows; row++)
            {
                Rect first = EnemyRect(row, 0);
                RectTransform tag = Panel(boardLayer, $"EnemyRow{row + 1}", new Rect(first.xMin - 48, first.center.y - 14, 37, 28));
                Label(tag, "Label", new Rect(0, 0, 37, 28), $"E{row + 1}", 16, Soft, Center, true);
            }
            for (int row = 0; row < BattleConfig.DefenderRows; row++)
            {
                Rect first = TowerRect(row, 0);
                RectTransform tag = Panel(boardLayer, $"DefenseRow{row + 1}", new Rect(first.xMin - 50, first.center.y - 15, 40, 30));
                Label(tag, "Label", new Rect(0, 0, 40, 30), $"D{row + 1}", 16, Amber, Center, true);
            }

            for (int column = 0; column < BattleConfig.Columns; column++)
            {
                float entryX = EnemyRect(0, column).center.x;
                Rect flagRect = new(entryX - 64, 104, 128, 42);
                forecastRects[column] = flagRect;
                RectTransform flag = Panel(boardLayer, $"ForecastFlag{column + 1}", flagRect);
                forecastCards[column] = flag;
                laneNumbers[column] = Plate(boardLayer, $"LaneNumber{column + 1}", new Rect(entryX - 15, 111, 30, 26),
                    Fade(Ink, 0.86f), tileShape).rectTransform;
                Label(laneNumbers[column], "Number", new Rect(0, 0, 30, 26), $"{column + 1}", 16, Soft, Center, true);
                nextColumns[column] = Plate(flag, "ForecastFill", new Rect(4, 4, 120, 34), PanelFill, tileShape);
                Label(flag, "Column", new Rect(8, 4, 27, 34), $"{column + 1}", 17, Amber, Center, true);
                nextIcons[column] = Art(flag, "EnemyPortrait", new Rect(37, 7, 26, 26));
                nextDetails[column] = Label(flag, "ForecastDetail", new Rect(65, 3, 58, 36), "—", 16, Soft, Center, true);

                for (int row = 0; row < BattleConfig.EnemyRows; row++)
                    enemyTiles[row, column] = BuildRoadHighlight(row, column);

                float exitX = EnemyRect(BattleConfig.EnemyRows - 1, column).center.x;
                Rect warningRect = new(exitX - 60, ThreatY - 9, 120, 22);
                laneAlerts[column] = Plate(boardLayer, $"BreachWarning{column + 1}", warningRect, Hex(0x713228), tileShape);
                laneAlertLabels[column] = Label(laneAlerts[column].rectTransform, "Label", new Rect(0, 0, 120, 22),
                    "", 16, Soft, Center, true);

                for (int row = 0; row < BattleConfig.DefenderRows; row++)
                    towerCells[row, column] = BuildTower(new BoardCell(row, column));
            }

            enemyLayer = RectNode(layout, "EnemyUnits", new Rect(Vector2.zero, ReferenceSize));
            enemyStatusLayer = RectNode(layout, "EnemyStatus", new Rect(Vector2.zero, ReferenceSize));
            effectLayer = RectNode(layout, "CombatEffects", new Rect(Vector2.zero, ReferenceSize));
        }

        private TowerCellView BuildTower(BoardCell cell)
        {
            Rect rect = TowerRect(cell.Row, cell.Column);
            RectTransform root = RectNode(boardLayer, $"TowerSlotD{cell.Row + 1}C{cell.Column + 1}", rect);
            Rect bounds = new(Vector2.zero, rect.size);
            if (defenseTexture == null)
                Plate(root, "StoneFallback", bounds, Hex(0xA58F68), defenseFillShape, Image.Type.Simple);
            else
                Art(root, "Stone", bounds).texture = defenseTexture;

            Image hitArea = Plate(root, "HitArea", bounds, Color.clear);
            Button button = ButtonFor(hitArea, () => ClickCell(cell), animate: false);
            WireDrag(button, cell);
            Image outline = Plate(root, "TargetOutline", bounds, Color.clear, defenseOutlineShape, Image.Type.Simple);
            Image surface = Plate(root, "TargetTint", bounds, Color.clear, defenseFillShape, Image.Type.Simple);
            RectTransform unit = RectNode(root, "Tower", bounds);
            Rect icon = new((rect.width - 78) * 0.5f, 1, 78, 78);
            RectTransform nameplate = Panel(unit, "TowerNameplate", new Rect(18, 75, rect.width - 36, 25));
            float nameWidth = rect.width - 79;
            Image mark = Plate(root, "TargetMark", new Rect(rect.width - 35, 7, 28, 27), Ink, tileShape);
            return new TowerCellView
            {
                Button = button,
                Frame = outline,
                Surface = surface,
                MarkPlate = mark,
                Mark = Label(mark.rectTransform, "Label", new Rect(0, 0, 28, 27), "", 16, Soft, Center, true),
                Unit = unit.gameObject,
                Icon = Art(unit, "Icon", icon),
                Symbol = Label(unit, "Symbol", icon, "", 27, Sky, Center, true),
                Name = Label(nameplate, "TowerName", new Rect(4, 0, nameWidth, 25), "", 16, Soft, Center, true),
                Stars = Label(nameplate, "Stars", new Rect(nameWidth + 1, 0, 39, 25), "", 16, Amber, Center, true)
            };
        }

        private EnemyView BuildEnemy()
        {
            RectTransform figure = RectNode(enemyLayer, "EnemyFigure", default);
            RectTransform status = RectNode(enemyStatusLayer, "EnemyBadge", default);
            Image badge = Plate(status, "Backdrop", default, Ink, tileShape);
            return new EnemyView
            {
                Figure = figure,
                Status = status,
                Badge = badge,
                Icon = Art(figure, "EnemyIcon", default),
                Symbol = Label(figure, "Symbol", default, "", 35, Coral, Center, true),
                Details = Label(status, "HealthSpeedThreat", default, "", 16, Soft, Center, true)
            };
        }

        private void BuildCommandTray()
        {
            RectTransform orders = Panel(layout, "SummonTray", new Rect(28, 752, 612, 124), wood: true);
            summonButton = ActionButton(orders, "SummonButton", new Rect(13, 12, 246, 97), "", Hex(0x3C6944), Soft, ClickSummon, 24);
            summonLabel = Label(summonButton.GetComponent<RectTransform>(), "SummonAction", new Rect(76, 10, 162, 34),
                "召唤", 27, Soft, bold: true);
            summonTowerLabel = Label(summonButton.GetComponent<RectTransform>(), "SummonTower", new Rect(77, 49, 160, 27),
                "", 20, Soft, bold: true);
            summonIcon = Art(summonButton.GetComponent<RectTransform>(), "NextTowerIcon", new Rect(11, 16, 60, 60));
            summonSymbol = Label(summonButton.GetComponent<RectTransform>(), "NextTowerSymbol", new Rect(11, 16, 60, 60),
                "", 28, Mint, Center, true);
            WireDrag(summonButton, null);

            Label(orders, "UpcomingCaption", new Rect(277, 12, 198, 20), "后续召唤", 16, Muted, bold: true);
            for (int i = 0; i < upcomingIcons.Length; i++)
            {
                RectTransform slot = Panel(orders, $"UpcomingTower{i + 1}", new Rect(275 + i * 157, 41, 146, 68));
                upcomingIcons[i] = Art(slot, "Icon", new Rect(8, 11, 44, 44));
                upcomingLabels[i] = Label(slot, "TowerName", new Rect(58, 0, 80, 68), "", 19, Soft, Left, true);
            }

            RectTransform commands = Panel(layout, "ActionTray", new Rect(960, 752, 612, 124), wood: true);
            selectedTowerLabel = Label(commands, "BattleContext", new Rect(15, 8, 582, 22), "", 18, Soft, bold: true);
            feedbackLabel = Label(commands, "BattleFeedback", new Rect(15, 33, 582, 21), "", 16, Muted);
            waitButton = ActionButton(commands, "WaitButton", new Rect(425, 61, 173, 49), "等待", Hex(0x69482C), Soft, ClickWait, 23);
            cancelButton = ActionButton(commands, "CancelButton", new Rect(303, 61, 111, 49), "取消", Grid, Soft, CancelInteraction, 18);
            mergeButton = ActionButton(commands, "MergeButton", new Rect(208, 61, 84, 49), "合成", Hex(0x775229), Soft, MergeSelectedTower, 17);
            phaseSegments = new Image[4];
            string[] stages = { "行动", "攻击", "推进", "突破" };
            for (int i = 0; i < stages.Length; i++)
            {
                float x = 14 + i * 47;
                Label(commands, stages[i] + "StageLabel", new Rect(x, 68, 43, 23), stages[i], 15, Muted, Center);
                phaseSegments[i] = Plate(commands, $"Stage{i + 1}", new Rect(x + 2, 97, 39, 6), Tile, tileShape);
            }
        }

        private void BuildResult()
        {
            resultPanel = RectNode(layout, "BattleResult", new Rect(Vector2.zero, ReferenceSize));
            Image veil = Picture(resultPanel, Fade(Background, 0.77f));
            veil.raycastTarget = true;
            RectTransform result = Panel(resultPanel, "ResultPlaque", new Rect(526, 316, 548, 268));
            Label(result, "ResultHeading", new Rect(26, 20, 496, 29), "战斗结算", 19, Muted, Center, true);
            resultTitle = Label(result, "ResultTitle", new Rect(26, 63, 496, 68), "", 46, Soft, Center, true);
            resultSummary = Label(result, "ResultSummary", new Rect(26, 143, 496, 32), "", 21, Soft, Center);
            ActionButton(result, "RestartButton", new Rect(164, 195, 220, 53), "再战一局", Hex(0x3C6944), Soft, RestartBattle, 22);
            resultPanel.gameObject.SetActive(false);
        }

        private TextMeshProUGUI Label(RectTransform parent, string name, Rect rect, string value, int size,
            Color color, TextAlignmentOptions alignment = Left, bool bold = false)
        {
            var label = RectNode(parent, name, rect).gameObject.AddComponent<TextMeshProUGUI>();
            label.raycastTarget = false;
            label.font = font;
            label.fontSize = size;
            label.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            label.alignment = alignment;
            label.color = color;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Overflow;
            label.richText = false;
            label.text = value;
            return label;
        }

        private Button ActionButton(RectTransform parent, string name, Rect rect, string label,
            Color fill, Color ink, UnityEngine.Events.UnityAction onClick, int textSize)
        {
            Image edge = Plate(parent, name, rect, WoodEdge, tileShape);
            Image face = Plate(edge.rectTransform, "ButtonFace", new Rect(2, 2, rect.width - 4, rect.height - 5), fill, tileShape);
            if (label.Length != 0)
                Label(edge.rectTransform, "Label", new Rect(0, 0, rect.width, rect.height - 2), label, textSize, ink, Center, true);
            Button button = ButtonFor(edge, onClick);
            button.targetGraphic = face;
            return button;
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
                selectedColor = Color.white,
                highlightedColor = Hex(0xFFF5D5),
                pressedColor = Hex(0xFFD492),
                disabledColor = Hex(0x86837C),
                colorMultiplier = 1f,
                fadeDuration = 0.1f
            };
            button.onClick.AddListener(onClick);
            return button;
        }

        private static Image Plate(RectTransform parent, string name, Rect rect, Color color,
            Sprite sprite = null, Image.Type type = Image.Type.Sliced)
        {
            Image image = Picture(RectNode(parent, name, rect), color, sprite);
            if (sprite != null)
                image.type = type;
            return image;
        }

        private RectTransform Panel(RectTransform parent, string name, Rect rect, bool wood = false)
        {
            RectTransform frame = RectNode(parent, name, rect);
            Picture(frame, PanelFrame, tileShape);
            Plate(frame, "Trim", new Rect(2, 2, rect.width - 4, rect.height - 5), WoodEdge, tileShape);
            Plate(frame, "Inset", new Rect(4, 4, rect.width - 8, rect.height - 9), PanelFill, tileShape);
            if (wood)
                Plate(frame, "WoodGrain", new Rect(8, 7, rect.width - 16, rect.height - 15), Color.white, woodGrain, Image.Type.Simple);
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

        private static Rect EnemyRect(int row, int column)
        {
            const float shoulder = 13f;
            float left = RoadEdges[row, column] + shoulder;
            float right = RoadEdges[row, column + 1] - shoulder;
            float foot = FirstEnemyFoot + row * EnemyRowPitch;
            return new Rect(left, foot - 65, right - left, 66);
        }

        private BattleLaneHighlight BuildRoadHighlight(int row, int column)
        {
            const float shoulder = 15f;
            Rect tile = EnemyRect(row, column);
            float top = Mathf.Max(tile.yMin, RoadEntranceFloorY);
            float leftTop = RoadEdgeAt(column, top) + shoulder;
            float rightTop = RoadEdgeAt(column + 1, top) - shoulder;
            float leftBottom = RoadEdgeAt(column, tile.yMax) + shoulder;
            float rightBottom = RoadEdgeAt(column + 1, tile.yMax) - shoulder;
            float xMin = Mathf.Min(leftTop, leftBottom);
            float xMax = Mathf.Max(rightTop, rightBottom);
            var bounds = new Rect(xMin, top, xMax - xMin, tile.yMax - top);
            var graphic = RectNode(boardLayer, $"EnemyZoneE{row + 1}C{column + 1}", bounds).gameObject.AddComponent<BattleLaneHighlight>();
            graphic.raycastTarget = false;
            graphic.color = Color.clear;
            graphic.SetShape(leftTop - xMin, rightTop - xMin, leftBottom - xMin, rightBottom - xMin);
            return graphic;
        }

        private static float RoadEdgeAt(int edge, float y)
        {
            float row = (y - FirstEnemyFoot) / EnemyRowPitch;
            int first = Mathf.Clamp(Mathf.FloorToInt(row), 0, BattleConfig.EnemyRows - 2);
            return Mathf.LerpUnclamped(RoadEdges[first, edge], RoadEdges[first + 1, edge], row - first);
        }

        private static Rect TowerRect(int row, int column) =>
            new(DefenderCenters[column] - TowerWidth * 0.5f, FirstTowerTop + row * TowerRowPitch, TowerWidth, TowerHeight);

        private static Color Hex(int rgb) =>
            new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

        private static Color Fade(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }

        private static Sprite MakeShape()
        {
            const int size = 16;
            const int cut = 4;
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int nearestX = Mathf.Min(x, size - 1 - x);
                int nearestY = Mathf.Min(y, size - 1 - y);
                if (nearestX + nearestY >= cut)
                    pixels[y * size + x] = Color.white;
            }
            return MakeSprite("Pixel frame", size, size, pixels, new Vector4(6, 6, 6, 6));
        }

        private static Sprite MakeWoodGrain()
        {
            const int width = 192;
            const int height = 64;
            var pixels = new Color[width * height];
            Color darkFiber = Fade(Hex(0x27170E), 0.38f);
            Color lightFiber = Fade(Hex(0xA77850), 0.29f);
            for (int line = 0; line < 12; line++)
            {
                int y = 4 + line * 5;
                int start = 5 + line * 29 % 47;
                int end = width - 5 - line * 43 % 51;
                int split = (start + end) / 2 + (line % 3 - 1) * 24;
                int gap = 8 + line % 4 * 5;
                Color tint = line % 3 == 1 ? lightFiber : darkFiber;
                for (int x = start; x < end; x++)
                {
                    if (x >= split && x < split + gap)
                        continue;
                    int step = (x + line * 13) / 21 % 4 == 2 ? 1 : 0;
                    pixels[(y + step) * width + x] = tint;
                }
            }
            return MakeSprite("Pixel wood grain", width, height, pixels, Vector4.zero);
        }

        private static bool DefenseContains(Rect rect, Vector2 point)
        {
            if (!rect.Contains(point))
                return false;
            int x = Mathf.FloorToInt((point.x - rect.xMin) * DefenseTextureWidth / rect.width);
            int y = Mathf.FloorToInt((point.y - rect.yMin) * DefenseTextureHeight / rect.height);
            return IsDefensePixel(x, y);
        }

        private static bool IsDefensePixel(int x, int y)
        {
            // The DefenseStoneTile image uses a symmetric stepped alpha edge.
            int edgeY = Mathf.Min(y, DefenseTextureHeight - 1 - y);
            int edgeX = Mathf.Min(x, DefenseTextureWidth - 1 - x);
            if (edgeY < 2)
                return false;
            int inset = edgeY < 6 ? 18 : edgeY < 10 ? 14 : edgeY < 15 ? 10 : edgeY < 19 ? 6 : 2;
            return edgeX >= inset;
        }

        private static Sprite MakeDefenseShape(bool outline)
        {
            var pixels = new Color[DefenseTextureWidth * DefenseTextureHeight];
            for (int y = 0; y < DefenseTextureHeight; y++)
            for (int x = 0; x < DefenseTextureWidth; x++)
            {
                if (!IsDefensePixel(x, y))
                    continue;
                bool interior = IsDefensePixel(x + 3, y) && IsDefensePixel(x - 3, y) &&
                    IsDefensePixel(x, y + 3) && IsDefensePixel(x, y - 3);
                if (!outline || !interior)
                    pixels[y * DefenseTextureWidth + x] = Color.white;
            }
            return MakeSprite("Defense stone mask", DefenseTextureWidth, DefenseTextureHeight, pixels, Vector4.zero);
        }

        private static Sprite MakeHeart()
        {
            string[] pixels =
            {
                "01100110", "11111111", "11111111", "11111111",
                "01111110", "00111100", "00011000", "00000000"
            };
            var colors = new Color[64];
            for (int y = 0; y < 8; y++)
            for (int x = 0; x < 8; x++)
                if (pixels[y][x] == '1')
                    colors[(7 - y) * 8 + x] = Color.white;
            return MakeSprite("Pixel heart", 8, 8, colors, Vector4.zero);
        }

        private static Sprite MakeSprite(string name, int width, int height, Color[] pixels, Vector4 border)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = name,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Point
            };
            texture.SetPixels(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100,
                0, SpriteMeshType.FullRect, border);
        }
    }
}
