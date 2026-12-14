using System.Collections;
using System.Collections.Generic;
using System.Runtime.InteropServices.WindowsRuntime;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class BootUI : MonoBehaviour
{
    [SerializeField]
    private Slider m_bootSlider;
    [SerializeField] 
    private CanvasGroup m_canvasGroup;

    [SerializeField, Min(0.01f)]
    private float m_progressSpeed = 0.1f;

    private float m_targetProgress;
    private bool m_isRunning;
    private Coroutine m_coroutine;

    public bool IsRunning => m_isRunning;

    public bool IsCompleted => m_bootSlider.value >= 1f;

    [SerializeField]
    private Button m_logInButton;
    [SerializeField]
    private Text m_startText;

    [SerializeField]
    private GameObject m_connect;
    [SerializeField]
    private Text m_connectDotText;
    
    [SerializeField]
    private CanvasGroup m_welcome;

    public void Awake()
    {
        m_bootSlider.value = 0f;
        
        m_bootSlider.gameObject.SetActive(true);
        m_logInButton.gameObject.SetActive(false);
        m_connect.SetActive(false);
        m_welcome.gameObject.SetActive(false);

        m_logInButton.onClick.AddListener(OnMouseClickUp);
    }

    public void SetProgress(float progress)
    {
        m_targetProgress = Mathf.Max(
            m_targetProgress,
            Mathf.Clamp01(progress)
        );

        if (m_isRunning || !isActiveAndEnabled)
            return;

        if (m_bootSlider.value >= m_targetProgress)
            return;

        m_isRunning = true;
        m_coroutine = StartCoroutine(UpdateSlider());
    }

    private IEnumerator UpdateSlider()
    {
        while (m_bootSlider.value < m_targetProgress)
        {
            m_bootSlider.value = Mathf.MoveTowards(
                m_bootSlider.value,
                m_targetProgress,
                m_progressSpeed * Time.unscaledDeltaTime
            );

            yield return null;
        }

        m_isRunning = false;
        m_coroutine = null;

        if (m_bootSlider.value >= 1f)
        {
            StartCoroutine(FadeOut(0.66f));
        }
    }

    private IEnumerator FadeOut(float duration)
    {
        float elapsed = 0f;
        float startAlpha = m_canvasGroup.alpha;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            m_canvasGroup.alpha = Mathf.Lerp(
                startAlpha,
                0f,
                elapsed / duration
            );

            yield return null;
        }

        m_canvasGroup.alpha = 0f;

        m_logInButton.gameObject.SetActive(true);
    }

    private bool m_isConnecting = false;

    private void OnMouseClickUp()
    {
        if (m_isConnecting)
            return;

        m_isConnecting = true;
        m_logInButton.interactable = false;

        StartCoroutine(DisableConnectButton());
    }

    private IEnumerator DisableConnectButton()
    {
        yield return BlinkConnectButton();

        yield return ConnectToLobby();
    }

    private IEnumerator BlinkConnectButton() 
    {
        m_logInButton.gameObject.SetActive(false);
        yield return new WaitForSecondsRealtime(0.05f);
        m_logInButton.gameObject.SetActive(true);
        yield return new WaitForSecondsRealtime(0.04f);
        m_logInButton.gameObject.SetActive(false);
        yield return new WaitForSecondsRealtime(0.03f);
        m_logInButton.gameObject.SetActive(true);
        yield return new WaitForSecondsRealtime(0.02f);
        m_logInButton.gameObject.SetActive(false);
        yield return new WaitForSecondsRealtime(0.3f);
    }

    private IEnumerator ConnectToLobby()
    {
        m_logInButton.interactable = false;
        m_connect.SetActive(true);

        Coroutine dotCoroutine = StartCoroutine(DotChange());

        AsyncOperation operation = SceneManager.LoadSceneAsync("Lobby");

        operation.allowSceneActivation = false;

        // Scene 로딩 완료까지 대기
        yield return new WaitUntil(() => operation.progress >= 0.9f);

        yield return new WaitForSecondsRealtime(1.6f);

        // 문구 애니메이션 종료
        StopCoroutine(dotCoroutine);

        m_connect.SetActive(false);
        m_welcome.gameObject.SetActive(true);

        yield return StartCoroutine(Welcome(2.4f));

        // Scene 활성화
        operation.allowSceneActivation = true;
    }

    private IEnumerator DotChange()
    {
        while (true)
        {
            m_connectDotText.text = "                                                                        ";
            yield return new WaitForSecondsRealtime(0.4f);
            m_connectDotText.text = "                                                                        .";
            yield return new WaitForSecondsRealtime(0.4f);
            m_connectDotText.text = "                                                                        ..";
            yield return new WaitForSecondsRealtime(0.4f);
            m_connectDotText.text = "                                                                        ...";
            yield return new WaitForSecondsRealtime(0.4f);
        }
    }

    private IEnumerator Welcome(float duration)
    {
        float elapsed = 0f;
        float startAlpha = m_welcome.alpha;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            m_welcome.alpha = Mathf.Lerp(
                startAlpha,
                0f,
                elapsed / duration
            );

            yield return null;
        }

        m_welcome.alpha = 0f;
    }

    private void OnDisable()
    {
        if (m_coroutine != null)
            StopCoroutine(m_coroutine);

        m_coroutine = null;
        m_isRunning = false;
    }

    private void OnEnable()
    {
        SetProgress(m_targetProgress);
    }
}
