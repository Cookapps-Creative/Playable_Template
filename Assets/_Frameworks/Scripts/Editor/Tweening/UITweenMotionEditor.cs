using UnityEditor;
using UnityEngine;
using Core.Tweening;

namespace Utils
{
    /// <summary>
    /// UITweenMotion 인스펙터. 프리셋에 따라 의미 없는 항목은 감추고, 씬을 실행하지 않고도
    /// 미리보기 버튼으로 결과를 바로 확인할 수 있게 한다.
    /// </summary>
    [CustomEditor(typeof(UITweenMotion))]
    public class UITweenMotionEditor : Editor
    {
        private SerializedProperty _preset;
        private SerializedProperty _trigger;
        private SerializedProperty _duration;
        private SerializedProperty _delay;
        private SerializedProperty _loop;
        private SerializedProperty _unscaledTime;
        private SerializedProperty _intensity;
        private SerializedProperty _direction;
        private SerializedProperty _customEase;
        private SerializedProperty _ease;

        private void OnEnable()
        {
            _preset = serializedObject.FindProperty("_preset");
            _trigger = serializedObject.FindProperty("_trigger");
            _duration = serializedObject.FindProperty("_duration");
            _delay = serializedObject.FindProperty("_delay");
            _loop = serializedObject.FindProperty("_loop");
            _unscaledTime = serializedObject.FindProperty("_unscaledTime");
            _intensity = serializedObject.FindProperty("_intensity");
            _direction = serializedObject.FindProperty("_direction");
            _customEase = serializedObject.FindProperty("_customEase");
            _ease = serializedObject.FindProperty("_ease");
        }

        private void OnDisable()
        {
            // 인스펙터를 벗어날 때 미리보기가 남아 원본 상태가 어긋나지 않도록 정리한다.
            if (TweenPreviewDriver.IsPreviewing(target))
                TweenPreviewDriver.Stop();
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            EditorGUI.BeginChangeCheck();
            EditorGUILayout.PropertyField(_preset, new GUIContent("프리셋"));
            if (EditorGUI.EndChangeCheck())
            {
                // 프리셋마다 어울리는 길이가 달라서, 바꾼 직후 값을 손대지 않아도 그럴듯하게 재생되게 한다.
                var selected = (UITweenPreset)_preset.enumValueIndex;
                _duration.floatValue = selected.DefaultDuration();
                _loop.boolValue = selected.IsAttention();
            }

            var preset = (UITweenPreset)_preset.enumValueIndex;
            EditorGUILayout.LabelField(Describe(preset), EditorStyles.miniLabel);
            EditorGUILayout.PropertyField(_trigger, new GUIContent("재생 시점"));

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("타이밍", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(_duration, new GUIContent("재생 시간"));
            EditorGUILayout.PropertyField(_delay,
                new GUIContent(_loop.boolValue ? "반복 사이 간격" : "시작 지연"));
            EditorGUILayout.PropertyField(_loop, new GUIContent("무한 반복"));
            EditorGUILayout.PropertyField(_unscaledTime, new GUIContent("타임스케일 무시"));

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("연출", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(_intensity, new GUIContent("강도"));
            if (preset.UsesDirection())
                EditorGUILayout.PropertyField(_direction, new GUIContent("방향"));

            EditorGUILayout.PropertyField(_customEase, new GUIContent("Ease 직접 지정"));
            if (_customEase.boolValue)
                EditorGUILayout.PropertyField(_ease, new GUIContent("Ease"));

            serializedObject.ApplyModifiedProperties();

            EditorGUILayout.Space();
            DrawPreviewButton((UITweenMotion)target);
        }

        private static void DrawPreviewButton(UITweenMotion motion)
        {
            if (Application.isPlaying)
            {
                if (GUILayout.Button("▶ 재생", GUILayout.Height(24f)))
                    motion.Play();
                return;
            }

            if (TweenPreviewDriver.IsPreviewing(motion))
            {
                if (GUILayout.Button("■ 미리보기 정지", GUILayout.Height(24f)))
                    TweenPreviewDriver.Stop();
                return;
            }

            if (!GUILayout.Button("▶ 미리보기", GUILayout.Height(24f))) return;

            StartPreview(motion);
        }

        private static void StartPreview(UITweenMotion motion)
        {
            // 이전 미리보기를 먼저 되돌려야 원본 상태를 정확히 다시 읽을 수 있다.
            TweenPreviewDriver.Stop();
            motion.RecaptureBase();

            TweenPreviewDriver.Begin(motion, () =>
            {
                motion.Stop();
                motion.RestoreBase();
            });

            motion.Play();
        }

        private static string Describe(UITweenPreset preset)
        {
            string category = preset.IsEntrance() ? "등장"
                : preset.IsExit() ? "퇴장"
                : "강조 (무한 반복 권장)";

            if (preset.UsesDirection())
                category += " · 방향 사용";
            if (preset.UsesAlpha())
                category += " · CanvasGroup 알파 사용";

            return category;
        }
    }
}
