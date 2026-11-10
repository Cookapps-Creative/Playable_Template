using Core;
using UnityEngine;
using UnityEngine.UI;
using Utils;

namespace Playworks
{
    /// <summary>
    /// 설치 유도 버튼, 붙이기만 하면 클릭 시 PlayworksManager.InstallFullGame을 호출
    /// 씬, 게임 코드에 묶이지 않아 어느 씬의 버튼에서도 동작함.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class CTAButton : MonoBehaviour
    {
        private void Awake()
        {
            GetComponent<Button>().onClick.AddListener(OnClick);
        }

        private void OnClick()
        {
            Log.Info($"[CTAButton::OnClick] Object Name: {gameObject.name}");

            Singletons.Get<PlayworksManager>().InstallFullGame();
        }
    }
}
