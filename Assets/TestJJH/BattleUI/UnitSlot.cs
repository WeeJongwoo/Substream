using Spine.Unity;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class HealthBarState
{
    public float HP;
    public float MaxHP;
    public float Shield;
}

public class UnitSlot : UIObject
{
    [SerializeField]
    private StatusEffectPanel m_statusEffectUIPanel;
    [SerializeField]
    private GameObject m_unitSpine;
    [SerializeField]
    private Transform m_nowTurnIndicator;
    [SerializeField]
    private Slider m_healthPointSlider;
    [SerializeField]
    private Slider m_shieldPointSlider;
    [SerializeField]
    private Button m_selectButton;
    [SerializeField]
    private EventTrigger m_eventTrigger;
    [SerializeField]
    private SkeletonAnimation m_skeletonAnimation;
    
    private HealthBarState m_healthBarState;

    public SkeletonAnimation SkeletonAnimation
    {
        get { return m_skeletonAnimation; }
    }

    public EventTrigger EventTrigger
    {
        get { return m_eventTrigger; }
    }
    public Slider HealthPointSlider
    {
        get { return m_healthPointSlider; }
    }
    public Transform NowTurnIndicator
    {
        get { return m_nowTurnIndicator; }
    }
    public Slider ShieldPointSlider
    {
        get { return m_shieldPointSlider; }
    }

    public GameObject UnitSpine
    {
        get { return m_unitSpine; }
    }

    public Button SelectButton
    {
        get { return m_selectButton; }
    }

    public HealthBarState HealthBarState
    {
        get { return m_healthBarState; }
    }

    public bool IsAnimationBusy { get; set; }

    public void Initialize()
    {
        m_healthBarState = new HealthBarState();
        m_statusEffectUIPanel.Initialize();
        TurnOn();
    }

    public void TurnOff()
    {
        // 스파인 애니메이션 출력
        m_unitSpine.gameObject.SetActive(false);
        // 스파인 애니메이션 출력 종료시 코루틴 시작
        StartCoroutine(TurnOffCoroutine());
    }

    private IEnumerator TurnOffCoroutine()
    {
        yield return null;
        m_healthPointSlider.gameObject.SetActive(false);
        m_shieldPointSlider.gameObject.SetActive(false);
        m_statusEffectUIPanel.gameObject.SetActive(false);
    }

    public void TurnOn()
    {
        m_unitSpine.gameObject.SetActive(true);
        m_healthPointSlider.gameObject.SetActive(true);
        m_shieldPointSlider.gameObject.SetActive(true);
        m_statusEffectUIPanel.gameObject.SetActive(true);
    }

    public void NewStatusEffect(Sprite uiSprite, EStatusEffectType statusType, int stack)
    {
        m_statusEffectUIPanel.NewStatusEffect(uiSprite, statusType, stack);
    }

    public void ChangeStatusEffect(Sprite uiSprite, EStatusEffectType statusType, int stack)
    {
        m_statusEffectUIPanel.ChangeStatusEffect(uiSprite, statusType, stack);
    }
}
