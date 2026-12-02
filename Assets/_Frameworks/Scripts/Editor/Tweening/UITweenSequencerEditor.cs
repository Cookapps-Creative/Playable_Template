using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Core.Tweening;

namespace Utils
{
    /// <summary>
    /// UITweenSequencer 인스펙터. 설정한 순서/간격이 실제로 몇 초에 재생되는지 표로 보여주고,
    /// 씬을 실행하지 않고도 연출 전체를 미리보기로 확인할 수 있게 한다.
    /// </summary>
    [CustomEditor(typeof(UITweenSequencer))]
    public class UITweenSequencerEditor : Editor
    {
        private void OnDisable()
        {
            if (TweenPreviewDriver.IsPreviewing(target))
                TweenPreviewDriver.Stop();
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            DrawPropertiesExcluding(serializedObject, "m_Script");
            serializedObject.ApplyModifiedProperties();

            var sequencer = (UITweenSequencer)target;
            List<UITweenSequencer.PlannedStep> plan = sequencer.BuildPlan();

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("재생 타임라인", EditorStyles.boldLabel);

            if (plan.Count == 0)
            {
                EditorGUILayout.HelpBox("재생할 스텝이 없습니다. Steps 에 UITweenMotion 을 등록하세요.",
                    MessageType.Info);
            }
            else
            {
                for (int i = 0; i < plan.Count; i++)
                {
                    UITweenSequencer.PlannedStep planned = plan[i];
                    UITweenMotion motion = planned.Motion;
                    string length = motion.IsLoop ? "반복" : $"{motion.SequenceDuration:0.00}s";

                    EditorGUILayout.LabelField($"{planned.StartTime:0.00}s",
                        $"{motion.name} · {motion.Preset} ({length})");
                }
            }

            EditorGUILayout.Space();
            DrawPreviewButton(sequencer, plan);
        }

        private static void DrawPreviewButton(UITweenSequencer sequencer,
            List<UITweenSequencer.PlannedStep> plan)
        {
            if (Application.isPlaying)
            {
                if (GUILayout.Button("▶ 재생", GUILayout.Height(24f)))
                    sequencer.Play();
                return;
            }

            if (TweenPreviewDriver.IsPreviewing(sequencer))
            {
                if (GUILayout.Button("■ 미리보기 정지", GUILayout.Height(24f)))
                    TweenPreviewDriver.Stop();
                return;
            }

            using (new EditorGUI.DisabledScope(plan.Count == 0))
            {
                if (!GUILayout.Button("▶ 전체 미리보기", GUILayout.Height(24f))) return;
            }

            StartPreview(sequencer, plan);
        }

        private static void StartPreview(UITweenSequencer sequencer,
            List<UITweenSequencer.PlannedStep> plan)
        {
            TweenPreviewDriver.Stop();

            var motions = new List<UITweenMotion>(plan.Count);
            for (int i = 0; i < plan.Count; i++)
            {
                plan[i].Motion.RecaptureBase();
                motions.Add(plan[i].Motion);
            }

            TweenPreviewDriver.Begin(sequencer, () =>
            {
                sequencer.Stop();
                for (int i = 0; i < motions.Count; i++)
                    motions[i].RestoreBase();
            });

            sequencer.Play();
        }
    }
}
