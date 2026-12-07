using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.TextCore.Text;
using static UnityEngine.UI.CanvasScaler;

[System.Serializable]
public class Modifie
{
    public int RoundDuration;
    public int TurnDuration;
    public int Amount;

    public void SetTurn()
    {
        if (RoundDuration > 0) return;

        if (TurnDuration > 0)
            TurnDuration--;
    }

    public void SetRound()
    {
        if (RoundDuration > 0)
            RoundDuration--;
    }

    public bool IsExpired =>
        TurnDuration <= 0 && RoundDuration <= 0;
}

public class TurnManager : BaseSystem
{
    private CharacterManager m_characterManager;
    private MonsterManager m_monsterManager;

    private int m_roundCount;
    [SerializeField]
    private int m_currentAetherCount;
    [SerializeField]
    private int m_MaxAetherCount;

    [SerializeField]
    private int m_battleAddModifieAetherCount;
    [SerializeField]
    private List<Modifie> m_aetherModifiers; 

    private LinkedList<Unit> m_unitFlow;
    private Unit m_currentTurnUnit;
    private Dictionary<Unit, int> m_unitTurnRecorder;

    private bool m_turnInputLock;

    private int m_currentTurnID;

    private int m_reservedAetherCount;

    public int CurrentAetherForPresentation =>
        m_currentAetherCount + m_reservedAetherCount;
    
    private bool m_deathTransitionInputLock;

    public void SetDeathTransitionInputLock(bool value)
    {
        m_deathTransitionInputLock = value;
    }

    public int CurrentTurnID
    {
        get { return m_currentTurnID; }
    }

    public bool IsTurnInputLocked
    {
        get
        {
            return m_turnInputLock ||
                   m_deathTransitionInputLock;
        }
    }

    public void NotifyCurrentTurn()
    {
        if (m_currentTurnUnit == null ||
            m_currentTurnUnit.IsDead)
        {
            return;
        }

        if (!m_currentTurnUnit.IsCharacter)
        {
            m_masterManager.WakeMonsterAI(
                m_currentTurnUnit
            );
        }
    }

    public void TurnInputLockOn()
    {
        m_turnInputLock = true;
    }

    public void TurnInputLockOff()
    {
        m_turnInputLock = false;
    }

    public int RoundCount
    {
        get { return m_roundCount; }
    }

    public int CurrentAetherCount
    {
        get { return m_currentAetherCount; }
    }

    public int CurrentTurnMaxAetherCount
    {
        get {
            return m_MaxAetherCount
                + m_aetherModifiers.Sum(r => r.Amount)
                + m_battleAddModifieAetherCount; 
        }
    }

    public Unit CurrentTurnUnit
    {
        get { return m_currentTurnUnit; }
    }

    public LinkedList<Unit> Units
    {
        get { return m_unitFlow; }
    }

    private const int AETHERCOUNT = 7;

    private void RecordAetherChange(Flow flow, bool isMax, int previous, int current)
    {
        if (flow == null || previous == current)
            return;

        flow.Record(new ChangeAetherResult
        {
            IsMax = isMax,
            Previous = previous,
            Current = current,
            Amount = current - previous
        });
    }

    public void ExpendModifieAetherCount(Flow flow, int amount, int round, int turn)
    {
        int MaxPrevious = CurrentTurnMaxAetherCount;
        int CurrPrevious = CurrentAetherForPresentation;

        if(amount > 0) m_currentAetherCount += amount;
        Modifie modifie = new Modifie();
        modifie.Amount = amount;
        modifie.RoundDuration = round;
        modifie.TurnDuration = turn;

        m_aetherModifiers.Add(modifie);

        RecordAetherChange(flow, true, MaxPrevious, CurrentTurnMaxAetherCount);
        RecordAetherChange(flow, false, CurrPrevious, CurrentAetherCount);
    }

    public void ExpendBattleModifieAetherCount(Flow flow, int amount)
    {
        int MaxPrevious = CurrentTurnMaxAetherCount;
        int CurrPrevious = CurrentAetherForPresentation;

        m_currentAetherCount += amount;
        m_battleAddModifieAetherCount += amount;

        RecordAetherChange(flow, true, MaxPrevious, CurrentTurnMaxAetherCount);
        RecordAetherChange(flow, false, CurrPrevious, CurrentAetherCount);
    }

    public void RecoverAether(Flow flow, int AetherCount)
    {
        int CurrPrevious = CurrentAetherForPresentation;

        m_currentAetherCount += AetherCount;

        RecordAetherChange(flow, false, CurrPrevious, CurrentAetherForPresentation);
    }

    public bool CanUseAether(int AetherCount)
    {
        if (m_currentAetherCount < AetherCount)
            return false;
        return true;
    }

    public void UseAether(int AetherCount)
    {
        if (AetherCount < 0 ||
            m_currentAetherCount < AetherCount)
            return;

        m_currentAetherCount -= AetherCount;

        m_reservedAetherCount += AetherCount;
    }

    public override void Initialize()
    {
        m_deathTransitionInputLock = false;
        m_turnInputLock = false;
        m_reservedAetherCount = 0;
        m_currentTurnID = 0;
        m_roundCount = 1;
        m_MaxAetherCount = AETHERCOUNT;
        m_currentAetherCount = m_MaxAetherCount;
        m_battleAddModifieAetherCount = 0;
        m_aetherModifiers = new List<Modifie>();
        m_unitFlow = new LinkedList<Unit>();
        m_unitTurnRecorder = new Dictionary<Unit, int>();
    }
    public override void InitializeReference(MasterManager masterManager)
    {
        m_masterManager = masterManager;
        m_characterManager = masterManager.CharacterManager;
        m_monsterManager = masterManager.MonsterManager;
    }

    /// 유닛의 속도 용어 정리
    /// Speed는 기본 속도
    /// UnitSpeed는 인플레이 속도(즉, 가변 가능한 변수)
    /// </summary>
    /// <param name="turnManager"></param>
    /// <param name="characterManager"></param>
    /// <param name="monsterManager"></param>
    public override void DataInitialize()
    {
        m_currentTurnUnit = null;

        if (m_unitFlow == null || m_unitTurnRecorder == null ||
            m_characterManager == null || m_monsterManager == null)
        {
            Debug.LogError("TurnManager 초기화 또는 Manager 참조가 완료되지 않았습니다.");
            m_turnInputLock = true;
            return;
        }

        m_unitFlow.Clear();
        m_unitTurnRecorder.Clear();

        List<Unit> units = new List<Unit>();
        units.AddRange(m_characterManager.Units.Where(unit => unit != null && !unit.IsDead));
        units.AddRange(m_monsterManager.Units.Where(unit => unit != null && !unit.IsDead));

        // 속도가 높을수록 먼저 행동. 동일 속도일 때 Character 우선.
        units.Sort((a, b) =>
        {
            int cmp = b.SpeedValue.Now.CompareTo(a.SpeedValue.Now);
            if (cmp != 0)
                return cmp;

            return b.IsCharacter.CompareTo(a.IsCharacter);
        });

        foreach (Unit unit in units)
        {
            m_unitFlow.AddLast(unit);
            m_unitTurnRecorder.Add(unit, 0);
        }

        if (m_unitFlow.First == null)
        {
            Debug.LogWarning("턴을 시작할 생존 유닛이 없습니다.");
            m_turnInputLock = true;
            return;
        }

        m_currentTurnUnit = m_unitFlow.First.Value;
        m_unitFlow.RemoveFirst();

        m_currentTurnID++;

        m_turnInputLock = false;
    }

    public void CommitReservedAether(Flow flow, int amount)
    {
        if (amount < 0 || m_reservedAetherCount < amount)
        {
            Debug.LogError(
                $"Reserved Aether 오류: {amount}"
            );

            return;
        }

        int previous = CurrentAetherForPresentation;

        m_reservedAetherCount -= amount;

        RecordAetherChange(
            flow,
            false,
            previous,
            CurrentAetherForPresentation
        );
    }

    public override void OnTurnEnd(Flow flow)
    {
        // 재삽입 전에 종료되는 턴의 유닛을 보관한다.
        Unit endedUnit = m_currentTurnUnit;

        // 사망 처리 과정에서 레코더에서 제거되었을 수도 있다.
        if (endedUnit != null && !endedUnit.IsDead &&
            m_unitTurnRecorder != null &&
            m_unitTurnRecorder.TryGetValue(endedUnit, out int turnCount))
        {
            m_unitTurnRecorder[endedUnit] = turnCount + 1;
        }

        if (!ReinsertCurrentUnit(endedUnit))
        {
            // 더 이상 행동할 생존 유닛이 없다.
            m_currentTurnUnit = null;
            m_turnInputLock = true;
            return;
        }

        m_currentTurnUnit = m_unitFlow.First.Value;
        m_unitFlow.RemoveFirst();

        // 신규 턴 ID 발급
        m_currentTurnID++;

        // 에테르 변경 전 연출 기준 수치
        int previousAether = CurrentAetherForPresentation;

        // 기존 에테르 회복 계산 규칙 유지
        int recoverAmount = Mathf.Max(
            0,
            (int)m_currentTurnUnit.AetherRecoverValue.Now
        );

        int empty = Mathf.Max(
            0,
            CurrentTurnMaxAetherCount - m_currentAetherCount
        );

        int normalRecover = Mathf.Min(empty, recoverAmount);
        int overflowRecover = recoverAmount - normalRecover;

        if (m_currentTurnUnit != null &&
            m_currentTurnUnit.IsCharacter)
        {
            m_currentAetherCount = Mathf.Min(
                m_currentAetherCount,
                CurrentTurnMaxAetherCount
            );

            m_currentAetherCount +=
                normalRecover + overflowRecover / 2;

            RecordAetherChange(
                flow,
                false,
                previousAether,
                CurrentAetherForPresentation
            );
        }

        // 만료된 턴 Modifier 반영 및 최대 에테르 변경 기록
        int previousMaxAether = CurrentTurnMaxAetherCount;

        UpdateAetherModifiers(false);

        if (previousMaxAether != CurrentTurnMaxAetherCount)
        {
            RecordAetherChange(
                flow,
                true,
                previousMaxAether,
                CurrentTurnMaxAetherCount
            );
        }

        // 라운드 종료 검사
        if (m_unitTurnRecorder != null &&
            m_unitTurnRecorder.Count > 0 &&
            m_unitTurnRecorder.All(entry => entry.Value > 0))
        {
            Debug.Log("라운드 종료 요청");
            m_masterManager.RequestSetRound();
        }
        else
        {
            m_turnInputLock = false;
        }

        // 몬스터 턴이라면 AI 활성화
        NotifyCurrentTurn();
    }

    public override void OnRoundEnd(Flow flow)
    {
        m_roundCount++;
        m_battleAddModifieAetherCount++;

        // 만료된 라운드 Modifier를 먼저 반영하고 최대 에테르 변경을 기록한다.
        int previousMaxAether = CurrentTurnMaxAetherCount;
        UpdateAetherModifiers(false);
        if (previousMaxAether != CurrentTurnMaxAetherCount)
        {
            RecordAetherChange(flow, true, previousMaxAether, CurrentTurnMaxAetherCount);
        }

        flow.Record(new RoundEndResult
        {
            round = m_roundCount
        });

        if (m_unitTurnRecorder != null)
        {
            foreach (Unit unit in m_unitTurnRecorder.Keys.ToList())
            {
                m_unitTurnRecorder[unit] = 0;
            }
        }

        m_turnInputLock = false;
    }

    public override void Synchronization()
    {

    }

    public override void UnitDying(Flow flow)
    {
        UnitDyingFlowInput input = (UnitDyingFlowInput)flow.Input;

        LinkedList<Unit> list = new LinkedList<Unit>();
        foreach(var uf in m_unitFlow)
        {
            if (input.Victim != uf) list.AddLast(uf);
            else continue;
        }
        m_unitFlow.Clear();
        m_unitFlow = list;

        m_unitTurnRecorder.Remove(input.Victim);
    }

    private bool ReinsertCurrentUnit(Unit reinsertUnit)
    {
        if (m_unitFlow == null)
        {
            Debug.LogError("Turn Queue가 초기화되지 않았습니다.");
            return false;
        }

        // 사망하거나 null인 유닛은 대기열에서 제외
        List<Unit> units = m_unitFlow
            .Where(u => u != null &&
                        !u.IsDead &&
                        u != m_currentTurnUnit)
            .ToList();

        if (reinsertUnit != null && !reinsertUnit.IsDead)
        {
            const int MIN_SPEED = 6;
            const int SPEED_PER_SLOT = 8;
            const int MIN_POS = 1;

            int speed = (int)reinsertUnit.SpeedValue.Now;

            int advance = Mathf.Max(
                0,
                Mathf.CeilToInt(
                    (speed - MIN_SPEED) / (float)SPEED_PER_SLOT)
            );

            int count = units.Count;

            int pos = Mathf.Clamp(
                count - advance,
                Mathf.Min(MIN_POS, count),
                count
            );

            // 삽입 위치의 기존 유닛과 동일 속도라면
            // 기존 유닛이 먼저 행동하도록 뒤에 삽입
            while (pos < units.Count &&
                   units[pos].SpeedValue.Now
                       .CompareTo(reinsertUnit.SpeedValue.Now) == 0)
            {
                pos++;
            }

            units.Insert(pos, reinsertUnit);
        }

        m_unitFlow.Clear();

        foreach (Unit unit in units)
        {
            m_unitFlow.AddLast(unit);
        }

        return m_unitFlow.First != null;
    }

    private void UpdateAetherModifiers(bool isRound)
    {
        int previousMax = CurrentTurnMaxAetherCount;

        for (int i = m_aetherModifiers.Count - 1; i >= 0; i--)
        {
            Modifie modifier = m_aetherModifiers[i];

            if (isRound)
                modifier.SetRound();
            else
                modifier.SetTurn();

            if (modifier.IsExpired)
                m_aetherModifiers.RemoveAt(i);
        }
    }

    public int RefundReservedAether(int amount)
    {
        if (amount < 0 || m_reservedAetherCount < amount)
        {
            Debug.LogError(
                $"Reserved Aether Refund 오류: {amount}"
            );

            return 0;
        }

        m_reservedAetherCount -= amount;
        m_currentAetherCount += amount;

        return amount;
    }

    public override void Synchronization()
    {

    }

    public override void UnitDying(Unit unit)
    {
        LinkedList<Unit> list = new LinkedList<Unit>();
        foreach(var uf in m_unitFlow)
        {
            if (unit != uf) list.AddLast(uf);
            else continue;
        }
        m_unitFlow.Clear();
        m_unitFlow = list;

        if(m_currentTurnUnit == unit)
        {
            m_masterManager.SetTurn();
        }
    }
}
