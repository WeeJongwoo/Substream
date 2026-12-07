using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Profiling;

public class FlowScheduleManager : BaseSystem, IUpdatableManager
{
    private CharacterManager m_characterManager;
    private MonsterManager m_monsterManager;
    private TurnManager m_turnManager;

    // 카드 시전, 턴 종료, 라운드 종료, 
    private FlowScheduler m_reservationFlowScheduler;

    // 궁극기 카드 시전
    private FlowScheduler m_skillReservationFlowScheduler;
    // 유닛 사망, 오파츠, 시스템 규칙, 플레이어 스킬
    private FlowScheduler m_systemFlowScheduler;
    // 반격
    private FlowScheduler m_counterFlowScheduler;

    private FlowScheduler m_doneFlowScheduler;


    private Unit m_waitingDeathPresentation;

    private bool m_deathPresentationCompleted;

    private HashSet<Unit> m_pendingDeathUnits;

    [SerializeField]
    private float SKILLOPERATETIME;
    private float m_skillTimeRate;
    private bool m_isRunningForLogic = false;
    private bool m_isRunningForUI = false;

    private ContextGenerator m_contextGenerator;
    private FlowRecorder m_flowRecorder;

    private BattleFacade m_battleFacade;
    private UIFacade m_UIFacade;

    private Dictionary<ESkillType, IActionStrategy> m_executeStrategies;

    public FlowScheduleManager()
    {
        m_executeStrategies = new Dictionary<ESkillType, IActionStrategy>{
            { ESkillType.E_DAMAGE, new DamageSkillStrategy() },
            { ESkillType.E_BOUNCE, new BounceSkillStrategy()},
            { ESkillType.E_SELFHARM, new SelfHarmSkillStrategy() },

            { ESkillType.E_HEAL, new HealSkillStrategy() },

            { ESkillType.E_VARIATION, new VariationSkillStrategy() },
            { ESkillType.E_STATUSEFFECT, new StatusEffectSkillStrategy()},

            { ESkillType.E_SHIELD, new ShieldSkillStrategy() },

            { ESkillType.E_DRAW, new DrawSkillStrategy() },
            { ESkillType.E_TURNEND, new TurnEndStrategy() },
            { ESkillType.E_ROUNDEND, new RoundEndStrategy() },
            { ESkillType.E_UNITDYING, new UnitDyingStrategy() },
        };
    }

    public override void Initialize()
    {
        m_skillTimeRate = SKILLOPERATETIME / 5;

        m_reservationFlowScheduler = new FlowScheduler();
        
        m_skillReservationFlowScheduler = new FlowScheduler();
        m_systemFlowScheduler = new FlowScheduler();
        m_counterFlowScheduler = new FlowScheduler();
        
        m_doneFlowScheduler = new FlowScheduler();
        
        m_waitingDeathPresentation = null;
        m_deathPresentationCompleted = false;
        m_pendingDeathUnits = new HashSet<Unit>();

        m_contextGenerator = new ContextGenerator();
        m_flowRecorder = new FlowRecorder();

        ContextIdGenerator.Reset();
        FlowIdGenerator.Reset();
        ResultIdGenerator.Reset();
    }

    public override void InitializeReference(MasterManager masterManager)
    {
        m_masterManager = masterManager;
        m_characterManager = masterManager.CharacterManager;
        m_monsterManager = masterManager.MonsterManager;
        m_turnManager = masterManager.TurnManager;

        m_battleFacade = new BattleFacade(m_masterManager, m_characterManager, m_monsterManager, 
            m_masterManager.CardManager, m_masterManager.TurnManager);
        m_UIFacade = new UIFacade(m_masterManager);
    }

    public override void DataInitialize()
    {
        m_contextGenerator.DataInitialize(this.DataBase);
        m_flowRecorder.Initialize(m_characterManager, m_monsterManager);
    }

    public bool IsAllFlowCompleted
    {
        get
        {
            return !m_isRunningForLogic &&
                   !m_isRunningForUI &&
                   m_waitingDeathPresentation == null &&
                   m_pendingDeathUnits.Count == 0 &&
                   m_reservationFlowScheduler.SkillQueueIsEmpty() &&
                   m_skillReservationFlowScheduler.SkillQueueIsEmpty() &&
                   m_systemFlowScheduler.SkillQueueIsEmpty() &&
                   m_counterFlowScheduler.SkillQueueIsEmpty() &&
                   m_doneFlowScheduler.SkillQueueIsEmpty();
        }
    }

    private Flow SelectFlow()
    {
        // 우선도 시스템 들어가면 변경되어야함
        if (!m_systemFlowScheduler.SkillQueueIsEmpty())
            return m_systemFlowScheduler.GetFlow();

        if (!m_counterFlowScheduler.SkillQueueIsEmpty())
            return m_counterFlowScheduler.GetFlow();

        if (!m_skillReservationFlowScheduler.SkillQueueIsEmpty())
            return m_skillReservationFlowScheduler.GetFlow();
        // 여기까지가 간섭 플로우 스케쥴러

        if (!m_reservationFlowScheduler.SkillQueueIsEmpty())
            return m_reservationFlowScheduler.GetFlow();
        return null;
    }

    public IEnumerator FlowProcess()
    {
        if (m_waitingDeathPresentation != null)
            yield break;

        m_isRunningForLogic = true;

        Flow flow = SelectFlow();

        if (flow != null)
        {
            // Context 간 공유되는 Anchor
            Unit savedAnchorUnit = null;

            // Context 간 공유되는 실제 효과 대상
            List<Unit> savedEffectTargetUnits = new List<Unit>();

            switch (flow.Input)
            {
                case UltimateAbilityFlowInput ultimateInput:
                    {
                        savedAnchorUnit = ultimateInput.SelectUnit;

                        CardUseResult skillResult = new CardUseResult()
                        {
                            Card = ultimateInput.CasterCard
                        };

                        flow.Record(skillResult);

                        m_masterManager.ApplyUseUltimateCard(
                            ultimateInput.CasterCard
                        );

                        break;
                    }

                case CardAbilityFlowInput cardInput:
                    {
                        savedAnchorUnit = cardInput.SelectUnit;

                        CardUseResult result = new CardUseResult()
                        {
                            Card = cardInput.CasterCard
                        };

                        flow.Record(result);

                        // 예약된 에테르 사용 확정 및 Result 생성
                        m_turnManager.CommitReservedAether(
                            flow,
                            cardInput.ReservedAetherCost
                        );

                        m_masterManager.ApplyUseCard(
                            flow,
                            cardInput.CasterCard
                        );

                        break;
                    }

                case UnitDyingFlowInput dyingInput:
                    {
                        if (dyingInput.Victim.IsDead)
                        {
                            m_pendingDeathUnits.Remove(dyingInput.Victim);

                            m_isRunningForLogic = false;
                            yield break;
                        }

                        // 현재 사망 Flow까지는 정상적으로 실행한다.
                        // 이후 신규 Logic Flow 실행은 정지한다.
                        m_waitingDeathPresentation = dyingInput.Victim;
                        m_deathPresentationCompleted = false;

                        break;
                    }

                case TurnEndFlowInput:
                    break;

                case RoundEndFlowInput:
                    break;

                case SystemDrawCardFlowInput:
                    break;
            }

            var contexts = m_contextGenerator.AnalyzeFlow(flow);

            // 플로우 기반 전처리 이벤트 번들 위치

            bool pendingNewGroup = false;

            foreach (var context in contexts)
            {
                if (context is BattleContext bc &&
                    bc.SkillData.PresentationGroupType ==
                        EPresentationGroupType.E_NEW_GROUP)
                {
                    pendingNewGroup = true;
                }

                int resultStartIndex = flow.Collector.ResultCount;

                TargetResolutionProcess(
                    flow,
                    context,
                    ref savedAnchorUnit,
                    savedEffectTargetUnits
                );

                ContextProcessing(flow, context);

                if (context is BattleContext battleContext)
                {
                    flow.Collector.SetSourceSkillID(
                        resultStartIndex,
                        battleContext.SkillData.ID
                    );
                }

                if (pendingNewGroup &&
                    flow.Collector.ResultCount > resultStartIndex)
                {
                    flow.Collector.Results[resultStartIndex]
                        .PresentationGroupType =
                            EPresentationGroupType.E_NEW_GROUP;

                    pendingNewGroup = false;
                }
            }

            // 플로우 기반 후처리 이벤트 번들 위치

            m_flowRecorder.SaveRecord(flow);

            switch (flow.Input)
            {
                case TurnEndFlowInput:
                    m_flowRecorder.OnTurnEnd();
                    break;

                case RoundEndFlowInput:
                    m_flowRecorder.OnRoundEnd();
                    break;
            }

            m_doneFlowScheduler.RegistFlow(flow);

            yield return null;
        }

        m_masterManager.CheckUnitDying();

        m_isRunningForLogic = false;
    }
     
    private IEnumerator PresentationProcess()
    {
        m_isRunningForUI = true;
        Flow flow = m_doneFlowScheduler.GetFlow();
        if (flow != null)
        {

            yield return StartCoroutine(m_UIFacade.Execute(flow));
        }
        m_isRunningForUI = false;
    }

    private bool ContextProcessing(Flow flow, ActionContext context)
    {
        IActionStrategy strategy;
        switch(context)
        {
            case BattleContext battleContext:
                if (m_executeStrategies.TryGetValue(battleContext.SkillData.SkillType, out strategy))
                {
                    return strategy.Execute(flow, battleContext, m_battleFacade);
                }
                break;
            case TurnEndActionContext turnEndActionContext:
                m_executeStrategies[ESkillType.E_TURNEND].Execute(flow, context, m_battleFacade);
                return true;
            case RoundEndActionContext turnEndActionContext:
                m_executeStrategies[ESkillType.E_ROUNDEND].Execute(flow, context, m_battleFacade);
                return true;
            case UnitDyingActionContext unitDyingActionContext:
                m_executeStrategies[ESkillType.E_UNITDYING].Execute(flow, context, m_battleFacade);
                return true;
            case DrawCardActionContext drawCardActionContext:
                m_executeStrategies[ESkillType.E_DRAW].Execute(flow, context, m_battleFacade);
                return true;
        }
        return false;
    }

    public void Execute()
    {
        if (!m_isRunningForLogic)
        {
            // 사망 UI가 완료된 경우 별도 후처리 실행
            if (m_waitingDeathPresentation != null &&
                m_deathPresentationCompleted)
            {
                ProcessUnitDyingCompletion();
            }
            // 사망 UI 대기 중이 아닌 경우 일반 Logic 실행
            else if (m_waitingDeathPresentation == null)
            {
                if (!m_reservationFlowScheduler.SkillQueueIsEmpty() ||
                    !m_skillReservationFlowScheduler.SkillQueueIsEmpty() ||
                    !m_systemFlowScheduler.SkillQueueIsEmpty() ||
                    !m_counterFlowScheduler.SkillQueueIsEmpty())
                {
                    StartCoroutine(FlowProcess());
                }
            }
        }

        if (!m_isRunningForUI)
        {
            if(!m_doneFlowScheduler.SkillQueueIsEmpty())
            {
                StartCoroutine(PresentationProcess());
            }
        }
    }

    private void TargetResolutionProcess(
        Flow flow,
        ActionContext context,
        ref Unit savedAnchorUnit,
        List<Unit> savedEffectTargetUnits)
    {
        if (context is not BattleContext battleContext)
            return;

        if (flow.Input is not CardAbilityFlowInput input)
            return;

        SkillTableData skillData = battleContext.SkillData;

        // =====================================================
        // 0. 현재 Context의 타겟 상태 초기화
        // =====================================================

        battleContext.PresentationTargetUnit = null;
        battleContext.EffectTargetUnits.Clear();

        // =====================================================
        // 1. 현재 Context의 Anchor 계산
        // =====================================================

        Unit contextAnchorUnit = ResolveAnchorTarget(
            input,
            skillData,
            savedAnchorUnit
        );

        // =====================================================
        // 2. 실제 효과 대상 계산
        // =====================================================

        List<Unit> effectTargetUnits = new List<Unit>();

        switch (skillData.TargetResolveMode)
        {
            case ETargetResolveMode.E_NONE:
                {
                    // Anchor가 존재하더라도 실제 효과 대상을
                    // 자동으로 선정하지 않는다.
                    break;
                }

            case ETargetResolveMode.E_GENERATE:
                {
                    effectTargetUnits = ResolveEffectTargetUnits(
                        input,
                        skillData,
                        contextAnchorUnit,
                        savedEffectTargetUnits
                    );

                    break;
                }

            case ETargetResolveMode.E_USESAVED:
                {
                    // 이전에 저장된 실제 효과 대상 재사용
                    effectTargetUnits = savedEffectTargetUnits
                        .Where(unit => unit != null && !unit.IsDead)
                        .Distinct()
                        .ToList();

                    break;
                }

            default:
                {
                    Debug.LogError(
                        "TargetResolveMode 오류 : " +
                        skillData.TargetResolveMode
                    );

                    return;
                }
        }

        // =====================================================
        // 3. 실제 효과 대상 확정
        // =====================================================

        battleContext.EffectTargetUnits.AddRange(
            effectTargetUnits
        );

        // =====================================================
        // 4. 연출 대상 선정
        // =====================================================

        battleContext.PresentationTargetUnit = ResolvePresentationTarget(
            contextAnchorUnit,
            battleContext.EffectTargetUnits
        );

        // =====================================================
        // 5. Anchor 상태 저장
        // =====================================================

        if (skillData.SaveAnchor && contextAnchorUnit != null)
        {
            savedAnchorUnit = contextAnchorUnit;
        }

        // =====================================================
        // 6. 실제 효과 대상 상태 저장
        // =====================================================

        if (skillData.SaveTarget)
        {
            savedEffectTargetUnits.Clear();

            savedEffectTargetUnits.AddRange(
                battleContext.EffectTargetUnits
            );
        }
    }

    private Unit ResolveAnchorTarget(
    CardAbilityFlowInput input,
    SkillTableData skillData,
    Unit savedAnchorUnit)
    {
        switch (skillData.AnchorResolveType)
        {
            case EAnchorResolveType.E_KEEP:
                return savedAnchorUnit;

            case EAnchorResolveType.E_SELECT:
                return input.SelectUnit;

            case EAnchorResolveType.E_SELF:
                return input.CasterUnit;
        }

        // =====================================================
        // E_DEFAULT / E_NEW에서 사용할 후보 진영 결정
        // =====================================================

        bool anchorTargetIsCharacter =
            skillData.ConditionTargetIsAlies
                ? input.CasterUnit.IsCharacter
                : !input.CasterUnit.IsCharacter;

        List<Unit> anchorCandidates = anchorTargetIsCharacter
            ? m_characterManager.AliveUnits
            : m_monsterManager.AliveUnits;

        switch (skillData.AnchorResolveType)
        {
            case EAnchorResolveType.E_DEFAULT:
                {
                    if (anchorCandidates.Count == 0)
                        return null;

                    int randomIndex = UnityEngine.Random.Range(
                        0,
                        anchorCandidates.Count
                    );

                    return anchorCandidates[randomIndex];
                }

            case EAnchorResolveType.E_NEW:
                {
                    Unit newAnchorUnit = null;

                    float conditionValue = skillData.ConditionIsHighest
                        ? float.MinValue
                        : float.MaxValue;

                    foreach (Unit unit in anchorCandidates)
                    {
                        if (unit == null || unit.IsDead)
                            continue;

                        if (!TryGetAnchorStatValue(
                            unit,
                            skillData.ConditionStat,
                            out float currentValue))
                        {
                            Debug.LogError(
                                "Anchor ConditionStat 오류 : " +
                                skillData.ConditionStat
                            );

                            return null;
                        }

                        if (newAnchorUnit == null)
                        {
                            newAnchorUnit = unit;
                            conditionValue = currentValue;
                            continue;
                        }

                        bool isBetter = skillData.ConditionIsHighest
                            ? currentValue > conditionValue
                            : currentValue < conditionValue;

                        if (isBetter)
                        {
                            conditionValue = currentValue;
                            newAnchorUnit = unit;
                        }
                    }

                    return newAnchorUnit;
                }

            default:
                {
                    Debug.LogError(
                        "AnchorResolveType 오류 : " +
                        skillData.AnchorResolveType
                    );

                    return null;
                }
        }
    }

    private bool TryGetAnchorStatValue(
    Unit unit,
    EStatSource statSource,
    out float value)
    {
        value = 0f;

        if (unit == null)
            return false;

        switch (statSource)
        {
            case EStatSource.E_MAXHP:
                value = unit.MaxHealthValue.Now;
                break;

            case EStatSource.E_DEFAULTHP:
                value = unit.MaxHealthValue.Base;
                break;

            case EStatSource.E_LOSTHP:
                value = Mathf.Max(
                    unit.MaxHealthValue.Now - unit.HealthValue.Now,
                    0
                );
                break;

            case EStatSource.E_HP:
                value = unit.HealthValue.Now;
                break;

            case EStatSource.E_DEFAULTATK:
                value = unit.AttackValue.Base;
                break;

            case EStatSource.E_ATK:
                value = unit.AttackValue.Now;
                break;

            case EStatSource.E_DEFAULTDEF:
                value = unit.DefendValue.Base;
                break;

            case EStatSource.E_DEF:
                value = unit.DefendValue.Now;
                break;

            case EStatSource.E_SPEED:
                value = unit.SpeedValue.Now;
                break;

            case EStatSource.E_CRITICALRATE:
                value = unit.CriticalRateValue.Now;
                break;

            case EStatSource.E_CRITICALDAMAGE:
                value = unit.CriticalDamageValue.Now;
                break;

            case EStatSource.E_AETHERRECOVER:
                value = unit.AetherRecoverValue.Now;
                break;

            case EStatSource.E_PENETRATION:
                value = unit.PenetrationRate.Now;
                break;

            case EStatSource.E_SHIELD:
                value = unit.ShieldValue.Now;
                break;

            default:
                return false;
        }

        return true;
    }

    private List<Unit> ResolveEffectTargetUnits(
        CardAbilityFlowInput input,
        SkillTableData skillData,
        Unit anchorUnit,
        List<Unit> savedEffectTargetUnits)
    {
        List<Unit> result = new List<Unit>();

        // 1. Source 계산
        List<Unit> sourceUnits = ResolveTargetRuleSource(
            input,
            skillData,
            anchorUnit,
            savedEffectTargetUnits
        );

        if (sourceUnits == null)
            return result;

        // 2. Source 기준 진영 확인
        if (!TryResolveSourceTeam(
            input,
            skillData,
            anchorUnit,
            sourceUnits,
            out bool sourceIsCharacter))
        {
            return result;
        }

        // TRUE : Source와 동일한 진영
        // FALSE : Source와 반대되는 진영
        bool targetIsCharacter = skillData.TargetTeamScope
            ? sourceIsCharacter
            : !sourceIsCharacter;

        // 3. 대상 후보 생성
        List<Unit> candidates = (
            targetIsCharacter
                ? m_characterManager.AliveUnits
                : m_monsterManager.AliveUnits
        )
        .Where(unit => unit != null && !unit.IsDead)
        .Distinct()
        .ToList();

        // 4. 최대 대상 수 보정
        int targetCount = Mathf.Clamp(
            skillData.TargetCount,
            0,
            candidates.Count
        );

        if (targetCount <= 0)
            return result;

        // 5. 대상 진영에 속하는 유효한 Source만 추출
        sourceUnits = sourceUnits
            .Where(unit =>
                unit != null &&
                candidates.Contains(unit))
            .Distinct()
            .ToList();

        // 6. Operation 적용
        switch (skillData.TargetRuleOperation)
        {
            case ETargetRuleOperation.E_IGNORE:
                {
                    // Source 포함 여부와 관계없이 랜덤 선정
                    result.AddRange(
                        RandomTakeUnits(
                            candidates,
                            targetCount
                        )
                    );

                    break;
                }

            case ETargetRuleOperation.E_INCLUDE:
                {
                    // Source가 최대 대상 수를 초과하는 경우
                    if (sourceUnits.Count >= targetCount)
                    {
                        result.AddRange(
                            RandomTakeUnits(
                                sourceUnits,
                                targetCount
                            )
                        );

                        break;
                    }

                    // Source 우선 포함
                    result.AddRange(sourceUnits);

                    int remainingCount =
                        targetCount - result.Count;

                    // 선정된 Source를 제외한 나머지 후보
                    List<Unit> remainingCandidates = candidates
                        .Where(unit => !result.Contains(unit))
                        .ToList();

                    // 부족한 대상 수 충원
                    result.AddRange(
                        RandomTakeUnits(
                            remainingCandidates,
                            remainingCount
                        )
                    );

                    break;
                }

            case ETargetRuleOperation.E_EXCLUDE:
                {
                    // Source를 제외하고 선정
                    List<Unit> remainingCandidates = candidates
                        .Where(unit => !sourceUnits.Contains(unit))
                        .ToList();

                    result.AddRange(
                        RandomTakeUnits(
                            remainingCandidates,
                            targetCount
                        )
                    );

                    break;
                }

            default:
                {
                    Debug.LogError(
                        $"TargetRuleOperation 오류: " +
                        $"{skillData.TargetRuleOperation}"
                    );

                    break;
                }
        }

        return result;
    }

    private List<Unit> ResolveTargetRuleSource(
    CardAbilityFlowInput input,
    SkillTableData skillData,
    Unit anchorUnit,
    List<Unit> savedEffectTargetUnits)
    {
        List<Unit> sourceUnits = new List<Unit>();

        switch (skillData.TargetRuleSource)
        {
            // =================================================
            // 최초 선택 대상
            // =================================================

            case ETargetRuleSource.E_SELECT:
                {
                    if (input.SelectUnit != null)
                    {
                        sourceUnits.Add(input.SelectUnit);
                    }

                    break;
                }

            // =================================================
            // 시전자 자신
            // =================================================

            case ETargetRuleSource.E_CASTER:
                {
                    if (input.CasterUnit != null)
                    {
                        sourceUnits.Add(input.CasterUnit);
                    }

                    break;
                }

            // =================================================
            // 현재 Context의 Anchor
            // =================================================

            case ETargetRuleSource.E_ANCHOR:
                {
                    if (anchorUnit != null)
                    {
                        sourceUnits.Add(anchorUnit);
                    }

                    break;
                }

            // =================================================
            // 이전 Context에서 저장한 실제 효과 대상
            // =================================================

            case ETargetRuleSource.E_SAVED_TARGETS:
                {
                    sourceUnits.AddRange(
                        savedEffectTargetUnits
                    );

                    break;
                }

            // =================================================
            // Anchor의 양옆에 위치한 유닛
            // Anchor 자신은 포함하지 않는다.
            // =================================================

            case ETargetRuleSource.E_ANCHOR_ADJACENT:
                {
                    if (anchorUnit == null)
                        break;

                    int position = anchorUnit.Position;

                    bool isCharacter = anchorUnit.IsCharacter;

                    Unit rightTarget = isCharacter
                        ? m_characterManager.UnitByPosition(position + 1)
                        : m_monsterManager.UnitByPosition(position + 1);

                    Unit leftTarget = isCharacter
                        ? m_characterManager.UnitByPosition(position - 1)
                        : m_monsterManager.UnitByPosition(position - 1);

                    if (rightTarget != null)
                    {
                        sourceUnits.Add(rightTarget);
                    }

                    if (leftTarget != null)
                    {
                        sourceUnits.Add(leftTarget);
                    }

                    break;
                }

            // =================================================
            // Anchor의 뒤쪽 TargetRange 범위에 속하는 유닛
            // Anchor 자신은 포함하지 않는다.
            // =================================================

            case ETargetRuleSource.E_ANCHOR_BEHIND:
                {
                    if (anchorUnit == null)
                        break;

                    int range = Mathf.Max(
                        skillData.TargetRange,
                        0
                    );

                    int anchorPosition = anchorUnit.Position;

                    List<Unit> anchorTeamUnits =
                        anchorUnit.IsCharacter
                            ? m_characterManager.AliveUnits
                            : m_monsterManager.AliveUnits;

                    foreach (Unit unit in anchorTeamUnits)
                    {
                        if (unit == null || unit.IsDead)
                            continue;

                        int distance = unit.Position - anchorPosition;

                        if (distance > 0 && distance <= range)
                        {
                            sourceUnits.Add(unit);
                        }
                    }

                    sourceUnits = sourceUnits
                        .OrderBy(unit => unit.Position)
                        .ToList();

                    break;
                }

            default:
                {
                    Debug.LogError(
                        "TargetRuleSource 오류 : " +
                        skillData.TargetRuleSource
                    );

                    return null;
                }
        }

        return sourceUnits;
    }

    private List<Unit> RandomTakeUnits(
    List<Unit> candidates,
    int targetCount)
    {
        List<Unit> result = new List<Unit>();

        if (candidates == null ||
            candidates.Count == 0 ||
            targetCount <= 0)
        {
            return result;
        }

        // 원본 리스트를 수정하지 않기 위해 복사
        List<Unit> selectableUnits = candidates
            .Where(unit => unit != null && !unit.IsDead)
            .Distinct()
            .ToList();

        int count = Mathf.Min(
            targetCount,
            selectableUnits.Count
        );

        while (result.Count < count &&
               selectableUnits.Count > 0)
        {
            int randomIndex = UnityEngine.Random.Range(
                0,
                selectableUnits.Count
            );

            Unit selectedUnit =
                selectableUnits[randomIndex];

            selectableUnits.RemoveAt(randomIndex);

            result.Add(selectedUnit);
        }

        return result;
    }

    private Unit ResolvePresentationTarget(
    Unit anchorUnit,
    List<Unit> effectTargetUnits)
    {
        if (effectTargetUnits == null ||
            effectTargetUnits.Count == 0)
        {
            return null;
        }

        // Anchor가 실제 효과 대상에도 포함되어 있다면
        // Anchor를 우선적인 연출 대상으로 사용
        if (anchorUnit != null &&
            !anchorUnit.IsDead &&
            effectTargetUnits.Contains(anchorUnit))
        {
            return anchorUnit;
        }

        // 그렇지 않다면 실제 효과 대상 중 첫 유닛 사용
        foreach (Unit unit in effectTargetUnits)
        {
            if (unit != null && !unit.IsDead)
            {
                return unit;
            }
        }

        return null;
    }

    private bool TryResolveSourceTeam(
    CardAbilityFlowInput input,
    SkillTableData skillData,
    Unit anchorUnit,
    List<Unit> sourceUnits,
    out bool sourceIsCharacter)
    {
        sourceIsCharacter = false;

        Unit referenceUnit = null;

        switch (skillData.TargetRuleSource)
        {
            case ETargetRuleSource.E_SELECT:
                referenceUnit = input.SelectUnit;
                break;

            case ETargetRuleSource.E_CASTER:
                referenceUnit = input.CasterUnit;
                break;

            case ETargetRuleSource.E_ANCHOR:
            case ETargetRuleSource.E_ANCHOR_ADJACENT:
            case ETargetRuleSource.E_ANCHOR_BEHIND:
                referenceUnit = anchorUnit;
                break;

            case ETargetRuleSource.E_SAVED_TARGETS:
                referenceUnit = sourceUnits.FirstOrDefault(
                    unit => unit != null
                );

                if (referenceUnit == null)
                    return false;

                // 저장된 대상의 진영이 서로 다르면
                // 하나의 기준 진영을 확정할 수 없음
                if (sourceUnits.Any(unit =>
                    unit != null &&
                    unit.IsCharacter != referenceUnit.IsCharacter))
                {
                    Debug.LogError(
                        "Saved targets contain different teams."
                    );

                    return false;
                }

                break;

            default:
                return false;
        }

        if (referenceUnit == null)
            return false;

        sourceIsCharacter = referenceUnit.IsCharacter;

        return true;
    }

    /*=============================================================================*/
    
    public override void UnitDying(Flow flow)
    {

    }

    private void ProcessUnitDyingCompletion()
    {
        Unit victim = m_waitingDeathPresentation;

        m_pendingDeathUnits.Remove(victim);

        m_deathPresentationCompleted = false;

        // 동시에 사망한 다른 유닛이 존재한다면
        // 해당 사망 Flow 및 UI부터 처리한다.
        if (m_pendingDeathUnits.Count > 0)
        {
            m_waitingDeathPresentation = null;
            return;
        }

        // 모든 사망 UI가 완료되었으므로
        // 예약 취소 프로세스를 실행한다.
        ProcessReservationCancel();

        // 예약 취소 및 환급 이후 강제 턴 종료 요청
        m_masterManager.RequestForcedSetTurn();

        // Logic Flow 실행 재개
        m_waitingDeathPresentation = null;
    }

    private void ProcessReservationCancel()
    {
        Flow cancelFlow = new Flow(
            new ReservationCancelFlowInput()
        );

        ReservedCardCancelResult result =
            new ReservedCardCancelResult();

        int refundAmount = 0;

        // =====================================================
        // 1. 일반 카드 예약 및 기존 턴 종료 예약 제거
        // =====================================================

        List<Flow> cancelledReservations =
            m_reservationFlowScheduler.RemoveFlows(
                flow => flow.Input is CardAbilityFlowInput ||
                        flow.Input is TurnEndFlowInput
            );

        foreach (Flow cancelledFlow in cancelledReservations)
        {
            if (cancelledFlow.Input is CardAbilityFlowInput cardInput)
            {
                refundAmount += cardInput.ReservedAetherCost;

                result.CancelledFlowIDs.Add(cancelledFlow.ID);
                result.CancelledCards.Add(cardInput.CasterCard);

                // 예약 시 손패에서 제거되었던 카드 정리
                m_masterManager.DiscardCard(
                    cardInput.CasterCard
                );
            }
        }

        // =====================================================
        // 2. 궁극기 예약 제거
        // =====================================================

        List<Flow> cancelledSkillReservations =
            m_skillReservationFlowScheduler.RemoveFlows(
                flow => true
            );

        foreach (Flow cancelledFlow in cancelledSkillReservations)
        {
            if (cancelledFlow.Input is UltimateAbilityFlowInput skillInput)
            {
                result.CancelledFlowIDs.Add(cancelledFlow.ID);
                result.CancelledCards.Add(skillInput.CasterCard);
            }
        }

        // =====================================================
        // 3. 반격 예약 제거
        // =====================================================

        List<Flow> cancelledCounterReservations =
            m_counterFlowScheduler.RemoveFlows(
                flow => true
            );

        foreach (Flow cancelledFlow in cancelledCounterReservations)
        {
            if (cancelledFlow.Input is CardAbilityFlowInput cardInput)
            {
                result.CancelledFlowIDs.Add(cancelledFlow.ID);
                result.CancelledCards.Add(cardInput.CasterCard);
            }
        }

        // =====================================================
        // 4. 에테르 일괄 환급
        // =====================================================

        result.RefundedAether =
            m_turnManager.RefundReservedAether(refundAmount);

        // =====================================================
        // 5. Result 기록
        // =====================================================

        cancelFlow.Record(result);

        // =====================================================
        // 6. Flow 기록 및 Presentation 예약
        // =====================================================

        m_flowRecorder.SaveRecord(cancelFlow);

        m_doneFlowScheduler.RegistFlow(cancelFlow);
    }

    public void NotifyUnitDyingUICompleted(Unit victim)
    {
        if (m_waitingDeathPresentation != victim)
            return;

        m_deathPresentationCompleted = true;
    }

    public bool RegistUltimateCardAbilityFlow(Card card, Unit unit)
    {
        Flow f = new Flow(new UltimateAbilityFlowInput(card.Unit, card, unit));

        if (card.CardData.ID <= 999)
        {
            m_skillReservationFlowScheduler.RegistFlow(f);
            return true;
        }
        return false;
    }

    public bool RegistCardAbilityFlow(Card card, Unit unit)
    {
        if (m_turnManager.IsTurnInputLocked) return false;

        Flow f = new Flow(new CardAbilityFlowInput(card.Unit, card, unit));

        if (card.CardData.ID > 999)
        {
            m_reservationFlowScheduler.RegistFlow(f);
        }
        else return false;
        return true;
    }

    public void RegistUnitDyingInFlow(Unit victim)
    {
        if (victim == null || victim.IsDead)
            return;

        if (!m_pendingDeathUnits.Add(victim))
            return;

        Flow f = new Flow(new UnitDyingFlowInput(victim));

        m_systemFlowScheduler.RegistFlow(f);
    }

    public void RegistSetTurnEventFlow()
    {
        Flow f = new Flow(new TurnEndFlowInput(m_turnManager.CurrentTurnUnit));

        m_reservationFlowScheduler.RegistFlow(f);
    }

    public void RegistSetRoundEventFlow()
    {
        Flow f = new Flow(new RoundEndFlowInput());
        m_reservationFlowScheduler.RegistFlow(f);
    }

    public void RegistSystemEventFlow()
    {
        //시스템, 룰 마스터, 오파츠, 플레이어 스킬 에 의한 간섭
    }

    public override void OnTurnEnd(Flow flow)
    {
    }

    public override void OnRoundEnd(Flow flow)
    {
    }
}
