using UnityEngine;
using UnityEngine.UI;

namespace MergeDefense
{
    public sealed partial class BattleHud
    {
        private static readonly Color Background = Hex(0x09121C);
        private static readonly Color PanelFrame = Hex(0x293C4A);
        private static readonly Color PanelFill = Hex(0x101D29);
        private static readonly Color Tile = Hex(0x142532);
        private static readonly Color Grid = Hex(0x304858);
        private static readonly Color Occupied = Hex(0x1A303D);
        private static readonly Color Coverage = Hex(0x193C3E);
        private static readonly Color MoveTile = Hex(0x1B3546);
        private static readonly Color MergeTile = Hex(0x3B342B);
        private static readonly Color Selected = Hex(0x20504B);
        private static readonly Color Ink = Hex(0xE9F4EF);
        private static readonly Color Soft = Hex(0xA7BFC9);
        private static readonly Color Muted = Hex(0x7A9BA8);
        private static readonly Color Mint = Hex(0x78E6BD);
        private static readonly Color Sky = Hex(0x8DCCFF);
        private static readonly Color Amber = Hex(0xFFE097);
        private static readonly Color Coral = Hex(0xFF8C82);
        private static readonly Color Rose = Hex(0xFFA8C5);
        private static readonly Color Orange = Hex(0xFFAA77);

        private static readonly Vector2 ReferenceSize = new(1440, 900);
        private const float TileX = 110, TilePitch = 138, TileWidth = 128;
        private const float EnemyTop = 224, EnemyPitch = 75, EnemyHeight = 67;
        private const float TowerTop = 580, TowerPitch = 87, TowerHeight = 78;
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
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            var canvasRect = (RectTransform)canvasObject.transform;
            var backdrop = RectNode(canvasRect, "Backdrop", default);
            Stretch(backdrop);
            Picture(backdrop, Background);
            var cancelSurface = ButtonFor(Picture(backdrop, Color.clear, name: "DeselectSurface"), battle.CancelSelection,
                animate: false);
            Stretch(cancelSurface.GetComponent<RectTransform>());

            layout = RectNode(canvasRect, "BattleLayout", default);
            layout.anchorMin = layout.anchorMax = layout.pivot = new Vector2(0.5f, 0.5f);
            layout.sizeDelta = ReferenceSize;
            layout.anchoredPosition = Vector2.zero;
            BuildHeader();
            BuildBattlefield();
            BuildSidebar();
            BuildResult();
            BuildAudio();
        }

        private void BuildHeader()
        {
            Panel(layout, "BattleHeader", new Rect(48, 31, 1344, 96));
            Plate(layout, "TitleAccent", new Rect(72, 54, 3, 49), Mint);
            Label(layout, "Title", new Rect(89, 43, 385, 48), "合成防线", 40, Ink, bold: true);
            Label(layout, "LevelName", new Rect(91, 91, 360, 25), "首关   /   六列防守", 17, Soft);
            Plate(layout, "HealthDivider", new Rect(866, 51, 1, 56), Grid);
            Plate(layout, "RoundDivider", new Rect(1122, 51, 1, 56), Grid);
            Plate(layout, "WaveDivider", new Rect(1250, 51, 1, 56), Grid);
            Label(layout, "BaseLabel", new Rect(887, 52, 133, 25), "基地生命", 17, Soft);
            healthLabel = Label(layout, "BaseHealth", new Rect(1004, 47, 91, 34), "6 / 6", 24, Ink, Right, true);
            healthPips = new Image[6];
            for (int i = 0; i < healthPips.Length; i++)
                healthPips[i] = Plate(layout, $"BaseHealthPip{i + 1}", new Rect(888 + i * 35, 91, 29, 6), Mint, tiled: true);
            Label(layout, "RoundHeading", new Rect(1143, 50, 85, 23), "回合", 16, Soft, Center);
            turnLabel = Label(layout, "CurrentTurn", new Rect(1143, 72, 85, 37), "01", 28, Ink, Center, true);
            Label(layout, "WaveHeading", new Rect(1266, 50, 108, 23), "波次", 16, Soft, Center);
            waveLabel = Label(layout, "CurrentWave", new Rect(1266, 72, 108, 37), "1 / 3", 28, Ink, Center, true);
        }

        private void BuildBattlefield()
        {
            RectTransform field = Panel(layout, "Battlefield", new Rect(48, 147, 910, 696));
            Label(field, "BattlefieldName", new Rect(24, 11, 130, 34), "战场", 24, Ink, bold: true);
            Label(field, "EnemyDirection", new Rect(551, 15, 335, 28), "敌军入口  ↓  基地方向", 16, Soft, Right);
            Plate(layout, "FieldRule", new Rect(72, 193, 864, 1), Grid);

            enemyTiles = new Image[BattleConfig.EnemyRows, BattleConfig.Columns];
            towerCells = new TowerCellView[BattleConfig.DefenderRows, BattleConfig.Columns];
            laneAlerts = new Image[BattleConfig.Columns];
            for (int col = 0; col < BattleConfig.Columns; col++)
            {
                float x = TileX + col * TilePitch;
                Label(layout, $"Lane{col + 1}", new Rect(x, 195, TileWidth, 28), (col + 1).ToString("00"), 16, Soft, Center);
                for (int row = 0; row < BattleConfig.EnemyRows; row++)
                {
                    Rect rect = EnemyRect(row, col);
                    Plate(layout, $"EnemyCell{row + 1}-{col + 1}", rect, Grid, tiled: true);
                    enemyTiles[row, col] = Plate(layout, $"EnemySurface{row + 1}-{col + 1}",
                        Inset(rect, 1), EnemyTile(row, col), tiled: true);
                }
                laneAlerts[col] = Plate(layout, $"LaneAlert{col + 1}", new Rect(x, 530, TileWidth, 4), Grid, tiled: true);
                for (int row = 0; row < BattleConfig.DefenderRows; row++)
                    towerCells[row, col] = BuildTower(row, col);
            }

            for (int row = 0; row < BattleConfig.EnemyRows; row++)
                Label(layout, $"EnemyRow{row + 1}", new Rect(65, EnemyTop + row * EnemyPitch, 37, EnemyHeight),
                    $"E{row + 1}", 16, row == 3 ? Coral : Muted, Center, true);
            for (int row = 0; row < BattleConfig.DefenderRows; row++)
                Label(layout, $"TowerRow{row + 1}", new Rect(65, TowerTop + row * TowerPitch, 37, TowerHeight),
                    $"D{row + 1}", 16, Mint, Center, true);

            Plate(layout, "DefensiveLine", new Rect(110, 544, 818, 25), Hex(0x203940), tiled: true);
            Label(layout, "DefensiveLineLabel", new Rect(124, 544, 146, 25), "防线", 15, Mint, bold: true);
            Label(layout, "BreachLegend", new Rect(495, 544, 419, 25), "红色预警  ·  下次推进可突破", 14, Soft, Right);

            Plate(layout, "LegendLine", new Rect(72, 772, 864, 1), Grid);
            Label(layout, "DefenseLegend", new Rect(73, 782, 90, 40), "普攻覆盖", 17, Ink, bold: true);
            Label(layout, "CrossbowLegend", new Rect(186, 782, 163, 40), "弩塔  本列", 17, Mint);
            Label(layout, "FireLegend", new Rect(363, 782, 197, 40), "火塔  左右各 1 列", 17, Amber);
            Label(layout, "LightningLegend", new Rect(551, 782, 197, 40), "雷塔  左右各 2 列", 17, Sky);
            Label(layout, "SpeedLegend", new Rect(750, 782, 181, 40), ">>2  快袭推进两格", 15, Soft, Right);

            enemyLayer = RectNode(layout, "EnemyUnits", new Rect(0, 0, ReferenceSize.x, ReferenceSize.y));
            effectLayer = RectNode(layout, "CombatEffects", new Rect(0, 0, ReferenceSize.x, ReferenceSize.y));
        }

        private TowerCellView BuildTower(int row, int col)
        {
            Rect rect = TowerRect(row, col);
            string coordinate = $"D{row + 1}-{col + 1}";
            Image frame = Plate(layout, coordinate, rect, Grid, tiled: true);
            var root = frame.rectTransform;
            Image surface = Plate(root, "CellSurface", new Rect(2, 2, rect.width - 4, rect.height - 4), Tile, tiled: true);
            Button button = ButtonFor(frame, () => battle.ClickCell(row, col));
            button.targetGraphic = surface;
            Text mark = Label(root, "TargetMark", new Rect(100, 4, 23, 22), "+", 18, Grid, Center, true);
            var unit = RectNode(root, "Tower", new Rect(0, 0, rect.width, rect.height));
            var iconRect = new Rect(4, 4, 67, 67);
            return new TowerCellView
            {
                Button = button,
                Frame = frame,
                Surface = surface,
                Mark = mark,
                Unit = unit.gameObject,
                Icon = Art(unit, "Icon", iconRect),
                Symbol = Label(unit, "Symbol", iconRect, "", 29, Mint, Center, true),
                Name = Label(unit, "TowerName", new Rect(70, 23, 54, 25), "", 18, Ink, Left, true),
                Stars = Label(unit, "Stars", new Rect(70, 48, 54, 20), "", 17, Amber)
            };
        }

        private EnemyView BuildEnemy()
        {
            var root = RectNode(enemyLayer, "Enemy", default);
            root.pivot = new Vector2(0.5f, 0.5f);
            Image frame = Picture(root, Occupied, tileShape);
            return new EnemyView
            {
                Root = root,
                Frame = frame,
                Icon = Art(root, "Icon", default),
                Symbol = Label(root, "Symbol", default, "", 22, Coral, Center, true),
                Name = Label(root, "EnemyName", default, "", 15, Soft, Left, true),
                Health = Label(root, "EnemyHealth", default, "", 20, Ink, Left, true),
                Badge = Label(root, "Speed", default, "", 13, Rose, Center, true)
            };
        }

        private void BuildSidebar()
        {
            RectTransform goal = Panel(layout, "Goal", new Rect(978, 147, 414, 121));
            Label(goal, "GoalLabel", new Rect(21, 12, 211, 25), "当前目标", 17, Mint, bold: true);
            phaseDot = Plate(goal, "PhaseDot", new Rect(293, 21, 8, 8), Mint, tiled: true);
            phaseLabel = Label(goal, "BattlePhase", new Rect(310, 13, 85, 25), "", 16, Soft);
            Label(goal, "Mission", new Rect(20, 38, 377, 39), "守住 3 波，保住基地", 27, Ink, bold: true);
            wavePips = new Image[3];
            for (int i = 0; i < wavePips.Length; i++)
                wavePips[i] = Plate(goal, $"WavePip{i + 1}", new Rect(22 + i * 126, 95, 118, 6), Grid, tiled: true);

            RectTransform forecast = Panel(layout, "Forecast", new Rect(978, 284, 414, 147));
            Label(forecast, "ForecastHeading", new Rect(21, 11, 211, 34), "下一回合来敌", 22, Ink, bold: true);
            nextTurnLabel = Label(forecast, "ForecastTurn", new Rect(268, 12, 125, 32), "", 17, Soft, Right, true);
            nextColumns = new Image[BattleConfig.Columns];
            nextNumbers = new Text[BattleConfig.Columns];
            for (int i = 0; i < nextColumns.Length; i++)
            {
                float x = 21 + i * 63;
                Plate(forecast, $"ForecastLane{i + 1}", new Rect(x, 57, 57, 43), Grid, tiled: true);
                nextColumns[i] = Plate(forecast, $"ForecastLaneSurface{i + 1}", new Rect(x + 1, 58, 55, 41), Tile, tiled: true);
                nextNumbers[i] = Label(forecast, $"ForecastLaneNumber{i + 1}", new Rect(x, 57, 57, 43),
                    $"{i + 1}", 18, Soft, Center, true);
            }
            incomingLabel = Label(forecast, "IncomingUnits", new Rect(21, 106, 373, 32), "", 17, Soft);

            RectTransform orders = Panel(layout, "Orders", new Rect(978, 447, 414, 209));
            Label(orders, "OrdersHeading", new Rect(21, 12, 160, 34), "布阵指令", 22, Ink, bold: true);
            cancelButton = ActionButton(orders, "CancelButton", new Rect(301, 15, 93, 30), "取消选择", Grid, Soft,
                battle.CancelSelection, 15);
            var summon = Plate(orders, "SummonButton", new Rect(21, 59, 246, 62), Mint, tiled: true);
            summonButton = ButtonFor(summon, battle.ClickSummon);
            var iconRect = new Rect(8, 4, 53, 53);
            summonIcon = Art(summon.rectTransform, "SummonIcon", iconRect);
            summonSymbol = Label(summon.rectTransform, "SummonSymbol", iconRect, "", 23, Background, Center, true);
            summonLabel = Label(summon.rectTransform, "SummonPreview", new Rect(62, 2, 182, 57), "", 23, Background, Left, true);
            waitButton = ActionButton(orders, "WaitButton", new Rect(278, 59, 115, 62), "等待", Grid, Ink,
                battle.ClickWait, 21);
            orderLabel = Label(orders, "OrderHelp", new Rect(21, 131, 373, 31), "", 17, Ink);
            Label(orders, "RoundOrder", new Rect(21, 166, 373, 28), "每次行动后，塔先攻击，敌人再推进", 16, Soft);

            RectTransform report = Panel(layout, "CombatReport", new Rect(978, 672, 414, 171));
            Label(report, "ReportHeading", new Rect(21, 12, 211, 32), "战斗记录", 22, Ink, bold: true);
            soundLabel = ActionButton(report, "SoundButton", new Rect(303, 14, 89, 29), "音效开", Tile, Soft,
                ToggleSound, 15).GetComponentInChildren<Text>();
            phaseSegments = new[]
            {
                BuildStage(report, 21, "行动"), BuildStage(report, 115, "攻击"),
                BuildStage(report, 209, "推进"), BuildStage(report, 303, "突破")
            };
            feedbackLabel = Label(report, "BattleFeedback", new Rect(21, 96, 369, 54), "", 17, Soft);
            feedbackLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
            feedbackLabel.alignment = TextAnchor.UpperLeft;
        }

        private void BuildResult()
        {
            resultPanel = RectNode(layout, "BattleResult", new Rect(0, 0, ReferenceSize.x, ReferenceSize.y));
            Image veil = Picture(resultPanel, Fade(Background, 0.82f));
            veil.raycastTarget = true;
            RectTransform sheet = Panel(resultPanel, "ResultSheet", new Rect(449, 294, 542, 312));
            Plate(sheet, "ResultLine", new Rect(33, 29, 476, 3), Mint);
            Label(sheet, "ResultHeading", new Rect(31, 50, 480, 27), "战斗结算", 19, Soft, Center);
            resultTitle = Label(sheet, "ResultTitle", new Rect(25, 89, 492, 61), "", 45, Mint, Center, true);
            resultSummary = Label(sheet, "ResultSummary", new Rect(23, 169, 496, 37), "", 20, Ink, Center);
            ActionButton(sheet, "RestartButton", new Rect(148, 229, 246, 55), "再战一局", Mint, Background,
                RestartBattle, 23);
            resultPanel.gameObject.SetActive(false);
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
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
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
                normalColor = Hex(0xE3E9EA),
                selectedColor = Color.white,
                highlightedColor = Color.white,
                pressedColor = Hex(0xA9CBC5),
                disabledColor = Hex(0x829099),
                colorMultiplier = 1f,
                fadeDuration = 0.12f
            };
            button.onClick.AddListener(onClick);
            return button;
        }

        private RectTransform Panel(RectTransform parent, string name, Rect rect)
        {
            var frame = RectNode(parent, name, rect);
            bool fullPanel = rect.height >= 90;
            Picture(frame, PanelFrame, fullPanel ? rounded : tileShape);
            Picture(RectNode(frame, "PanelFill", new Rect(1, 1, rect.width - 2, rect.height - 2)),
                PanelFill, fullPanel ? rounded : tileShape);
            return frame;
        }

        private Image Plate(RectTransform parent, string name, Rect rect, Color color, bool tiled = false)
        {
            return Picture(RectNode(parent, name, rect), color, tiled ? tileShape : null);
        }

        private static Image Picture(RectTransform rect, Color color, Sprite sprite = null, string name = null)
        {
            if (name != null)
                rect = RectNode(rect, name, default);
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

        private static Rect Inset(Rect rect, float amount) =>
            new(rect.x + amount, rect.y + amount, rect.width - 2 * amount, rect.height - 2 * amount);

        private static Rect EnemyRect(int row, int col) =>
            new(TileX + col * TilePitch, EnemyTop + row * EnemyPitch, TileWidth, EnemyHeight);

        private static Rect TowerRect(int row, int col) =>
            new(TileX + col * TilePitch, TowerTop + row * TowerPitch, TileWidth, TowerHeight);

        private static Color EnemyTile(int row, int col)
        {
            if (row == BattleConfig.EnemyRows - 1)
                return col % 2 == 0 ? Hex(0x26303A) : Hex(0x252E37);
            return col % 2 == 0 ? Tile : Hex(0x172935);
        }

        private static Color Hex(int rgb) =>
            new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

        private static Color Fade(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }

        private static Sprite MakeShape(int radius)
        {
            int size = radius * 2 + 2;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Battle HUD round corners",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - Mathf.Clamp(x + 0.5f, radius, size - radius);
                    float dy = y + 0.5f - Mathf.Clamp(y + 0.5f, radius, size - radius);
                    pixels[y * size + x] = Fade(Color.white, Mathf.Clamp01(radius - Mathf.Sqrt(dx * dx + dy * dy) + 0.1f));
                }
            }
            texture.SetPixels(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100, 0,
                SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
        }
    }
}
