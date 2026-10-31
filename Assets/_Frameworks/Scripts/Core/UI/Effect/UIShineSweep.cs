using UnityEngine;
using UnityEngine.UI;

namespace Core.UI
{
    /// <summary>
    /// 버튼 안에서만 지나가는 사선 빛줄기 반짝임 (코드 생성 - 텍스처 에셋 0장).
    ///
    /// 버튼 rect 를 꽉 채우는 자식 RawImage 한 장을 깔고, 기울기를 구워 넣은
    /// 그라데이션 띠 텍스처의 uvRect 를 밀어 빛줄기를 이동시킨다.
    /// 쿼드가 버튼 rect 를 절대 벗어나지 않으므로 마스크(스텐실)가 필요 없다.
    /// Luna(Playworks) 빌드가 UGUI 스텐실 Mask 클리핑을 제대로 렌더하지 못해
    /// 빛줄기가 버튼 밖 투명 배경까지 번지던 문제 때문에 이 방식으로 바뀌었다.
    /// PLAY NOW / try again 같은 CTA 버튼용.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Image))]
    public class UIShineSweep : MonoBehaviour
    {
    	[Tooltip("빛줄기가 지나가는 주기 (초)")]
    	public float interval = 2.2f;
    	[Tooltip("한 번 지나가는 데 걸리는 시간 (초)")]
    	public float sweepTime = 0.45f;
    	[Tooltip("빛줄기 기울기 (도)")]
    	public float angle = -20f;
    	[Tooltip("빛줄기 폭 (버튼 너비 비율)")]
    	[Range(0.05f, 1f)] public float widthRatio = 0.25f;
    	[Tooltip("빛줄기 색")]
    	public Color shineColor = new Color(1f, 1f, 1f, 0.55f);
    	[Tooltip("게임이 멈춰 있어도(timeScale 0) 재생")]
    	public bool useUnscaledTime = true;

    	// 띠 텍스처 해상도 (부드러운 그라데이션이라 저해상도로 충분)
    	private const int TexW = 96;
    	private const int TexH = 48;
    	// SIMPLIFIED: 버튼 스프라이트의 둥근 모서리(가로 약 15%)를 픽셀 단위로 마스킹하는 대신,
    	// 띠가 좌우 끝 구간에 있을 때 알파를 죽여 모서리 밖으로 새는 걸 막는다.
    	// 모서리가 더 둥근 버튼에 쓰면 이 값을 키울 것.
    	private const float EdgeSafe = 0.34f;

    	private RectTransform rect;
    	private RawImage shine;
    	private Texture2D bandTex;
    	private float clock;

    	private void OnEnable()
    	{
    		rect = (RectTransform)transform;

    		var go = new GameObject("Shine", typeof(RectTransform));
    		go.transform.SetParent(transform, false);
    		var shineRect = (RectTransform)go.transform;
    		shineRect.anchorMin = Vector2.zero;
    		shineRect.anchorMax = Vector2.one;
    		shineRect.offsetMin = Vector2.zero;
    		shineRect.offsetMax = Vector2.zero;

    		bandTex = BuildBandTexture();
    		shine = go.AddComponent<RawImage>();
    		shine.texture = bandTex;
    		shine.raycastTarget = false;
    		shine.enabled = false;

    		clock = interval * 0.5f; // 첫 반짝임은 반 주기 뒤에
    	}

    	private void OnDisable()
    	{
    		if (shine != null) Destroy(shine.gameObject);
    		if (bandTex != null) Destroy(bandTex);
    		shine = null; bandTex = null;
    	}

    	// 가로로 투명->흰->투명 그라데이션 띠. 기울기와 위아래 페이드를 텍스처에 구워 넣는다.
    	private Texture2D BuildBandTexture()
    	{
    		float aspect = rect.rect.height / Mathf.Max(1f, rect.rect.width);
    		float tan = Mathf.Tan(angle * Mathf.Deg2Rad);
    		float halfBand = Mathf.Max(0.02f, widthRatio * 0.5f);

    		var tex = new Texture2D(TexW, TexH, TextureFormat.RGBA32, false);
    		tex.hideFlags = HideFlags.DontSave;
    		tex.wrapMode = TextureWrapMode.Clamp; // uvRect 가 밖으로 나가면 투명한 가장자리를 물어옴
    		for (int y = 0; y < TexH; y++)
    		{
    			float v = (y + 0.5f) / TexH;
    			float center = 0.5f - tan * (v - 0.5f) * aspect;          // 기울기
    			float vFade = Mathf.Sin(v * Mathf.PI);     // 위아래 부드럽게 (둥근 모서리 밖으로 안 새게)
    			for (int x = 0; x < TexW; x++)
    			{
    				float u = (x + 0.5f) / TexW;
    				float d = Mathf.Abs(u - center) / halfBand;
    				float a = d >= 1f ? 0f : Mathf.Pow(Mathf.Cos(d * Mathf.PI * 0.5f), 1.5f);
    				// 좌우 끝 열은 반드시 투명 (Clamp 로 물어올 때 번지지 않게)
    				a *= Mathf.Clamp01(Mathf.Min(u, 1f - u) / 0.04f);
    				tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * vFade));
    			}
    		}
    		tex.Apply();
    		return tex;
    	}

    	private void Update()
    	{
    		if (shine == null) return;

    		clock += useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;

    		if (clock < interval)
    		{
    			shine.enabled = false;
    			return;
    		}

    		float t = (clock - interval) / Mathf.Max(0.01f, sweepTime);
    		if (t >= 1f)
    		{
    			shine.enabled = false;
    			clock = 0f;
    			return;
    		}

    		// 띠 중심을 버튼 좌->우로 (uvRect 를 반대로 밀면 텍스처가 오른쪽으로 흐른다)
    		float center = Mathf.Lerp(-0.15f, 1.15f, t);
    		shine.uvRect = new Rect(0.5f - center, 0f, 1f, 1f);

    		float e = Mathf.Clamp01((0.5f - Mathf.Abs(center - 0.5f)) / EdgeSafe);
    		e = e * e * (3f - 2f * e); // smoothstep
    		shine.color = new Color(shineColor.r, shineColor.g, shineColor.b, shineColor.a * e);
    		shine.enabled = true;
    	}
    }
}
