using System.Collections.Generic;
using TMPro;
using UnityEngine;
using Core.Pool;
using Core.Tweening;

namespace InGame
{
    /// <summary>
    /// 데미지 숫자 팝업. 풀에서 꺼내 'ShowDamageText'로 호출하면
    /// 지정 위치 위쪽으로 부상 + 페이드 연출 후 자동으로 풀 반환
    /// </summary>
    public class DamageText : PooledObject
    {
        [Header("Texts")]
        [SerializeField] private TMP_Text _mainText;
        [SerializeField] private TMP_Text _shadowText;

        [Header("Colors")]
        [SerializeField] private Color _enemyDamageColor = Color.yellow;
        [SerializeField] private Color _playerDamageColor = new Color(1f, 0.3f, 0.3f, 1f);

        [Header("Animations(Tweening)")] [SerializeField]
        private Vector3 _worldOffset = new Vector3(0f, 2f, 0f);
        [Tooltip("스폰 위치 랜덤 분산 (x, y). 각 축마다 +- range 범위의 균등 난수 오프셋.")]
        [SerializeField] private Vector2 _randomOffsetRange = new Vector2(0.5f, 0.3f);
        [SerializeField] private float _floatUpDistance = 1.5f;
        [SerializeField] private float _duration = 0.8f;

        private readonly List<Tween> _activeTweens = new List<Tween>();

        #region LifeCycle

        public override void OnGet()
        {
            base.OnGet();

            KillActiveTweens();
            ResetAlpha(_mainText);
            ResetAlpha(_shadowText);
        }

        public override void ReturnSelf()
        {
            KillActiveTweens();
            base.ReturnSelf();
        }

        #endregion

        #region API

        public void ShowDamageText(Transform targetTransform, float damageAmount, bool isEnemy = false)
        {
            if (targetTransform == null)
            {
                ReturnSelf();
                return;
            }

            string textString = damageAmount.ToString();
            if (_mainText != null) _mainText.text = textString;
            if (_shadowText != null) _shadowText.text = textString;

            ApplyMainColor(isEnemy ? _enemyDamageColor : _playerDamageColor);

            Vector3 randomOffset = new Vector3(
                Random.Range(-_randomOffsetRange.x, _randomOffsetRange.x),
                Random.Range(-_randomOffsetRange.y, _randomOffsetRange.y),
                -3f);
            transform.position = targetTransform.position + _worldOffset + randomOffset;
            PlayTweens();
        }

        #endregion

        #region Internal

        private void ApplyMainColor(Color color)
        {
            color.a = 1f;
            if (_mainText != null) _mainText.color = color;
        }

        private static void ResetAlpha(TMP_Text text)
        {
            if (text == null) return;
            var c = text.color;
            c.a = 1f;
            text.color = c;
        }

        /// <summary>위로 올라가면서 투명해지는 트윈 실행. 마지막 Fade 완료 시 풀 반환.</summary>
        private void PlayTweens()
        {
            KillActiveTweens();

            float endY = transform.position.y + _floatUpDistance;
            _activeTweens.Add(transform.DOMoveY(endY, _duration).SetEase(Ease.OutQuad));

            Tween lastFade = null;
            if (_mainText != null)
            {
                lastFade = _mainText.DOFade(0f, _duration).SetEase(Ease.InQuad);
                _activeTweens.Add(lastFade);
            }
            if (_shadowText != null)
            {
                lastFade = _shadowText.DOFade(0f, _duration).SetEase(Ease.InQuad);
                _activeTweens.Add(lastFade);
            }

            lastFade?.OnComplete(ReturnSelf);
        }

        private void KillActiveTweens()
        {
            for (int i = 0; i < _activeTweens.Count; i++)
                _activeTweens[i]?.Kill();
            _activeTweens.Clear();
        }

        #endregion
    }
}
