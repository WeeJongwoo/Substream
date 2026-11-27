using Spine;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class UIFacade 
{
    public readonly MasterManager MasterManager;

    public readonly CharacterUIManager CharacterUIManager;
    public readonly MonsterUIManager MonsterUIManager;
    public readonly CardUIManager CardUIManager;
    public readonly TurnUIManager TurnUIManager;
    public readonly FlowScheduleUIManager FlowScheduleUIManager;

    private Dictionary<EResultType, UIEventStrategy> m_resultExecuteStrategies;

    private int GetResultPriority(EResultType type)
    {
        return type switch
        {
            EResultType.E_CARDUSE => 0,

            EResultType.E_UNITANIMATION => 1,

            EResultType.E_CHANGEMAXHP or
            EResultType.E_CHANGEHP or
            EResultType.E_CHANGESHIELD or
            EResultType.E_CHANGEHPSLIDER => 2,

            EResultType.E_CHANGESTACK => 3,

            EResultType.E_CHANGEAETHER => 4,

            EResultType.E_CARDDRAW => 5,

            EResultType.E_RESERVEDCARDCANCEL => 6,

            // 우선순위 미지정 Result
            _ => 7
        };
    }

    public IEnumerator Execute(Flow flow)
    {
        List<ContextResult> group = new List<ContextResult>();

        foreach (var fr in flow.Collector.Results)
        {
            if (fr.PresentationGroupType ==
                    EPresentationGroupType.E_NEW_GROUP &&
                group.Count > 0)
            {
                yield return ExecuteGroup(group);
                group.Clear();
            }

            group.Add(fr);
        }

        if (group.Count > 0)
        {
            yield return ExecuteGroup(group);
        }
    }

    private IEnumerator ExecuteGroup(List<ContextResult> results)
    {
        if (results == null || results.Count == 0)
            yield break;

        const int PRIORITY_COUNT = 7;

        // 우선순위 0~6, 기타 7
        List<ContextResult>[] priorityGroups =
            new List<ContextResult>[PRIORITY_COUNT + 1];

        for (int i = 0; i < priorityGroups.Length; i++)
        {
            priorityGroups[i] = new List<ContextResult>();
        }

        // 1. 우선순위별 분류
        // 원본 Result 순서대로 Add하므로 Stable
        foreach (var result in results)
        {
            int priority = GetResultPriority(result.ResultType);

            priorityGroups[priority].Add(result);
        }

        // 2. 우선순위 0~6 순차 실행
        for (int priority = 0; priority < PRIORITY_COUNT; priority++)
        {
            List<ContextResult> currentGroup =
                priorityGroups[priority];

            if (currentGroup.Count == 0)
                continue;

            List<Coroutine> runningCoroutines =
                new List<Coroutine>();

            // 2순위라면 HP 관련 Result를 유닛별 통합
            List<ChangeAboutHPSlider> sliderResults = null;

            if (priority == 2)
            {
                sliderResults = BuildHPSliderResults(currentGroup);
            }

            // 3. 현재 우선순위의 모든 Result 실행 시작
            // 원본 순서대로 코루틴 시작
            foreach (var result in currentGroup)
            {
                if (!m_resultExecuteStrategies.TryGetValue(
                    result.ResultType, out var strategy))
                {
                    Debug.LogError(
                        $"등록되지 않은 UI Result: {result.ResultType}"
                    );
                    continue;
                }

                Coroutine coroutine = MasterManager.StartCoroutine(
                    strategy.Execute(result)
                );

                runningCoroutines.Add(coroutine);
            }

            // 4. 2순위에 통합 HP Slider Result 추가
            if (priority == 2 && sliderResults != null)
            {
                var sliderStrategy = m_resultExecuteStrategies[EResultType.E_CHANGEHPSLIDER];

                foreach (var sliderResult in sliderResults)
                {
                    Coroutine coroutine = MasterManager.StartCoroutine(
                        sliderStrategy.Execute(sliderResult)
                    );

                    runningCoroutines.Add(coroutine);
                }
            }

            if (priority == 4)
            {
                yield return m_resultExecuteStrategies[EResultType.E_CHANGEAETHERTEXT].Execute(BuildAetherTextResult(priorityGroups[priority]));
            }

            // 5. 현재 우선순위의 모든 코루틴 종료 대기
            foreach (var coroutine in runningCoroutines)
            {
                yield return coroutine;
            }

            // 전체 완료 후 다음 우선순위로 진행
        }

        // 6. 우선순위가 지정되지 않은 Result 처리
        // 사망 / 턴 종료 등은 기존 순차 실행 유지
        foreach (var result in priorityGroups[PRIORITY_COUNT])
        {
            if (!m_resultExecuteStrategies.TryGetValue(
                result.ResultType, out var strategy))
            {
                Debug.LogError(
                    $"등록되지 않은 UI Result: {result.ResultType}"
                );
                continue;
            }

            yield return strategy.Execute(result);
        }
    }

    private ChangeAboutAetherText BuildAetherTextResult(List<ContextResult> results)
    {
        ChangeAboutAetherText returnResult = new ChangeAboutAetherText()
        {
            ChangePossessed = false,
            ChangeMax = false,

            PossessedPrevious = 0,
            PossessedCurrent = 0,
            MaxPrevious = 0,
            MaxCurrent = 0
        };

        foreach (var result in results)
        {
            if (result is ChangeAetherResult CAR)
            {
                if (CAR.IsMax)
                {
                    returnResult.MaxCurrent = CAR.Current;
                    if (!returnResult.ChangeMax)
                    {
                        returnResult.MaxPrevious = CAR.Previous;
                        returnResult.ChangeMax = true;
                    }
                }
                else
                {
                    returnResult.PossessedCurrent = CAR.Current;
                    if (!returnResult.ChangePossessed)
                    {
                        returnResult.PossessedPrevious = CAR.Previous;
                        returnResult.ChangePossessed = true;
                    }
                }
            }
        }

        return returnResult;
    }

    private List<ChangeAboutHPSlider> BuildHPSliderResults(List<ContextResult> results)
    {
        Dictionary<Unit, ChangeAboutHPSlider> aboutHP =
            new Dictionary<Unit, ChangeAboutHPSlider>();

        List<ChangeAboutHPSlider> sliderResults =
            new List<ChangeAboutHPSlider>();

        foreach (var result in results)
        {
            Unit target = result switch
            {
                ChangeHPResult hp => hp.Target,
                ChangeMaxHPResult maxHP => maxHP.Target,
                ChangeShieldResult shield => shield.Target,
                _ => null
            };

            if (target == null)
                continue;

            // 유닛 최초 등장 시 초기 상태 복사
            if (!aboutHP.TryGetValue(target, out var sliderResult))
            {
                UnitSlot slot = target.IsCharacter
                    ? CharacterUIManager.UnitSlot(target)
                    : MonsterUIManager.UnitSlot(target);

                sliderResult = new ChangeAboutHPSlider()
                {
                    Target = target,
                    HealthBarState = new HealthBarState()
                    {
                        HP = slot.HealthBarState.HP,
                        MaxHP = slot.HealthBarState.MaxHP,
                        Shield = slot.HealthBarState.Shield
                    }
                };

                aboutHP.Add(target, sliderResult);
                sliderResults.Add(sliderResult);
            }

            // 변경된 스탯만 덮어쓰기
            if (result is ChangeHPResult changeHP)
            {
                sliderResult.HealthBarState.HP =
                    changeHP.CurrentAmount;
            }
            else if (result is ChangeMaxHPResult changeMaxHP)
            {
                sliderResult.HealthBarState.MaxHP =
                    changeMaxHP.CurrentAmount;
            }
            else if (result is ChangeShieldResult changeShield)
            {
                sliderResult.HealthBarState.Shield =
                    changeShield.CurrentAmount;
            }
        }

        return sliderResults;
    }


    public UIFacade(MasterManager masterManager)
    {
        /// 필요 수정사항 정리
        /// 1. 상태 이상 관련(changeStatusEffectEvent, ChangeStackEvent)
        /// 2. CardUse처리는 굳이 안쓸거 같음
        m_resultExecuteStrategies = new Dictionary<EResultType, UIEventStrategy> {
            { EResultType.E_DEFAULT, new UIDefaultEvent(this)},
            
            { EResultType.E_CARDUSE, new UIUseCardEvent(this)},

            { EResultType.E_UNITANIMATION, new UIUnitAnimEvent(this)},

            { EResultType.E_CHANGEMAXHP, new UIChangeMaxHPEvent(this)},
            { EResultType.E_CHANGEHP, new UIChangeHPEvent(this)},
            { EResultType.E_CHANGESHIELD, new UIChangeShieldEvent(this)},
            { EResultType.E_CHANGEHPSLIDER, new UIChangeAboutHPSlider(this)},
            
            { EResultType.E_CHANGESTACK, new UIChangeStackEvent(this)},

            { EResultType.E_CHANGEAETHERTEXT, new UIChangeAetherTextEvent(this) },
            { EResultType.E_CHANGEAETHER, new UIChangeAetherEvent(this)},

            { EResultType.E_CARDDRAW, new UIDrawCardEvent(this)},
            { EResultType.E_RESERVEDCARDCANCEL, new UIReservedCardCancel(this) },

            { EResultType.E_UNITDYING, new UIUnitDeathEvent(this)},
            { EResultType.E_TURNEND, new UITurnEndEvent(this)},
            { EResultType.E_ROUNDEND, new UIRoundEndEvent(this)},
            { EResultType.E_PAUSE, new UIPausaeEvent(this)},
        };

        CharacterUIManager = masterManager.CharacterUIManager;
        MonsterUIManager = masterManager.MonsterUIManager;
        CardUIManager = masterManager.CardUIManager;
        TurnUIManager = masterManager.TurnUIManager;
        FlowScheduleUIManager = masterManager.FlowScheduleUIManager;

        MasterManager = masterManager;
    }
}
