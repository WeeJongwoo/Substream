using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class StartRogLikeLoadPage : UIPage
{
    [SerializeField]
    private RogLikeRunManager m_rogLikeRunManager;

    [SerializeField]
    private Slider m_progressSlider;

    [SerializeField, Min(0.01f)]
    private float m_progressSpeed = 0.1f;

    // RunData 초기화에 할당할 진행률
    [SerializeField, Range(0.1f, 0.9f)]
    private float m_initializeProgress = 0.5f;

    private float m_targetProgress;

    // Slider 애니메이션 실행 여부
    private bool m_isRunning;

    // 전체 로딩 프로세스 실행 여부
    private bool m_isLoading;

    private Coroutine m_coroutine;

    private List<SelectedUnitData> m_partyDatas = null;

    [SerializeField]
    private Text m_progressText;

    [Header("Particle Effect")]
    [SerializeField]
    private UIParticleEffect m_particleEffect;
    [SerializeField]
    private UIDiamondPulseEffect m_diamondPulseEffect;

    // ==========================================
    // Party Data
    // ==========================================

    public void Start()
    {
        switch (m_particleEffect.ParticleType)
        {
            case UIParticleEffect.EParticleType.A:
                m_backgrounds.Clear();
                break;
            case UIParticleEffect.EParticleType.B:
                break;
        }

        m_progressText.text = "0%";
    }

    public void SavePartyData(List<SelectedUnitData> datas)
    {
        if (m_isLoading)
            return;

        if (!isActiveAndEnabled)
        {
            Debug.LogError(
                "StartRogLikeLoadPage is not active.", this);

            return;
        }

        m_isLoading = true;

        // 신규 Run과 기존 Run 구분
        m_partyDatas = datas != null
            ? new List<SelectedUnitData>(datas)
            : null;

        m_targetProgress = 0f;

        m_isRunning = false;

        m_progressSlider.gameObject.SetActive(true);

        m_progressSlider.value = 0f;

        StartCoroutine(Begin());
    }

    // ==========================================
    // Begin
    // ==========================================

    private IEnumerator Begin()
    {
        // 파티클 연출 시작
        if (m_particleEffect != null)
        {
            if (m_particleEffect.ParticleType == UIParticleEffect.EParticleType.A) 
            {
                m_particleEffect.StartEffect(m_progressSlider);
            }
        }

        float duration = Mathf.Max(0.01f, m_fadeDuration);
        float interval = duration * m_nextLayerTiming;
        float contentsStartTime = m_backgrounds.Count * interval;
        float totalDuration = contentsStartTime + duration;
        yield return new WaitForSecondsRealtime(totalDuration);

        // 파티클 연출 시작
        if (m_particleEffect != null)
        {
            if (m_particleEffect.ParticleType == UIParticleEffect.EParticleType.B)
            {
                m_particleEffect.StartEffect(m_progressSlider);
            }
        }

        m_diamondPulseEffect.StartEffect();

        yield return ConnectToPage();
    }

    // ==========================================
    // Loading Process
    // ==========================================

    private IEnumerator ConnectToPage()
    {
        Report(0f, "Loading Start");

        yield return null;

        // ==========================================
        // RunData Initialization
        // ==========================================

        if (m_partyDatas == null)
        {
            // 기존 Run 이어하기
            m_rogLikeRunManager.InitializeParty(
                GameManager.Instance.RogueLikeRunData
            );

            Report(m_initializeProgress, "RunData Restored");

            yield return new WaitForSecondsRealtime(0.05f);
        }
        else
        {
            float stage = 1f / 7f;
            // 0. 새로운 런데이터 생성
            m_rogLikeRunManager.InitializeData();
            Report(m_initializeProgress * stage, "Data Initialized");
            yield return new WaitForSecondsRealtime(0.05f);

            // 1. 유닛 초기화
            m_rogLikeRunManager.InitializeUnits(m_partyDatas);
            Report(m_initializeProgress * stage, "Units Initialized");
            yield return new WaitForSecondsRealtime(0.05f);

            // 2. 카드 초기화
            m_rogLikeRunManager.InitializeCards();
            Report(m_initializeProgress * stage, "Cards Initialized");
            yield return new WaitForSecondsRealtime(0.05f);

            // 3. 로그라이트 성장 효과 적용
            m_rogLikeRunManager.InitializeProgression();
            Report(m_initializeProgress * stage, "RogLite Initialized");
            yield return new WaitForSecondsRealtime(0.05f);

            // 4. 초기 자원 설정
            m_rogLikeRunManager.InitializeResources();
            Report(m_initializeProgress * stage, "FirstResources Initialized");
            yield return new WaitForSecondsRealtime(0.05f);

            // 5. 초기 오파츠 설정
            m_rogLikeRunManager.InitializeOparts();
            Report(m_initializeProgress * stage, "Oparts Initialized");
            yield return new WaitForSecondsRealtime(0.05f);

            // 6. 생성 데이터 저장
            m_rogLikeRunManager.UpdateData();
            Report(m_initializeProgress * stage, "Commit RunData");
            yield return new WaitForSecondsRealtime(0.05f);
        }

        // ==========================================
        // Scene Loading
        // ==========================================

        Report(m_initializeProgress, "Loading Scene");

        AsyncOperation operation =
            SceneManager.LoadSceneAsync("Lobby");

        operation.allowSceneActivation = false;

        while (operation.progress < 0.9f)
        {
            float sceneProgress = Mathf.Clamp01(
                operation.progress / 0.9f
            );

            float totalProgress = Mathf.Lerp(
                m_initializeProgress,
                1f,
                sceneProgress
            );

            SetProgress(totalProgress);

            yield return null;
        }

        // ==========================================
        // Loading Complete
        // ==========================================

        Report(1f, "Loading Complete");

        yield return new WaitUntil(() =>
            !m_isRunning &&
            m_progressSlider.value >= 1f
        );

        yield return null;

        yield return FadeOut(m_fadeDuration);

        yield return new WaitForSecondsRealtime(0.1f);

        operation.allowSceneActivation = true;
    }

    // ==========================================
    // Progress Report
    // ==========================================

    private void Report(float progress, string stage)
    {
        Debug.Log($"[{stage}] {progress:P0}");
        
        SetProgress(progress);
    }

    public void SetProgress(float progress)
    {
        m_targetProgress = Mathf.Max(
            m_targetProgress,
            Mathf.Clamp01(progress)
        );

        if (m_isRunning || !isActiveAndEnabled)
            return;

        if (m_progressSlider.value >= m_targetProgress)
            return;

        m_isRunning = true;

        m_coroutine = StartCoroutine(UpdateProgress());
    }

    // ==========================================
    // Slider Animation
    // ==========================================

    private IEnumerator UpdateProgress()
    {
        while (m_progressSlider.value < m_targetProgress)
        {
            m_progressSlider.value = Mathf.MoveTowards(
                m_progressSlider.value,
                m_targetProgress,
                m_progressSpeed * Time.unscaledDeltaTime
            );
            m_progressText.text = $"{Mathf.FloorToInt(m_progressSlider.value * 100)}%";
            yield return null;
        }

        m_isRunning = false;

        m_coroutine = null;
    }

    // ==========================================
    // Fade Out
    // ==========================================

    private IEnumerator FadeOut(float duration)
    {
        duration = Mathf.Max(0.01f, duration);

        float elapsed = 0f;

        float startAlpha = m_pageGroup.alpha;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            m_pageGroup.alpha = Mathf.Lerp(
                startAlpha,
                0f,
                Mathf.Clamp01(elapsed / duration)
            );

            yield return null;
        }

        m_pageGroup.alpha = 0f;
    }

    // ==========================================
    // Error Handling
    // ==========================================

    private void AbortLoading()
    {
        if (m_coroutine != null)
        {
            StopCoroutine(m_coroutine);

            m_coroutine = null;
        }

        m_isRunning = false;

        m_isLoading = false;
    }
}