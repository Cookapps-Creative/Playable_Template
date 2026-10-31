using UnityEngine;
using UnityEngine.UI;
using Utils;

namespace InGame
{
    public class CTAButton : MonoBehaviour
    {
        private void Awake()
        {
            GetComponent<Button>().onClick.AddListener(OnClick);
        }

        private void OnClick()
        {
            Log.Info($"[CTAButton::OnClick] Object Name: {gameObject.name}");

    #if UNITY_LUNA
            Luna.Unity.Playable.InstallFullGame();
    #endif
        }
    }
}
