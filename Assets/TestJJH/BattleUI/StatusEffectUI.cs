using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class StatusEffectUI : UIObject
{
    [SerializeField]
    private Image m_statusEffectImage;
    [SerializeField]
    private Text m_statusEffectTurnDuration;
    [SerializeField]
    private Text m_statusEffectRoundDuration;
    [SerializeField]
    private Text m_statusEffectStackCount;


    public void InitIalize(Sprite image, int stack)
    {
        m_statusEffectImage.sprite = image;

        ReInit(stack);
    }

    public void ReInit(int stack)
    {
        // 지속시간 출력 제거
        m_statusEffectTurnDuration.text = string.Empty;
        m_statusEffectRoundDuration.text = string.Empty;

        // Stack 수량만 출력
        m_statusEffectStackCount.text = stack > 0 ? stack.ToString() : string.Empty;
    }
}
