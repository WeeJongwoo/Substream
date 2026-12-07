using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MonsterAIManager : BaseSystem
{

    /// <summary>
    /// 추후 개발 내용
    /// GetAvailableCards()
    /// DecideCard()
    /// TryDecideTarget()
    /// 
    /// 여기에 스킬 개발 시, 몬스터도 스킬 쓸 수 있도록
    /// 대신 인텔리하게 
    /// 스킬 게이지 찼다고 바로 쓰는게 아니라
    /// 대기하다가 셋팅된 환경이 완성되면 그냥 쓰도록
    /// 물론 차면 바로 사용하도록 셋팅해둘 수도 있음
    /// </summary>
    private TurnManager m_turnManager;
    private CardManager m_cardManager;
    private FlowScheduleManager m_flowScheduleManager;

    // 동일 턴의 중복 실행 방지
    private int m_lastStartedTurnID;

    public override void Initialize()
    {
        m_lastStartedTurnID = -1;
    }

    public override void InitializeReference(
        MasterManager masterManager)
    {
        base.InitializeReference(masterManager);

        m_turnManager = masterManager.TurnManager;
        m_cardManager = masterManager.CardManager;
        m_flowScheduleManager = masterManager.SkillScheduleManager;
    }

    // TurnManager에서 MasterManager를 통해 호출
    public void StartTurn(Unit monster)
    {
        if (monster == null ||
            monster.IsCharacter ||
            monster.IsDead)
        {
            return;
        }

        if (m_turnManager.CurrentTurnUnit != monster)
            return;

        int turnID = m_turnManager.CurrentTurnID;

        // 동일 턴에 AI가 중복 실행되는 것을 방지
        if (m_lastStartedTurnID == turnID)
            return;

        m_lastStartedTurnID = turnID;

        StartCoroutine(TurnProcess(monster, turnID));
    }

    private IEnumerator TurnProcess(Unit monster, int turnID)
    {
        // 호출한 Manager의 현재 처리 과정이 끝날 수 있도록 양보
        yield return null;

        while (IsCurrentTurn(monster, turnID))
        {
            // 이전 행동 및 턴 전환 처리 완료 대기
            while (m_turnManager.IsTurnInputLocked ||
                   !m_flowScheduleManager.IsAllFlowCompleted)
            {
                if (!IsCurrentTurn(monster, turnID))
                    yield break;

                yield return null;
            }

            if (!IsCurrentTurn(monster, turnID))
                yield break;

            // 몬스터의 현재 카드 정보 수집
            List<Card> cards = GetAvailableCards(monster);

            // 사용할 카드 결정
            Card selectedCard = DecideCard(monster, cards);

            // 사용할 카드가 없다면 턴 종료
            if (selectedCard == null)
                break;

            // 타겟 선정
            if (!TryDecideTarget(
                monster,
                selectedCard,
                out Unit target))
            {
                break;
            }

            // 카드 사용 요청
            if (!RequestCardUse(selectedCard, target))
                break;

            // 등록된 Flow가 처리될 수 있도록 양보
            yield return null;
        }

        // 턴 종료 요청
        if (IsCurrentTurn(monster, turnID) &&
            !m_turnManager.IsTurnInputLocked)
        {
            m_masterManager.RequestSetTurn();
        }
    }

    private bool IsCurrentTurn(Unit monster, int turnID)
    {
        return monster != null &&
               !monster.IsDead &&
               !monster.IsCharacter &&
               m_turnManager.CurrentTurnUnit == monster &&
               m_turnManager.CurrentTurnID == turnID;
    }

    private List<Card> GetAvailableCards(Unit monster)
    {
        if (!m_cardManager.Hand.TryGetValue(
            monster,
            out var hand))
        {
            return new List<Card>();
        }

        // 실제 Hand를 직접 수정하지 않도록 복사
        return new List<Card>(hand);
    }

    private Card DecideCard(Unit monster, List<Card> cards)
    {
        // TODO:
        // 몬스터의 체력 및 상태이상 확인
        // 사용 가능한 카드 확인
        // 카드의 우선순위 및 사용 여부 판단

        // 현재는 카드 사용 없이 턴 종료
        return null;
    }

    private bool TryDecideTarget(
        Unit monster,
        Card card,
        out Unit target)
    {
        target = null;

        // TODO:
        // CardData.SelectType 확인
        // 유효 대상 수집
        // 랜덤 또는 판단 기준에 따른 타겟 선정

        return false;
    }

    private bool RequestCardUse(Card card, Unit target)
    {
        return m_masterManager.RequestReservedCard(
            card,
            target
        );
    }
}