using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class CRTShutdown : MonoBehaviour
{
    [Header("References")]
    [SerializeField]
    private RectTransform m_screenTransform;

    [SerializeField]
    private Image m_crtFlash;

    [Header("Animation")]
    [SerializeField]
    private float m_verticalDuration = 0.2f;

    [SerializeField]
    private float m_horizontalDuration = 0.15f;

    [SerializeField]
    private float m_flashFadeDuration = 0.05f;

    [SerializeField]
    private float m_blackDuration = 0.1f;

    [Header("CRT Flash")]
    [SerializeField]
    private Color m_flashColor =
        new Color(0.9f, 0.96f, 1f, 1f);

    [SerializeField, Range(0.001f, 0.02f)]
    private float m_flashThickness = 0.004f;

    [SerializeField, Range(0f, 0.99f)]
    private float m_flashStartTiming = 0.75f;

    private bool m_isRunning = false;

    public bool IsRunning => m_isRunning;

    // ==========================================
    // CRT Shutdown
    // ==========================================

    public IEnumerator Shutdown()
    {
        if (m_isRunning)
            yield break;

        m_isRunning = true;

        m_crtFlash.gameObject.SetActive(true);

        m_crtFlash.rectTransform.localScale =
            new Vector3(1f, m_flashThickness, 1f);

        SetFlashAlpha(0f);

        // 1. 수직 방향으로 화면 압축
        yield return VerticalCollapse();

        // 2. 수평 방향으로 화면 및 섬광 압축
        yield return HorizontalCollapse();

        // 3. 기존 화면 제거
        m_screenTransform.gameObject.SetActive(false);

        // 4. 중앙에 남은 잔광 제거
        yield return FadeFlash();

        m_crtFlash.gameObject.SetActive(false);

        // 5. 완전 암전 유지
        yield return new WaitForSecondsRealtime(
            m_blackDuration
        );
        m_isRunning = false;
    }

    // ==========================================
    // Vertical Collapse
    // ==========================================

    private IEnumerator VerticalCollapse()
    {
        float duration = Mathf.Max(
            0.001f, m_verticalDuration
        );

        float elapsed = 0f;

        Vector3 origin =
            m_screenTransform.localScale;

        Vector3 destination =
            new Vector3(1f, 0.015f, 1f);

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(
                elapsed / duration
            );

            // Ease In Cubic
            float progress = t * t * t;

            m_screenTransform.localScale =
                Vector3.Lerp(
                    origin,
                    destination,
                    progress
                );

            // 수직 압축 후반부부터 섬광 등장
            float flashAlpha = Mathf.InverseLerp(
                m_flashStartTiming,
                1f,
                t
            );

            SetFlashAlpha(flashAlpha);

            yield return null;
        }

        m_screenTransform.localScale = destination;

        SetFlashAlpha(1f);
    }

    // ==========================================
    // Horizontal Collapse
    // ==========================================

    private IEnumerator HorizontalCollapse()
    {
        float duration = Mathf.Max(
            0.01f, m_horizontalDuration
        );

        float elapsed = 0f;

        Vector3 origin =
            m_screenTransform.localScale;

        Vector3 destination =
            new Vector3(0.005f, 0.015f, 1f);

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(
                elapsed / duration
            );

            // Ease In Cubic
            float progress = t * t * t;

            Vector3 currentScale = Vector3.Lerp(
                origin,
                destination,
                progress
            );

            m_screenTransform.localScale =
                currentScale;

            // 기존 화면과 함께 섬광의 너비 압축
            m_crtFlash.rectTransform.localScale =
                new Vector3(
                    currentScale.x,
                    m_flashThickness,
                    1f
                );

            // 수축 과정에서 약간의 밝기 감소
            SetFlashAlpha(
                Mathf.Lerp(1f, 0.8f, progress)
            );

            yield return null;
        }

        m_screenTransform.localScale = destination;

        m_crtFlash.rectTransform.localScale =
            new Vector3(
                destination.x,
                m_flashThickness,
                1f
            );

        SetFlashAlpha(0.8f);
    }

    // ==========================================
    // Flash Fade
    // ==========================================

    private IEnumerator FadeFlash()
    {
        float duration = Mathf.Max(
            0.01f, m_flashFadeDuration
        );

        float elapsed = 0f;

        float originAlpha = m_crtFlash.color.a;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(
                elapsed / duration
            );

            SetFlashAlpha(
                Mathf.Lerp(originAlpha, 0f, t)
            );

            yield return null;
        }

        SetFlashAlpha(0f);
    }

    // ==========================================
    // Flash Color
    // ==========================================

    private void SetFlashAlpha(float alpha)
    {
        Color color = m_flashColor;

        color.a = alpha;

        m_crtFlash.color = color;
    }

    // ==========================================
    // Reset
    // ==========================================

    public void OnEnable()
    {
        // 종료 연출이 끝난 상태에서 호출
        if (m_isRunning)
            return;

        m_screenTransform.localScale = Vector3.one;

        m_screenTransform.gameObject.SetActive(true);

        m_crtFlash.rectTransform.localScale =
            Vector3.one;

        SetFlashAlpha(0f);

        m_crtFlash.gameObject.SetActive(false);
    }
}