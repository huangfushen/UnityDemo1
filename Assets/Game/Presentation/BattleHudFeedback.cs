using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MergeDefense
{
    public sealed partial class BattleHud
    {
        private const float MoveDuration = 0.28f;
        private const string OpeningTip = "每回合可执行一次行动。点塔可查看攻击覆盖。";
        private readonly List<Effect> activeEffects = new();
        private readonly Stack<Effect> effectPool = new();
        private readonly AudioClip[] cues = new AudioClip[6];
        private AudioSource audioSource;
        private Text soundLabel;
        private Image[] phaseSegments;
        private string stepSummary = OpeningTip;
        private int attacksThisTurn;
        private int breachesThisTurn;
        private int healthAtActionStart;
        private int resolvedTurn;
        private bool muted;

        private Image BuildStage(RectTransform parent, float x, string description)
        {
            var bar = Plate(parent, description + "Stage", new Rect(x, 57, 88, 30), Tile, tiled: true);
            Label(bar.rectTransform, "Label", new Rect(0, 0, 88, 30), description, 15, Soft, Center, true);
            return bar;
        }

        private void ShowStep(BattleStep step)
        {
            int stage = -1;
            switch (step.Kind)
            {
                case BattleStepKind.Action:
                    attacksThisTurn = 0;
                    breachesThisTurn = 0;
                    healthAtActionStart = battle.State.BaseHealth;
                    resolvedTurn = battle.State.Turn;
                    stage = 0;
                    stepSummary = step.Action switch
                    {
                        BattleAction.Summon => "新塔已部署。",
                        BattleAction.Move => "防御塔已移动，攻击覆盖已更新。",
                        BattleAction.Merge => "合成完成，准备释放升星技能。",
                        _ => "保持阵型，塔群准备攻击。"
                    };
                    if (step.TowerCell is BoardCell target)
                        Pulse(TowerRect(target.Row, target.Column), Mint, 0.22f);
                    if (step.SourceCell is BoardCell source && step.TowerCell is BoardCell destination)
                        Trace(TowerRect(source.Row, source.Column).center, TowerRect(destination.Row, destination.Column).center,
                            Mint, 0.21f);
                    PlayCue(0, 0.39f);
                    break;

                case BattleStepKind.MergeSkill:
                case BattleStepKind.TowerAttack:
                {
                    stage = 1;
                    bool merge = step.Kind == BattleStepKind.MergeSkill;
                    int kind = (int)step.TowerKind.Value;
                    BoardCell attacker = step.TowerCell.Value;
                    Rect tower = TowerRect(attacker.Row, attacker.Column);
                    Color color = merge ? Amber : towerColors[kind];
                    float seconds = merge ? 0.40f : 0.23f;
                    if (!merge)
                        attacksThisTurn++;
                    stepSummary = merge
                        ? $"{TowerNames[kind]}升星技能 · 命中 {step.Hits.Count} 个敌人"
                        : $"{attacker.Column + 1} 列{TowerNames[kind]}攻击 · 命中 {step.Hits.Count} 个敌人";
                    Pulse(tower, color, seconds);
                    foreach (BattleHit hit in step.Hits)
                    {
                        Rect tile = EnemyRect(hit.Row, hit.Column);
                        Trace(tower.center, tile.center, color, seconds);
                        FloatText(tile.center + new Vector2(29, -8), hit.Defeated ? $"−{hit.Damage} 击破" : $"−{hit.Damage}",
                            color, seconds + 0.10f);
                    }
                    PlayCue(merge ? 3 : 1, merge ? 0.62f : 0.30f);
                    break;
                }

                case BattleStepKind.EnemyAdvance:
                    stage = 2;
                    stepSummary = $"幸存敌人推进 · {step.Moves.Count} 名";
                    foreach (EnemyMove move in step.Moves)
                    {
                        if (enemies.TryGetValue(move.EnemyId, out EnemyView view))
                        {
                            view.MoveUntil = Time.unscaledTime + MoveDuration;
                            view.Animate(Time.unscaledTime);
                        }
                    }
                    if (step.Moves.Count > 0)
                        PlayCue(2, 0.32f);
                    break;

                case BattleStepKind.Breach:
                    stage = 3;
                    int previousLoss = breachesThisTurn;
                    breachesThisTurn = healthAtActionStart - battle.State.BaseHealth;
                    int damage = breachesThisTurn - previousLoss;
                    stepSummary = $"{step.Moves.Count} 名敌人突破 · 基地损失 {damage} 点生命";
                    foreach (EnemyMove move in step.Moves)
                    {
                        float x = EnemyRect(move.FromRow, move.Column).x;
                        Pulse(new Rect(x, 525, TileWidth, 44), Coral, 0.37f);
                        FloatText(new Vector2(x + TileWidth * 0.5f, 547), "突破", Coral, 0.39f);
                    }
                    Pulse(new Rect(875, 44, 235, 68), Coral, 0.40f);
                    PlayCue(4, 0.70f);
                    break;

                case BattleStepKind.Reinforcements:
                    stepSummary = $"{step.SpawnedEnemies.Count} 名敌人进入战场。";
                    foreach (EnemyUnit enemy in step.SpawnedEnemies)
                        Pulse(EnemyRect(enemy.Row, enemy.Column), Coral, 0.32f);
                    break;

                case BattleStepKind.TurnReady:
                    stepSummary = $"第 {resolvedTurn} 回合 · 出击 {attacksThisTurn} 次 / 基地损失 {breachesThisTurn}";
                    break;

                case BattleStepKind.Victory:
                case BattleStepKind.Defeat:
                    bool won = step.Kind == BattleStepKind.Victory;
                    stepSummary = won ? "已消灭全部敌人。" : "基地生命已耗尽。";
                    PlayCue(won ? 5 : 4, 0.60f);
                    break;
            }
            for (int i = 0; i < phaseSegments.Length; i++)
                phaseSegments[i].color = i == stage ? i == 3 ? MergeTile : Coverage : Tile;
            feedbackLabel.text = stepSummary;
        }

        private void Pulse(Rect area, Color color, float seconds)
        {
            var effect = GetEffect(seconds, Fade(color, 0.47f), false);
            PlaceRect(effect.Root, area);
        }

        private void Trace(Vector2 start, Vector2 end, Color color, float seconds)
        {
            Vector2 path = end - start;
            if (path.sqrMagnitude < 0.01f)
                return;
            var effect = GetEffect(seconds, Fade(color, 0.77f), false);
            PlaceRect(effect.Root, new Rect(start.x, start.y, path.magnitude, 2.5f));
            effect.Root.localRotation = Quaternion.Euler(0, 0, -Mathf.Atan2(path.y, path.x) * Mathf.Rad2Deg);
        }

        private void FloatText(Vector2 position, string text, Color color, float seconds)
        {
            var effect = GetEffect(seconds, color, true);
            effect.Label.text = text;
            PlaceRect(effect.Root, new Rect(position.x - 47, position.y - 13, 94, 26));
            effect.InitialY = effect.Root.anchoredPosition.y;
        }

        private Effect GetEffect(float seconds, Color color, bool isText)
        {
            Effect effect;
            if (effectPool.Count > 0)
            {
                effect = effectPool.Pop();
            }
            else
            {
                RectTransform root = RectNode(effectLayer, "CombatCue", default);
                effect = new Effect
                {
                    Root = root,
                    Graphic = Picture(root, color, tileShape),
                    Label = Label(root, "Damage", default, "", 17, color, Center, true)
                };
                Stretch(effect.Label.rectTransform);
                var shadow = effect.Label.gameObject.AddComponent<Shadow>();
                shadow.effectColor = Background;
            }
            effect.Root.SetAsLastSibling();
            effect.Root.localRotation = Quaternion.identity;
            effect.Root.gameObject.SetActive(true);
            effect.Graphic.enabled = !isText;
            effect.Label.enabled = isText;
            effect.Color = color;
            effect.Started = Time.unscaledTime;
            effect.Duration = seconds;
            activeEffects.Add(effect);
            effect.Graphic.color = color;
            effect.Label.color = color;
            return effect;
        }

        private void AnimateEffects()
        {
            for (int i = activeEffects.Count - 1; i >= 0; i--)
            {
                Effect effect = activeEffects[i];
                float progress = (Time.unscaledTime - effect.Started) / effect.Duration;
                if (progress >= 1f)
                {
                    RecycleEffect(i);
                    continue;
                }
                Color tint = Fade(effect.Color, effect.Color.a * (1f - progress * progress));
                if (effect.Label.enabled)
                {
                    effect.Label.color = tint;
                    Vector2 anchor = effect.Root.anchoredPosition;
                    anchor.y = effect.InitialY + progress * 14;
                    effect.Root.anchoredPosition = anchor;
                }
                else
                {
                    effect.Graphic.color = tint;
                }
            }
        }

        private void ClearEffects()
        {
            for (int i = activeEffects.Count - 1; i >= 0; i--)
                RecycleEffect(i);
            foreach (Image segment in phaseSegments)
                segment.color = Tile;
            stepSummary = OpeningTip;
        }

        private void RecycleEffect(int index)
        {
            Effect effect = activeEffects[index];
            effect.Root.gameObject.SetActive(false);
            effectPool.Push(effect);
            activeEffects.RemoveAt(index);
        }

        private void BuildAudio()
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            cues[0] = Tone("Order", 0.12f, 380f, 460f);
            cues[1] = Tone("Hit", 0.09f, 255f, 105f);
            cues[2] = Tone("March", 0.16f, 115f, 83f);
            cues[3] = Tone("Merge", 0.37f, 320f, 810f);
            cues[4] = Tone("Breach", 0.32f, 165f, 54f);
            cues[5] = Tone("Victory", 0.52f, 400f, 700f);
        }

        private void ToggleSound()
        {
            muted = !muted;
            audioSource.mute = muted;
            soundLabel.text = muted ? "音效关" : "音效开";
        }

        private void PlayCue(int index, float volume)
        {
            if (!muted)
                audioSource.PlayOneShot(cues[index], volume);
        }

        private static AudioClip Tone(string name, float seconds, float from, float to)
        {
            const int sampleRate = 22050;
            int count = Mathf.RoundToInt(seconds * sampleRate);
            var samples = new float[count];
            for (int i = 0; i < samples.Length; i++)
            {
                float time = (float)i / sampleRate;
                float progress = time / seconds;
                float phase = 2 * Mathf.PI * time * Mathf.Lerp(from, to, progress * 0.5f);
                float envelope = Mathf.Min(time / 0.014f, 1f) * (1 - progress) * (1 - progress);
                samples[i] = (Mathf.Sin(phase) + Mathf.Sin(phase * 1.5f) * 0.24f) * envelope * 0.33f;
            }
            var clip = AudioClip.Create(name, samples.Length, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private sealed class Effect
        {
            public RectTransform Root;
            public Image Graphic;
            public Text Label;
            public Color Color;
            public float InitialY;
            public float Started;
            public float Duration;
        }
    }
}
