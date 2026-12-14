using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class UIDiamondPulseEffect : MonoBehaviour
{
    [Header("Fixed Diamonds")]
    [SerializeField]
    private Image m_outerDiamondImage;

    [SerializeField]
    private Image m_innerDiamondImage;


    [Header("Pulse Clone")]
    [SerializeField]
    private RectTransform m_pulseContainer;

    [SerializeField]
    private Image m_pulsePrefab;


    [Header("Heartbeat")]
    [SerializeField, Min(0.01f)]
    private float m_beatInterval = 0.8f;

    [SerializeField, Min(0.01f)]
    private float m_beatDuration = 0.28f;

    [SerializeField, Min(0f)]
    private float m_outerBeatDelay = 0.06f;

    [SerializeField, Min(0f)]
    private float m_innerBeatStrength = 0.12f;

    [SerializeField, Min(0f)]
    private float m_outerBeatStrength = 0.08f;


    [Header("Common Pulse Settings")]
    [SerializeField, Min(0f)]
    private float m_pulseScaleSpeed = 0.8f;

    [SerializeField, Min(1f)]
    private float m_pulseFadePower = 2f;


    [Header("Outer Pulse Settings")]
    [SerializeField, Min(0.01f)]
    private float m_pulseLifetime = 1.0f;

    [SerializeField, Min(0f)]
    private float m_pulseStartScale = 1.0f;

    [SerializeField, Range(0, 255)]
    private int m_pulseStartAlpha = 100;


    [Header("Inner Pulse Settings")]
    [SerializeField]
    private bool m_useInnerPulse = true;

    [SerializeField, Min(0.01f)]
    private float m_innerPulseLifetime = 0.8f;

    [SerializeField, Min(0f)]
    private float m_innerPulseStartScale = 0.7f;

    [SerializeField, Range(0, 255)]
    private int m_innerPulseStartAlpha = 150;


    // Runtime
    private Vector3 m_innerBaseScale;
    private Vector3 m_outerBaseScale;

    private Coroutine m_effectCoroutine;

    private bool m_isPlaying;


    // ==========================================
    // Pulse Data
    // ==========================================

    private class PulseData
    {
        public Image Image;

        public float Elapsed;
        public float LifeTime;

        public float StartScale;
        public float StartAlpha;
    }

    private readonly List<PulseData> m_pulses = new();


    // ==========================================
    // Start Effect
    // ==========================================

    public void StartEffect()
    {
        if (m_isPlaying || !isActiveAndEnabled)
            return;

        if (m_innerDiamondImage == null ||
            m_outerDiamondImage == null ||
            m_pulseContainer == null ||
            m_pulsePrefab == null)
        {
            Debug.LogError(
                "Diamond Effect reference is missing.", this);

            return;
        }

        m_isPlaying = true;

        InitializeVisual();

        m_effectCoroutine = StartCoroutine(EffectLoop());
    }


    // ==========================================
    // Initialize
    // ==========================================

    private void InitializeVisual()
    {
        // Inspector에서 설정한 기존 Scale 저장
        m_innerBaseScale =
            m_innerDiamondImage.rectTransform.localScale;

        m_outerBaseScale =
            m_outerDiamondImage.rectTransform.localScale;

        // 기존 RGB 색상 유지
        SetAlpha(m_innerDiamondImage, 150f / 255f);
        SetAlpha(m_outerDiamondImage, 100f / 255f);
    }


    // ==========================================
    // Effect Loop
    // ==========================================

    private IEnumerator EffectLoop()
    {
        while (true)
        {
            float interval = Mathf.Max(
                0.01f, m_beatInterval);

            float elapsed = 0f;

            bool secondPulseSpawned = false;

            // 박동 시작과 동시에 첫 번째 잔상 생성
            SpawnPulse();

            while (elapsed < interval)
            {
                // 마름모 박동 처리
                UpdateHeartbeat(elapsed, interval);

                // 박동 주기의 중간에 두 번째 잔상 생성
                // 이 시점에는 중앙 마름모가 움직이지 않음
                if (!secondPulseSpawned &&
                    elapsed >= interval * 0.5f)
                {
                    SpawnPulse();

                    secondPulseSpawned = true;
                }

                // 생성된 모든 잔상 갱신
                UpdatePulses(Time.unscaledDeltaTime);

                elapsed += Time.unscaledDeltaTime;

                yield return null;
            }

            // 낮은 프레임률에서도 두 번째 잔상 생성 보장
            if (!secondPulseSpawned)
            {
                SpawnPulse();
            }

            // 다음 박동 전 기본 Scale 복원
            ResetDiamondScale();
        }
    }


    // ==========================================
    // Heartbeat
    // ==========================================

    private void UpdateHeartbeat(
        float elapsed,
        float interval)
    {
        float halfInterval = interval * 0.5f;

        // 두 번째 잔상 생성 전에 박동 종료
        float duration = Mathf.Clamp(
            m_beatDuration,
            0.001f,
            halfInterval
        );

        // 바깥쪽 마름모의 반응 지연
        float outerDelay = Mathf.Clamp(
            m_outerBeatDelay,
            0f,
            halfInterval - duration
        );

        float innerBeat = CalculateBeat(
            elapsed,
            duration
        );

        float outerBeat = CalculateBeat(
            elapsed - outerDelay,
            duration
        );

        // 박동 강도에 따라 Scale 증가량 계산
        float innerMultiplier =
            1f + innerBeat * Mathf.Max(0f, m_innerBeatStrength);

        float outerMultiplier =
            1f + outerBeat * Mathf.Max(0f, m_outerBeatStrength);

        m_innerDiamondImage.rectTransform.localScale =
            m_innerBaseScale * innerMultiplier;

        m_outerDiamondImage.rectTransform.localScale =
            m_outerBaseScale * outerMultiplier;
    }

    private float CalculateBeat(
        float elapsed,
        float duration)
    {
        if (elapsed <= 0f || elapsed >= duration)
            return 0f;

        float t = elapsed / duration;

        // 0 -> 1 -> 0
        // 확대 후 기존 크기로 복귀
        return Mathf.Sin(t * Mathf.PI);
    }

    private void ResetDiamondScale()
    {
        if (m_innerDiamondImage != null)
        {
            m_innerDiamondImage.rectTransform.localScale =
                m_innerBaseScale;
        }

        if (m_outerDiamondImage != null)
        {
            m_outerDiamondImage.rectTransform.localScale =
                m_outerBaseScale;
        }
    }


    // ==========================================
    // Spawn Pulse
    // ==========================================

    private void SpawnPulse()
    {
        // 바깥쪽 마름모 잔상
        CreatePulse(
            m_pulseStartScale,
            m_pulseLifetime,
            m_pulseStartAlpha
        );

        // 안쪽 마름모 잔상
        if (m_useInnerPulse)
        {
            CreatePulse(
                m_innerPulseStartScale,
                m_innerPulseLifetime,
                m_innerPulseStartAlpha
            );
        }
    }

    private void CreatePulse(
        float startScale,
        float lifeTime,
        int startAlpha)
    {
        var image = Instantiate(
            m_pulsePrefab,
            m_pulseContainer
        );

        var rect = image.rectTransform;

        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);

        rect.anchoredPosition3D = Vector3.zero;

        rect.localScale =
            Vector3.one * startScale;

        image.raycastTarget = false;

        float alpha = Mathf.Clamp01(
            startAlpha / 255f
        );

        SetAlpha(image, alpha);

        image.gameObject.SetActive(true);

        var pulse = new PulseData()
        {
            Image = image,

            Elapsed = 0f,

            LifeTime = Mathf.Max(0.01f, lifeTime),

            StartScale = startScale,

            StartAlpha = alpha
        };

        m_pulses.Add(pulse);
    }


    // ==========================================
    // Update Pulses
    // ==========================================

    private void UpdatePulses(float deltaTime)
    {
        for (int i = m_pulses.Count - 1; i >= 0; i--)
        {
            var pulse = m_pulses[i];

            if (pulse.Image == null)
            {
                m_pulses.RemoveAt(i);
                continue;
            }

            pulse.Elapsed = Mathf.Min(
                pulse.Elapsed + deltaTime,
                pulse.LifeTime
            );

            float t = Mathf.Clamp01(
                pulse.Elapsed / pulse.LifeTime
            );

            // 안쪽과 바깥쪽 잔상 모두
            // 동일한 속도로 Scale 증가
            float scale =
                pulse.StartScale +
                m_pulseScaleSpeed * pulse.Elapsed;

            pulse.Image.rectTransform.localScale =
                Vector3.one * scale;

            // Alpha 감소
            // 초반에는 빠르게 감소하고
            // 소멸 직전에는 천천히 감소
            float alpha =
                pulse.StartAlpha *
                Mathf.Pow(
                    1f - t,
                    Mathf.Max(1f, m_pulseFadePower)
                );

            SetAlpha(pulse.Image, alpha);

            // 수명 종료 또는 Alpha가 0인 경우 제거
            if (t >= 1f || alpha <= 0f)
            {
                Destroy(pulse.Image.gameObject);

                m_pulses.RemoveAt(i);
            }
        }
    }


    // ==========================================
    // Alpha
    // ==========================================

    private void SetAlpha(Image image, float alpha)
    {
        Color color = image.color;

        color.a = Mathf.Clamp01(alpha);

        image.color = color;
    }


    // ==========================================
    // Cleanup
    // ==========================================

    private void OnDisable()
    {
        if (m_effectCoroutine != null)
        {
            StopCoroutine(m_effectCoroutine);

            m_effectCoroutine = null;
        }

        foreach (var pulse in m_pulses)
        {
            if (pulse.Image != null)
            {
                pulse.Image.gameObject.SetActive(false);

                Destroy(pulse.Image.gameObject);
            }
        }

        m_pulses.Clear();

        if (m_isPlaying)
        {
            ResetDiamondScale();
        }

        m_isPlaying = false;
    }
}