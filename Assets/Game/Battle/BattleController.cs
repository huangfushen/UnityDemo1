using System;
using UnityEngine;

namespace MergeDefense
{
    [DisallowMultipleComponent]
    public sealed class BattleController : MonoBehaviour
    {
        [SerializeField] private BattleConfig configuration = new BattleConfig();

        private float secondsUntilStep;
        private bool publishingStep;

        public BattleState State { get; private set; }
        public event Action Changed;
        public event Action<BattleStep> StepPlayed;

        private void Awake()
        {
            EnsureState();
        }

        private void OnEnable()
        {
            EnsureState();
        }

        private void Update()
        {
            if (State == null || State.Phase != BattlePhase.Resolving)
                return;

            secondsUntilStep -= Time.unscaledDeltaTime;
            if (secondsUntilStep <= 0f)
                PlayStep();
        }

        public void ClickCell(int row, int column) => ApplyInput(() => State.ClickCell(row, column));
        public void ClickSummon() => ApplyInput(() => State.ClickSummon());
        public void ClickWait() => ApplyInput(() => State.ClickWait());
        public void CancelSelection() => ApplyInput(() => State.CancelSelection());

        public void Restart()
        {
            if (!isActiveAndEnabled || publishingStep || State == null || State.Phase == BattlePhase.Resolving)
                return;

            State = new BattleState(configuration);
            secondsUntilStep = 0f;
            Changed?.Invoke();
        }

        private void ApplyInput(Func<bool> apply)
        {
            if (!isActiveAndEnabled || publishingStep || State == null || !apply())
                return;

            if (State.Phase == BattlePhase.Resolving)
                PlayStep();
            else
                Changed?.Invoke();
        }

        private void PlayStep()
        {
            if (!State.TryAdvanceResolution(out var step))
                return;

            secondsUntilStep = GetDisplayTime(step.Kind);
            publishingStep = true;
            try
            {
                Changed?.Invoke();
                StepPlayed?.Invoke(step);
            }
            finally
            {
                publishingStep = false;
            }
        }

        private void EnsureState()
        {
            if (State == null)
                State = new BattleState(configuration);
        }

        private static float GetDisplayTime(BattleStepKind kind)
        {
            switch (kind)
            {
                case BattleStepKind.Action: return 0.16f;
                case BattleStepKind.MergeSkill: return 0.40f;
                case BattleStepKind.TowerAttack: return 0.20f;
                case BattleStepKind.EnemyAdvance: return 0.32f;
                case BattleStepKind.Breach: return 0.36f;
                case BattleStepKind.Reinforcements: return 0.25f;
                default: return 0f;
            }
        }
    }
}
