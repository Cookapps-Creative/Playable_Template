using UnityEngine;
using UnityEngine.UI;

namespace Core.UI
{
    /// <summary>
    /// UI 요소 뒤에 깔리는 아우터 글로우 v2 (텍스처 에셋 0장).
    ///
    /// 대상의 실제 크기·모서리 둥글기에 맞춘 형태를 거리 계산(SDF)으로 즉석 생성.
    /// 글로우는 시작 지점(스트로크 바깥)에서 멀어질수록 알파가 연속으로 감쇠한다.
    /// 가산(리니어 닷지) 옵션은 어두운 배경에서 발광하듯 보이게 한다.
    ///
    /// UIRoundedStroke와 같이 쓸 때 컴포넌트 순서는 UIGlowHalo -> UIRoundedStroke.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public class UIGlowHalo : MonoBehaviour
    {
    	[Tooltip("글로우 색 (win: #ffa100 / lose: #642eff)")]
    	public Color glowColor = new Color(1f, 0xa1 / 255f, 0x00 / 255f, 1f);
    	[Tooltip("글로우가 퍼지는 거리 (px) - 멀어질수록 알파 감쇠")]
    	public float spread = 55f;
    	[Tooltip("시작 지점 알파 (거리 0에서의 세기)")]
    	[Range(0f, 1f)] public float alpha = 0.9f;
    	[Tooltip("감쇠 곡선 지수 (클수록 안쪽에 몰림)")]
    	public float falloff = 1.8f;
    	[Tooltip("버튼 이미지의 모서리 둥글기 (px). 알약형이면 높이의 절반")]
    	public float cornerRadius = 110f;
    	[Tooltip("글로우가 시작되는 바깥 오프셋 (px) - 스트로크 두께만큼 주면 스트로크 밖에서 시작")]
    	public float startOutset = 12f;
    	[Tooltip("켜진 뒤 글로우가 나타나기까지 대기 시간(초) - 버튼 등장 연출에 맞출 때 사용")]
    	public float startDelay = 0f;

    	[Header("맥동")]
    	public bool pulse = true;
    	public float pulseSpeed = 2.5f;
    	[Range(0f, 1f)] public float pulseMin = 0.6f;

    	[Header("가산 혼합 (리니어 닷지)")]
    	[Tooltip("켜면 포토샵 리니어 닷지처럼 발광 - 어두운 배경 전용 (흰 배경에선 안 보임)")]
    	public bool additive = false;
    	[Tooltip("Playable/UIAdditive 셰이더 - 빌드 포함을 위해 반드시 연결")]
    	public Shader additiveShader;

    	private RectTransform rect;
    	private RectTransform holder;
    	private Image glowImage;
    	private Texture2D tex;
    	private Sprite sprite;
    	private Material additiveMat;

    	// 라운드 사각형까지의 부호 거리 (안쪽 음수, 바깥 양수. 버튼 픽셀 단위)
    	private static float RoundRectDistance(Vector2 p, Vector2 half, float radius)
    	{
    		Vector2 b = half - new Vector2(radius, radius);
    		Vector2 q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - b;
    		Vector2 qc = new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f));
    		return qc.magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - radius;
    	}

    	private float delayClock;

    	private void OnEnable()
    	{
    		rect = (RectTransform)transform;
    		delayClock = 0f;
    		if (startDelay <= 0f)
    			Build();
    	}

    	private void Build()
    	{
    		float bw = rect.rect.width, bh = rect.rect.height;
    		float r = Mathf.Min(cornerRadius, Mathf.Min(bw, bh) * 0.5f);
    		// 글로우 시작 모양 = 버튼 + startOutset, 거기서 spread만큼 감쇠
    		float innerW = bw + startOutset * 2f, innerH = bh + startOutset * 2f;
    		float outW = innerW + spread * 2f, outH = innerH + spread * 2f;

    		const float res = 0.5f; // 절반 해상도 (그라데이션이라 충분)
    		int tw = Mathf.Max(8, Mathf.RoundToInt(outW * res));
    		int th = Mathf.Max(8, Mathf.RoundToInt(outH * res));
    		tex = new Texture2D(tw, th, TextureFormat.RGBA32, false);
    		tex.hideFlags = HideFlags.DontSave;
    		var innerHalf = new Vector2(innerW * 0.5f, innerH * 0.5f);
    		float shapeR = r + startOutset;
    		for (int y = 0; y < th; y++)
    			for (int x = 0; x < tw; x++)
    			{
    				var p = new Vector2((x + 0.5f) / res - outW * 0.5f, (y + 0.5f) / res - outH * 0.5f);
    				float d = RoundRectDistance(p, innerHalf, shapeR);
    				// 안쪽은 꽉 채움(버튼·스트로크에 가려짐), 바깥은 거리 비례 감쇠
    				float a = d <= 0f ? 1f : Mathf.Pow(Mathf.Clamp01(1f - d / spread), falloff);
    				tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
    			}
    		tex.Apply();
    		sprite = Sprite.Create(tex, new Rect(0, 0, tw, th), new Vector2(0.5f, 0.5f));
    		sprite.hideFlags = HideFlags.DontSave;

    		if (additive && additiveShader != null)
    		{
    			additiveMat = new Material(additiveShader);
    			additiveMat.hideFlags = HideFlags.DontSave;
    		}

    		var go = new GameObject("GlowHalo", typeof(RectTransform));
    		go.transform.SetParent(rect.parent, false);
    		go.transform.SetSiblingIndex(rect.GetSiblingIndex()); // 자기 바로 뒤
    		holder = (RectTransform)go.transform;
    		glowImage = go.AddComponent<Image>();
    		glowImage.sprite = sprite;
    		glowImage.raycastTarget = false;
    		glowImage.color = new Color(glowColor.r, glowColor.g, glowColor.b, alpha);
    		if (additiveMat != null)
    			glowImage.material = additiveMat;
    		holder.anchorMin = rect.anchorMin;
    		holder.anchorMax = rect.anchorMax;
    		holder.pivot = rect.pivot;
    		holder.sizeDelta = new Vector2(outW, outH);
    		Sync();
    	}

    	private void OnDisable()
    	{
    		if (holder != null) Destroy(holder.gameObject);
    		if (sprite != null) Destroy(sprite);
    		if (tex != null) Destroy(tex);
    		if (additiveMat != null) Destroy(additiveMat);
    		holder = null; sprite = null; tex = null; additiveMat = null; glowImage = null;
    	}

    	private void Sync()
    	{
    		holder.position = rect.position;
    		holder.localScale = rect.localScale;
    		holder.rotation = rect.rotation;
    	}

    	private void LateUpdate()
    	{
    		// 시작 지연: 시간이 되면 그때 생성 (게임 정지 중에도 진행되도록 unscaled)
    		if (holder == null)
    		{
    			if (startDelay > 0f)
    			{
    				delayClock += Time.unscaledDeltaTime;
    				if (delayClock >= startDelay)
    					Build();
    			}
    			return;
    		}
    		Sync();

    		if (pulse && glowImage != null)
    		{
    			float k = Mathf.Lerp(pulseMin, 1f,
    				0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * pulseSpeed * Mathf.PI));
    			glowImage.color = new Color(glowColor.r, glowColor.g, glowColor.b, alpha * k);
    		}
    	}
    }
}
