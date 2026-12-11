using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 환경설정 창. 프리팹을 씬에 놓고 버튼의 OnClick에 Open을 연결해서 사용
/// </summary>
public class SettingsPanel : MonoBehaviour
{
    // 두 배열의 순서가 같아야 함
    private static readonly string[] languageCodes = { "ko", "en", "ja", "zh" };
    private static readonly string[] languageNames = { "한국어", "English", "日本語", "中文" };

    private const int FullScreenIndex = 0;
    private const int WindowedIndex = 1;

    [SerializeField] private GameObject window;
    [SerializeField] private Button closeButton;

    [Header("Dropdowns")]
    [SerializeField] private Dropdown resolutionDropdown;
    [SerializeField] private Dropdown screenModeDropdown;
    [SerializeField] private Dropdown languageDropdown;

    [Header("Volumes")]
    [SerializeField] private VolumeControl bgmVolume;
    [SerializeField] private VolumeControl sfxVolume;
    [SerializeField] private VolumeControl voiceVolume;

    private List<Vector2Int> resolutions = new List<Vector2Int>();

    private static bool IsGameReady => GameManager.Instance != null && GameManager.Instance.IsReady;
    private static PlayData Data => GameManager.Instance.PlayData;

    private void Awake()
    {
        SetOptions(screenModeDropdown, new[] { "전체화면", "창모드" });
        SetOptions(languageDropdown, languageNames);

        resolutionDropdown.onValueChanged.AddListener(OnResolutionChanged);
        screenModeDropdown.onValueChanged.AddListener(OnScreenModeChanged);
        languageDropdown.onValueChanged.AddListener(index => Data.Language = languageCodes[index]);

        bgmVolume.OnChanged += volume => Data.BGMVolume = volume;
        sfxVolume.OnChanged += volume => Data.SFXVolume = volume;
        voiceVolume.OnChanged += volume => Data.VoiceVolume = volume;

        closeButton.onClick.AddListener(Close);
    }

    // 창을 연 채로 씬을 이동하거나 게임을 종료해도 변경 내용을 저장
    private void OnDisable()
    {
        if (window.activeSelf) Save();
    }

    public void Open()
    {
        if (!IsGameReady)
        {
            Debug.LogWarning("GameManager가 준비되지 않아 환경설정을 열 수 없습니다. BootStrap 씬부터 실행해 주세요.");
            return;
        }

        RefreshResolutions();
        screenModeDropdown.SetValueWithoutNotify(Data.IsFullScreen ? FullScreenIndex : WindowedIndex);
        languageDropdown.SetValueWithoutNotify(Array.IndexOf(languageCodes, Data.Language));

        bgmVolume.SetValue(Data.BGMVolume);
        sfxVolume.SetValue(Data.SFXVolume);
        voiceVolume.SetValue(Data.VoiceVolume);

        window.SetActive(true);
    }

    public void Close()
    {
        if (!window.activeSelf) return;

        window.SetActive(false);
        Save();
    }

    private void Save()
    {
        if (IsGameReady) GameManager.Instance.SaveSettings();
    }

    // 모니터가 지원하는 16:9 해상도와 현재 해상도를 목록으로 만듦
    private void RefreshResolutions()
    {
        Vector2Int current = Data.ScreenWidth > 0 && Data.ScreenHeight > 0
            ? new Vector2Int(Data.ScreenWidth, Data.ScreenHeight)
            : new Vector2Int(Screen.width, Screen.height);

        // Screen.resolutions에는 같은 해상도가 주사율별로 중복되어 있음
        resolutions = Screen.resolutions
            .Select(r => new Vector2Int(r.width, r.height))
            .Where(IsWidescreen)
            .Append(current)
            .Distinct()
            .OrderByDescending(r => r.x)
            .ThenByDescending(r => r.y)
            .ToList();

        SetOptions(resolutionDropdown, resolutions.Select(r => $"{r.x} x {r.y}"));
        resolutionDropdown.SetValueWithoutNotify(resolutions.IndexOf(current));
    }

    // 1366x768처럼 정확히 나누어떨어지지 않는 16:9도 포함
    private static bool IsWidescreen(Vector2Int size)
    {
        return Mathf.Abs((float)size.x / size.y - 16f / 9f) < 0.01f;
    }

    private void OnResolutionChanged(int index)
    {
        Data.ScreenWidth = resolutions[index].x;
        Data.ScreenHeight = resolutions[index].y;
        GameManager.Instance.ApplyScreenSettings();
    }

    private void OnScreenModeChanged(int index)
    {
        Data.IsFullScreen = index == FullScreenIndex;
        GameManager.Instance.ApplyScreenSettings();
    }

    private static void SetOptions(Dropdown dropdown, IEnumerable<string> names)
    {
        dropdown.ClearOptions();
        dropdown.AddOptions(names.ToList());
    }
}
