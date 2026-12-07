using System;
using System.Buffers.Text;
using System.Collections;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.GraphicsBuffer;
using static UnityEngine.UI.CanvasScaler;

public class MasterManager : MonoBehaviour
{
    [SerializeField]
    private DataBaseManager m_dataBaseManager;
    [SerializeField]
    private ResourceManager m_resourceManager;

#if true // System
    [SerializeField]
    private CharacterManager m_characterManager;
    [SerializeField]
    private TurnManager m_turnManager;
    [SerializeField]
    private CardManager m_cardManager;
    [SerializeField]
    private MonsterManager m_monsterManager;
    [SerializeField]
    private FlowScheduleManager m_flowScheduleManager;
    [SerializeField]
    private MonsterAIManager m_monsterAIManager;
#endif

#if true // UI
    [SerializeField]
    private CharacterUIManager m_characterUIManager;
    [SerializeField]
    private TurnUIManager m_turnUIManager;
    [SerializeField]
    private CardUIManager m_cardUIManager;
    [SerializeField]
    private MonsterUIManager m_monsterUIManager;
    [SerializeField]
    private FlowScheduleUIManager m_flowScheduleUIManager;
#endif

#if true // Getter
    public CharacterManager CharacterManager { get => m_characterManager; }
    public TurnManager TurnManager { get => m_turnManager;}
    public CardManager CardManager { get => m_cardManager; }
    public MonsterManager MonsterManager { get => m_monsterManager; }
    public FlowScheduleManager SkillScheduleManager { get => m_flowScheduleManager; }
    public MonsterAIManager MonsterAIManager { get => m_monsterAIManager; }

    public CharacterUIManager CharacterUIManager { get => m_characterUIManager; }
    public TurnUIManager TurnUIManager { get => m_turnUIManager; }
    public CardUIManager CardUIManager { get => m_cardUIManager; }
    public MonsterUIManager MonsterUIManager { get => m_monsterUIManager; }
    public FlowScheduleUIManager FlowScheduleUIManager { get => m_flowScheduleUIManager; }

#endif

#if true // Container
    private LinkedList<IUpdatableManager> m_IUpdatableManagers = new LinkedList<IUpdatableManager>();
    private LinkedList<BaseSystem> m_managers = new LinkedList<BaseSystem>();
    private LinkedList<BaseUI> m_UIManagers = new LinkedList<BaseUI>();
#endif

    public DataBaseManager DataBaseManager { get => m_dataBaseManager; }
    public ResourceManager ResourceManager { get => m_resourceManager; }

    public void Awake()
    {
        m_dataBaseManager.Initialize();
        m_resourceManager.Initialize();

        m_managers.AddLast(m_characterManager);
        m_managers.AddLast(m_monsterManager);
        m_managers.AddLast(m_turnManager);
        m_managers.AddLast(m_cardManager);
        m_managers.AddLast(m_flowScheduleManager);
        m_managers.AddLast(m_monsterAIManager);

        m_UIManagers.AddLast(m_characterUIManager);
        m_UIManagers.AddLast(m_monsterUIManager);
        m_UIManagers.AddLast(m_turnUIManager);
        m_UIManagers.AddLast(m_cardUIManager);
        m_UIManagers.AddLast(m_flowScheduleUIManager);

        m_characterUIManager.Bind(m_characterManager);
        m_monsterUIManager.Bind(m_monsterManager);
        m_turnUIManager.Bind(m_turnManager);
        m_cardUIManager.Bind(m_cardManager);
        m_flowScheduleUIManager.Bind(m_flowScheduleManager);

        /*********************************SearchUpdatableManager*********************************/

        for (LinkedListNode<BaseSystem> node = m_managers.First; node != null; node = node.Next)
        {
            IUpdatableManager temtManager;
            if (node.Value.TryGetComponent<IUpdatableManager>(out temtManager)) 
                m_IUpdatableManagers.AddFirst(temtManager);
        }

        for (LinkedListNode<BaseUI> node = m_UIManagers.First; node != null; node = node.Next)
        {
            IUpdatableManager temtManager;
            if (node.Value.TryGetComponent<IUpdatableManager>(out temtManager))
                m_IUpdatableManagers.AddFirst(temtManager);
        }

        /***************************************Initialize***************************************/

        for (LinkedListNode<BaseSystem> node = m_managers.First; node != null; node = node.Next)
        {
            node.Value.Initialize();
        }
        for (LinkedListNode<BaseUI> node = m_UIManagers.First; node != null; node = node.Next)
        {
            node.Value.Initialize();
        }

        /***********************************InitializeReference**********************************/

        for (LinkedListNode<BaseSystem> node = m_managers.First; node != null; node = node.Next)
        {
            node.Value.InitializeReference(this);
        }
        for (LinkedListNode<BaseUI> node = m_UIManagers.First; node != null; node = node.Next)
        {
            node.Value.InitializeReference(this);
        }

        /***********************************DataBaseInitialize***********************************/

        for (LinkedListNode<BaseSystem> node = m_managers.First; node != null; node = node.Next)
        {
            BaseManager temtManager;
            if (!node.Value.TryGetComponent<BaseManager>(out temtManager)) continue;
            if (!temtManager.ConnectsDataBase()) Debug.Log(node.Value.gameObject.name);
            temtManager.DataInitialize();
        }
        for (LinkedListNode<BaseUI> node = m_UIManagers.First; node != null; node = node.Next)
        {
            BaseManager temtManager;
            if (!node.Value.TryGetComponent<BaseManager>(out temtManager)) continue;
            if (!temtManager.ConnectsDataBase()) Debug.Log(node.Value.gameObject.name);
            temtManager.DataInitialize();
        }

        /************************************Synchronization************************************/

        // 전투 시작 연출 중 입력 제한
        bool wasInputLocked =
            m_turnManager.IsTurnInputLocked;

        m_turnManager.TurnInputLockOn();

        Synchronization();

        StartCoroutine(
            BattleEntryProcess(wasInputLocked)
        );
    }

    private IEnumerator BattleEntryProcess(
    bool wasInputLocked)
    {
        // 캐릭터 및 몬스터 입장 연출 완료 대기
        while (!m_characterUIManager.IsEntryCompleted || !m_monsterUIManager.IsEntryCompleted)
        {
            yield return null;
        }

        // 초기 손패 등장 연출
        yield return m_cardUIManager.PlayInitialHandEntry();

        // 전투 시작 가능 여부 확인
        if (m_turnManager.CurrentTurnUnit == null || m_turnManager.CurrentTurnUnit.IsDead)
        {
            yield break;
        }

        // 기존에 잠겨 있지 않았던 경우에만 입력 해제
        if (!wasInputLocked)
        {
            m_turnManager.TurnInputLockOff();
        }

        // 최초 턴이 몬스터라면 AI 활성화
        m_turnManager.NotifyCurrentTurn();
    }

    public void Update()
    {
        foreach(var u in m_IUpdatableManagers)
        {
            u.Execute();
        }
    }

    public void WakeMonsterAI(Unit monster)
    {
        if (monster == null ||
            monster.IsCharacter ||
            monster.IsDead)
        {
            return;
        }

        m_monsterAIManager.StartTurn(monster);
    }

    public void Synchronization()
    {
        foreach (var manager in m_managers)
        {
            manager.Synchronization();
        }
    }


    public void RequestSetTurn()
    {
        if (m_turnManager.IsTurnInputLocked) return;

        m_flowScheduleManager.RegistSetTurnEventFlow();
        m_turnManager.TurnInputLockOn();
        m_cardUIManager.TurnInputLockOn();
    }

    public void ApplySetTurn(Flow flow)
    {
        foreach (var manager in m_managers)
        {
            manager.OnTurnEnd(flow);
        }
    }

    public void ApplyUISetTurn()
    {
        foreach (var uiManager in m_UIManagers)
        {
            uiManager.OnTurnEnd();
        }

        // 다음 턴의 UI 동기화 완료
        m_turnManager.SetDeathTransitionInputLock(false);
    }


    public void RequestSetRound()
    {
        m_flowScheduleManager.RegistSetRoundEventFlow();
    }

    public void ApplySetRound(Flow flow)
    {
        foreach (var manager in m_managers)
        {
            manager.OnRoundEnd(flow);
        }
    }

    public void ApplyUISetRound()
    {
        foreach (var uiManager in m_UIManagers)
        {
            uiManager.OnRoundEnd();
        }
    }


    public bool RequestReservedUltimateCard(Card card, Unit unit)
    {
        if (unit.SkillPointValue.Now < unit.MaxSkillPointValue.Now)
        {
            return false;
        }

        if (m_flowScheduleManager.RegistUltimateCardAbilityFlow(card, unit))
        {
            // 궁극기 등록 성공시 행동할 것
        }
        return true;
    }

    public void ApplyUseUltimateCard(Card card)
    {
        // 스킬 포인트 사용 및 반환
    }

    // 공통 카드 예약 요청
    public bool RequestReservedCard(Card card, Unit target)
    {
        if (!m_cardManager.CardInHand(card))
        {
            return false;
        }
        if (m_turnManager.IsTurnInputLocked)
        {
            return false;
        }
        if (!m_turnManager.CanUseAether(card.CardData.Cost))
        {
            return false;
        }
        if (!m_flowScheduleManager.RegistCardAbilityFlow(card, target))
        {
            return false;
        }

        // 아래 작업 검증 혹은 실패해도 강제 실행이 필요함
        m_turnManager.UseAether(card.CardData.Cost);
        m_cardManager.ReservedCard(card);
        m_cardUIManager.DeckAndGraveyardGridUpdate();

        return true;
    }

    public bool RequestReservedCard(CardSlot cardSlot, Unit target)
    {
        if (!m_cardManager.CardInHand(cardSlot.s_card))
        {
            return false;
        }
        if (m_turnManager.IsTurnInputLocked)
        {
            return false;
        }
        if (!m_turnManager.CanUseAether(cardSlot.s_card.CardData.Cost))
        {
            return false;
        }
        if (!m_flowScheduleManager.RegistCardAbilityFlow(cardSlot.s_card, target)) 
        {
            return false;
        }

        // 아래 작업 검증 혹은 실패해도 강제 실행이 필요함
        m_turnManager.UseAether(cardSlot.s_card.CardData.Cost);
        m_cardManager.ReservedCard(cardSlot.s_card);
        m_cardUIManager.DeckAndGraveyardGridUpdate();
        m_flowScheduleUIManager.ReservedCard(cardSlot);
        return true;
    }

    public void ApplyUseCard(Flow flow, Card card)
    {
        foreach(var manager in m_managers)
        {
            manager.UseCard(card);
        }
    }

    public void DiscardCard(Card card)
    {
        foreach (var manager in m_managers)
        {
            manager.DiscardCard(card);
        }
    }

    public void CheckUnitDying()
    {
        m_characterManager.CheckUnitDying();
        m_monsterManager.CheckUnitDying();
    }

    public void RequestUnitDying(Unit unit)
    {
        m_flowScheduleManager.RegistUnitDyingInFlow(unit);
    }

    public void ApplyUnitDying(Flow flow)
    {
        foreach (var manager in m_managers)
        {
            manager.UnitDying(flow);
        }
    }

    public IEnumerator ApplyUIUnitDying(Unit victim)
    {
        foreach (var uiManager in m_UIManagers)
        {
            yield return uiManager.UnitDying(victim);
        }

        // 모든 사망 연출이 끝난 시점에서 입력 제한
        m_turnManager.SetDeathTransitionInputLock(true);

        m_cardUIManager.TurnInputLockOn();

        // 사망 후처리 프로세스 요청
        m_flowScheduleManager.NotifyUnitDyingUICompleted(
            victim
        );
    }

    public void RequestForcedSetTurn()
    {
        if (m_turnManager.CurrentTurnUnit == null)
            return;

        m_flowScheduleManager.RegistSetTurnEventFlow();

        m_turnManager.TurnInputLockOn();
        m_cardUIManager.TurnInputLockOn();
    }
}
