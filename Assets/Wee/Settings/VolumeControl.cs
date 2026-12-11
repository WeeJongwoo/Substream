using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 볼륨 하나를 슬라이더와 숫자 입력으로 조절 (화면 표시 0~100, 실제 값 0~1)
/// </summary>
public class VolumeControl : MonoBehaviour
{
    [SerializeField] private Slider slider;
    [SerializeField] private InputField input;

    public event Action<float> OnChanged;

    private void Awake()
    {
        slider.onValueChanged.AddListener(OnSliderChanged);
        input.onEndEdit.AddListener(OnInputEnd);
    }

    public void SetValue(float volume)
    {
        slider.SetValueWithoutNotify(volume * slider.maxValue);
        ShowNumber();
    }

    private void OnSliderChanged(float value)
    {
        ShowNumber();
        OnChanged?.Invoke(value / slider.maxValue);
    }

    private void OnInputEnd(string text)
    {
        // 범위를 벗어난 값은 Slider가 최소/최대값으로 맞춤
        if (int.TryParse(text, out int number))
        {
            slider.value = number;
        }

        ShowNumber();
    }

    private void ShowNumber()
    {
        input.SetTextWithoutNotify(slider.value.ToString("0"));
    }
}
