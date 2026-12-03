using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace MergeDefense
{
    public sealed partial class BattleHud
    {
        private BoardCell? dragSource;
        private int dragPointer;
        private bool dragActive;
        private bool suppressLeftGesture;
        private bool pointerFeedbackDirty = true;
        private Vector2 dragPosition;
        private Vector2 lastPointer = new(float.NegativeInfinity, float.NegativeInfinity);
        private string inputFeedback = "";

        private bool IsPlanning => battle.State.Phase == BattlePhase.Planning;

        private void WireDrag(UnityEngine.UI.Button button, BoardCell? cell)
        {
            BattleDragHandle handle = button.gameObject.AddComponent<BattleDragHandle>();
            handle.Begin = eventData =>
            {
                if (button.interactable)
                    BeginDrag(eventData, cell);
            };
            handle.Move = MoveDrag;
            handle.End = EndDrag;
            if (cell != null)
            {
                RectTransform bounds = (RectTransform)button.transform;
                handle.HitTest = (screenPoint, camera) =>
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(bounds, screenPoint, camera, out Vector2 local) &&
                    DefenseContains(new Rect(Vector2.zero, bounds.rect.size), new Vector2(local.x, -local.y));
            }
        }

        private void BeginDrag(PointerEventData eventData, BoardCell? source)
        {
            if (!IsPlanning || dragActive || suppressLeftGesture)
                return;

            BattleState state = battle.State;
            if (source is BoardCell cell)
            {
                if (state.GetTower(cell.Row, cell.Column) == null)
                    return;
                if (!IsSameCell(state.SelectedCell, cell))
                {
                    battle.CancelSelection();
                    battle.ClickCell(cell.Row, cell.Column);
                }
            }
            else if (state.Selection != BattleSelection.Summon)
            {
                battle.ClickSummon();
            }

            if (state.Selection == BattleSelection.None || (source == null && state.Selection != BattleSelection.Summon))
                return;

            inputFeedback = "";
            dragActive = true;
            dragSource = source;
            dragPointer = eventData.pointerId;
            dragPosition = eventData.position;
            InvalidatePointerFeedback();
        }

        private void MoveDrag(PointerEventData eventData)
        {
            if (!dragActive || eventData.pointerId != dragPointer)
                return;
            dragPosition = eventData.position;
            UpdatePointerFeedback();
        }

        private void EndDrag(PointerEventData eventData)
        {
            if (!dragActive || eventData.pointerId != dragPointer)
                return;
            dragActive = false;
            if (!IsPlanning)
            {
                InvalidatePointerFeedback();
                return;
            }

            BoardCell? target = PointToCell(ToLayoutPoint(eventData.position));
            BattleState state = battle.State;
            if (target is BoardCell cell && state.GetCellTarget(cell.Row, cell.Column) != CellTarget.None)
            {
                ClickCell(cell);
                return;
            }

            string message = "拖放已取消";
            if (target is BoardCell invalid && !IsSameCell(dragSource, invalid))
            {
                battle.ClickCell(invalid.Row, invalid.Column);
                if (state.Feedback.Length > 0)
                    message = state.Feedback;
            }
            battle.CancelSelection();
            inputFeedback = message;
            InvalidatePointerFeedback();
        }

        private void ClickCell(BoardCell cell)
        {
            if (dragActive || suppressLeftGesture || !IsPlanning)
                return;
            inputFeedback = "";
            battle.ClickCell(cell.Row, cell.Column);
        }

        private void ClickSummon()
        {
            if (dragActive || suppressLeftGesture || !IsPlanning)
                return;
            inputFeedback = "";
            battle.ClickSummon();
        }

        private void ClickWait()
        {
            if (dragActive || suppressLeftGesture || !IsPlanning)
                return;
            inputFeedback = "";
            battle.ClickWait();
        }

        private void CancelInteraction()
        {
            if (!IsPlanning)
                return;
            dragActive = false;
            inputFeedback = "";
            battle.CancelSelection();
            InvalidatePointerFeedback();
        }

        private void MergeSelectedTower()
        {
            if (dragActive || suppressLeftGesture || !IsPlanning)
                return;
            BattleState state = battle.State;
            BoardCell? target = null;
            for (int row = 0; row < BattleConfig.DefenderRows; row++)
            for (int column = 0; column < BattleConfig.Columns; column++)
            {
                if (state.GetCellTarget(row, column) != CellTarget.Merge)
                    continue;
                if (target != null)
                {
                    inputFeedback = "在棋盘上选择金色合成目标";
                    InvalidatePointerFeedback();
                    return;
                }
                target = new BoardCell(row, column);
            }
            if (target is BoardCell merge)
                ClickCell(merge);
        }

        private static bool HasMergeTarget(BattleState state)
        {
            for (int row = 0; row < BattleConfig.DefenderRows; row++)
            for (int column = 0; column < BattleConfig.Columns; column++)
                if (state.GetCellTarget(row, column) == CellTarget.Merge)
                    return true;
            return false;
        }

        private void RestartBattle()
        {
            dragActive = false;
            inputFeedback = "";
            ClearEffects();
            battle.Restart();
        }

        private void InvalidatePointerFeedback()
        {
            pointerFeedbackDirty = true;
            UpdatePointerFeedback();
        }

        private void UpdatePointerFeedback()
        {
            Vector2 position = dragActive ? dragPosition : Mouse.current != null
                ? Mouse.current.position.ReadValue() : new Vector2(-1, -1);
            if (!pointerFeedbackDirty && position == lastPointer)
                return;
            pointerFeedbackDirty = false;
            lastPointer = position;
            RenderPointerFeedback(ToLayoutPoint(position));
        }

        private Vector2 ToLayoutPoint(Vector2 screenPoint)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(layout, screenPoint, null, out Vector2 local);
            return new Vector2(local.x + ReferenceSize.x * 0.5f, ReferenceSize.y * 0.5f - local.y);
        }

        private static BoardCell? PointToCell(Vector2 point)
        {
            for (int row = 0; row < BattleConfig.DefenderRows; row++)
            for (int column = 0; column < BattleConfig.Columns; column++)
                if (DefenseContains(TowerRect(row, column), point))
                    return new BoardCell(row, column);
            return null;
        }

        private void RenderPointerFeedback(Vector2 point)
        {
            BattleState state = battle.State;
            ghostLayer.gameObject.SetActive(false);
            for (int row = 0; row < BattleConfig.EnemyRows; row++)
            for (int column = 0; column < BattleConfig.Columns; column++)
                enemyTiles[row, column].color = Color.clear;

            if (!IsPlanning)
            {
                selectedTowerLabel.text = "行动 → 塔群攻击 → 敌军推进";
                feedbackLabel.text = stepSummary;
                return;
            }

            BoardCell? hover = PointToCell(point);
            CellTarget hoverTarget = hover is BoardCell destination ? state.GetCellTarget(destination.Row, destination.Column) : CellTarget.None;
            TowerUnit selected = state.SelectedCell is BoardCell selection ? state.GetTower(selection.Row, selection.Column) : null;
            selectedTowerLabel.text = "守住三波来袭";
            feedbackLabel.text = state.Feedback.Length > 0 ? state.Feedback
                : inputFeedback.Length > 0 ? inputFeedback : stepSummary;

            if (state.Selection == BattleSelection.Summon)
            {
                selectedTowerLabel.text = $"部署 {TowerNames[(int)state.NextSummon]} ★1";
                if (state.Feedback.Length == 0)
                    feedbackLabel.text = "点选发亮空格放置 · Esc 或右键取消";
            }

            if (selected != null && state.SelectedCell is BoardCell source)
            {
                HighlightRange(source.Column, state.GetTowerStats(selected.Kind).AttackRadius, Sky, 0.19f);
                selectedTowerLabel.text = $"{TowerNames[(int)selected.Kind]} ★{selected.Stars}  ·  选择移动或合成";
                if (state.Feedback.Length == 0 && inputFeedback.Length == 0)
                    feedbackLabel.text = "蓝格移动 · 金格合成 · Esc 或右键取消";
            }

            if (hover is BoardCell target)
            {
                if (hoverTarget != CellTarget.None)
                    PreviewDestination(state, target, hoverTarget, selected);
                else if (state.Selection == BattleSelection.None && state.GetTower(target.Row, target.Column) is TowerUnit tower)
                    PreviewTower(state, target, tower);
            }
            else if (state.Selection == BattleSelection.None)
            {
                if (!PreviewEnemy(point))
                    PreviewForecast(state, point);
            }

            if (dragActive)
            {
                TowerKind dragKind = dragSource == null ? state.NextSummon : selected?.Kind ?? state.NextSummon;
                Vector2 ghostPosition = hover is BoardCell drop && hoverTarget != CellTarget.None
                    ? TowerRect(drop.Row, drop.Column).center
                    : new Vector2(Mathf.Clamp(point.x, 38, 1562), Mathf.Clamp(point.y - 29, 38, 853));
                string label = hoverTarget switch
                {
                    CellTarget.Summon => "释放召唤",
                    CellTarget.Move => "释放移动",
                    CellTarget.Merge => "释放合成",
                    _ => "不可放置"
                };
                ShowGhost(dragKind, ghostPosition, label, hoverTarget == CellTarget.None ? Coral : TargetColor(hoverTarget));
            }
        }

        private void PreviewDestination(BattleState state, BoardCell target, CellTarget action, TowerUnit selected)
        {
            TowerKind kind = action == CellTarget.Summon ? state.NextSummon : selected.Kind;
            TowerStats stats = state.GetTowerStats(kind);
            if (action == CellTarget.Merge)
            {
                HighlightRange(target.Column, stats.MergeRadius, Amber, 0.36f);
                selectedTowerLabel.text = $"合成 {TowerNames[(int)kind]} ★2  ·  第 {target.Column + 1} 列";
                feedbackLabel.text = $"升星技能对覆盖区每名敌人造成 {stats.MergeDamage} 点伤害";
            }
            else
            {
                HighlightRange(target.Column, stats.AttackRadius, TargetColor(action), 0.31f);
                selectedTowerLabel.text = $"{(action == CellTarget.Summon ? "部署" : "移至")}第 {target.Column + 1} 列  ·  {TowerNames[(int)kind]}";
                feedbackLabel.text = action == CellTarget.Summon ? "放置后，参与本回合普攻" : "移动后，按预览战线攻击";
            }

            if (!dragActive)
                ShowGhost(kind, TowerRect(target.Row, target.Column).center, action == CellTarget.Merge ? "★2" : "", TargetColor(action));
        }

        private void PreviewTower(BattleState state, BoardCell cell, TowerUnit tower)
        {
            TowerStats stats = state.GetTowerStats(tower.Kind);
            HighlightRange(cell.Column, stats.AttackRadius, Sky, 0.19f);
            int left = Mathf.Max(0, cell.Column - stats.AttackRadius) + 1;
            int right = Mathf.Min(BattleConfig.Columns - 1, cell.Column + stats.AttackRadius) + 1;
            string columns = left == right ? $"{left} 列" : $"{left}–{right} 列";
            selectedTowerLabel.text = $"{TowerNames[(int)tower.Kind]} ★{tower.Stars}  ·  普攻覆盖 {columns}";
            int damage = tower.Stars == 1 ? stats.OneStarDamage : stats.TwoStarDamage;
            feedbackLabel.text = $"普攻伤害 {damage}  ·  升星技能伤害 {stats.MergeDamage}";
        }

        private bool PreviewEnemy(Vector2 point)
        {
            foreach (EnemyView view in enemies.Values)
            {
                if (!view.Contains(point))
                    continue;
                EnemyUnit enemy = view.Unit;
                selectedTowerLabel.text = $"{EnemyNames[(int)enemy.Kind]}  ·  第 {enemy.Column + 1} 列";
                feedbackLabel.text = $"生命 {enemy.Health}  ·  推进 {enemy.Speed} 格  ·  突破 −{enemy.BreachDamage}";
                int nextRow = enemy.Row + enemy.Speed;
                if (nextRow < BattleConfig.EnemyRows)
                    enemyTiles[nextRow, enemy.Column].color = Fade(Coral, 0.36f);
                return true;
            }
            return false;
        }

        private void PreviewForecast(BattleState state, Vector2 point)
        {
            for (int column = 0; column < forecastRects.Length; column++)
            {
                if (!forecastRects[column].Contains(point))
                    continue;

                var details = new StringBuilder();
                foreach (EnemySpawn spawn in state.NextSpawns)
                {
                    if (spawn.Column != column)
                        continue;
                    EnemyStats stats = state.GetEnemyStats(spawn.Kind);
                    if (details.Length != 0)
                        details.Append("  /  ");
                    details.Append($"{EnemyNames[(int)spawn.Kind]} 血 {stats.Health} · 进 {stats.Speed} · 突破 −{stats.BreachDamage}");
                }
                selectedTowerLabel.text = $"T{state.Turn + 1:00}  ·  第 {column + 1} 列来敌";
                feedbackLabel.text = details.Length == 0 ? "这条战线没有增援" : details.ToString();
                return;
            }
        }

        private void HighlightRange(int sourceColumn, int radius, Color tint, float alpha)
        {
            int first = Mathf.Max(0, sourceColumn - radius);
            int last = Mathf.Min(BattleConfig.Columns - 1, sourceColumn + radius);
            for (int row = 0; row < BattleConfig.EnemyRows; row++)
            for (int column = first; column <= last; column++)
                enemyTiles[row, column].color = Fade(tint, alpha);
        }

        private void ShowGhost(TowerKind kind, Vector2 position, string label, Color color)
        {
            ghostLayer.gameObject.SetActive(true);
            int index = (int)kind;
            SetIcon(ghostIcon, ghostSymbol, towerIcons[index], TowerSymbols[index], Fade(color, 0.85f));
            ghostIcon.color = Fade(Color.white, 0.74f);
            Rect silhouette = new(position.x - 39, position.y - 50, 78, 78);
            PlaceRect(ghostIcon.rectTransform, silhouette);
            PlaceRect(ghostSymbol.rectTransform, silhouette);
            ghostBadge.gameObject.SetActive(label.Length != 0);
            if (label.Length == 0)
                return;
            PlaceRect(ghostBadge.rectTransform, new Rect(position.x - 50, position.y + 21, 100, 25));
            ghostLabel.text = label;
            ghostLabel.color = color;
        }

        private static Color TargetColor(CellTarget target) => target switch
        {
            CellTarget.Summon => Mint,
            CellTarget.Move => Sky,
            CellTarget.Merge => Amber,
            _ => Color.clear
        };

        private static bool IsSameCell(BoardCell? source, BoardCell target) =>
            source is BoardCell cell && cell.Row == target.Row && cell.Column == target.Column;
    }
}

