using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class StatusEffectPanel : MonoBehaviour
{
    private ObjectPool<StatusEffectUI> m_statusEffectUIPool;
    [SerializeField]
    private Transform m_poolTransform;
    [SerializeField]
    private StatusEffectUI m_statusEffectPrefab;
    [SerializeField]
    private int m_maxStatusEffectUICount;

    private Dictionary<EStatusEffectType, StatusEffectUI> m_statusEffectUIDic = new Dictionary<EStatusEffectType, StatusEffectUI>();

    public Transform PoolTransform
    {
        get { return m_poolTransform; }
    }

    public void Initialize()
    {
        m_statusEffectUIPool = new ObjectPool<StatusEffectUI>(m_statusEffectPrefab, m_maxStatusEffectUICount, m_poolTransform);
    }

    public void ReturnUI(StatusEffectUI statusEffectUI)
    {
        m_statusEffectUIPool.ReleaseObject(statusEffectUI);
    }

    public StatusEffectUI GetUI()
    {
        return m_statusEffectUIPool.GetObject();
    }

    public void ChangeStatusEffect(Sprite uiSprite, EStatusEffectType statusType, int stack)
    {
        // 상태이상 완전 제거
        if (stack <= 0)
        {
            if (m_statusEffectUIDic.TryGetValue(statusType, out var ui))
            {
                m_statusEffectUIDic.Remove(statusType);

                ReturnUI(ui);
            }

            return;
        }

        // 기존 상태이상 수량 변경
        if (m_statusEffectUIDic.TryGetValue(statusType, out var currentUI))
        {
            currentUI.ReInit(stack);
        }
        // 신규 상태이상 UI 생성
        else
        {
            var ui = GetUI();

            m_statusEffectUIDic.Add(statusType, ui);

            ui.InitIalize(uiSprite, stack);
        }
    }

    public void NewStatusEffect(Sprite uiSprite, EStatusEffectType statusType, int stack)
    {
        ChangeStatusEffect(uiSprite, statusType, stack);
    }
}
