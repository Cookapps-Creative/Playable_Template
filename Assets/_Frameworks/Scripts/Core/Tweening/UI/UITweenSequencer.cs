using System;
using System.Collections.Generic;
using UnityEngine;

namespace Core.Tweening
{
    /// <summary>
    /// 여러 <see cref="UITweenMotion"/> 의 재생 순서와 간격을 인스펙터에서 지정하는 컴포넌트.
    /// 보통 팝업 루트에 하나만 붙인다.
    /// <para>
    /// 시작 시각은 절대 시간이 아니라 앞 스텝 기준의 상대 간격으로 계산한다.
    /// 중간 요소의 길이를 바꿔도 뒤 스텝이 자동으로 밀리기 때문이다.
    /// </para>
    /// </summary>
    [AddComponentMenu("Playable Ads/UI Tween Sequencer")]
    public class UITweenSequencer : MonoBehaviour
    {
        public enum TriggerMode
        {
            OnEnable,   // GameObject 가 켜질 때
            OnUIShow,   // BaseUI.ShowUI() 가 호출될 때
            Manual,     // 코드가 재생
        }

        public enum StartMode
        {
            AfterPrevious,  // 앞 스텝이 끝난 뒤 시작
            WithPrevious,   // 앞 스텝과 동시에 시작
        }

        [Serializable]
        public class Step
        {
            public UITweenMotion Target;
            public StartMode Start = StartMode.AfterPrevious;

            [Tooltip("시작 시각 보정 (초). 음수를 넣으면 앞 스텝과 겹쳐 재생된다.")]
            public float Offset;
        }

        public struct PlannedStep
        {
            public float StartTime;
            public UITweenMotion Motion;
        }

        [SerializeField] private TriggerMode _trigger = TriggerMode.OnEnable;

        [Tooltip("0보다 크면 모든 스텝을 이 간격으로 차례차례 시작시킨다 (앞 스텝의 시작 기준). " +
                 "이 값이 켜져 있으면 각 스텝의 Start/Offset 설정은 무시된다.")]
        [SerializeField] private float _autoStagger;

        [SerializeField] private bool _loop;
        [SerializeField] private bool _unscaledTime = true;
        [SerializeField] private List<Step> _steps = new List<Step>();

        private TweenSequence _current;

        public TriggerMode Trigger => _trigger;

        private void OnEnable()
        {
            if (_trigger != TriggerMode.OnEnable) return;

            Play();
        }

        private void OnDisable()
        {
            Stop();
        }

        /// <summary>전체 연출을 처음부터 재생한다.</summary>
        public TweenSequence Play()
        {
            Stop();

            // 자기 차례가 오기 전까지 드러나지 않도록 모든 대상의 시작 상태를 먼저 적용한다.
            for (int i = 0; i < _steps.Count; i++)
            {
                if (_steps[i]?.Target == null) continue;
                _steps[i].Target.PrepareForSequence();
            }

            var plan = BuildPlan();
            var sequence = new TweenSequence();
            float cursor = 0f;
            float endTime = 0f;

            for (int i = 0; i < plan.Count; i++)
            {
                PlannedStep planned = plan[i];

                if (planned.StartTime > cursor)
                {
                    sequence.AppendInterval(planned.StartTime - cursor);
                    cursor = planned.StartTime;
                }

                UITweenMotion motion = planned.Motion;
                sequence.AppendCallback(() => motion.Play());

                float end = planned.StartTime + motion.SequenceDuration;
                if (end > endTime) endTime = end;
            }

            // 마지막 모션이 끝날 때까지 시퀀스를 유지해야 OnComplete/반복 시점이 맞는다.
            if (endTime > cursor)
                sequence.AppendInterval(endTime - cursor);

            sequence.SetLoop(_loop).SetUnscaledTime(_unscaledTime);

            _current = sequence;
            return sequence.Play();
        }

        /// <summary>진행 중인 연출을 중단한다.</summary>
        public void Stop()
        {
            if (_current != null)
            {
                _current.Kill();
                _current = null;
            }

            for (int i = 0; i < _steps.Count; i++)
            {
                Step step = _steps[i];
                if (step == null || step.Target == null) continue;

                step.Target.Stop();
            }
        }

        /// <summary>각 스텝의 시작 시각을 계산한다. 인스펙터의 타임라인 표시에도 사용된다.</summary>
        public List<PlannedStep> BuildPlan()
        {
            var plan = new List<PlannedStep>(_steps.Count);
            float previousStart = 0f;
            float previousEnd = 0f;
            int index = 0;

            for (int i = 0; i < _steps.Count; i++)
            {
                Step step = _steps[i];
                if (step?.Target == null) continue;

                float start = _autoStagger > 0f
                    ? index * _autoStagger
                    : (step.Start == StartMode.WithPrevious ? previousStart : previousEnd) + step.Offset;

                if (start < 0f) start = 0f;

                plan.Add(new PlannedStep { StartTime = start, Motion = step.Target });

                previousStart = start;
                previousEnd = start + step.Target.SequenceDuration;
                index++;
            }

            plan.Sort((a, b) => a.StartTime.CompareTo(b.StartTime));
            return plan;
        }

    #if UNITY_EDITOR
        private void OnValidate()
        {
            if (Application.isPlaying) return;

            // 시퀀서가 순서를 통제하므로, 등록된 모션이 스스로 재생되면 순서가 무너진다.
            for (int i = 0; i < _steps.Count; i++)
            {
                UITweenMotion target = _steps[i]?.Target;
                if (target == null || target.Trigger == UITweenMotion.TriggerMode.Manual) continue;

                target.ForceManualTrigger();
                UnityEditor.EditorUtility.SetDirty(target);
            }
        }
    #endif
    }
}
