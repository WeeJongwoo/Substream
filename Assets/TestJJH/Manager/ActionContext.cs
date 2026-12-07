using System.Collections;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;


public static class ContextIdGenerator
{
    private static int _id = 0;

    /// <summary>
    /// 전역 고유 ID를 발행한다. (Thread-Safe)
    /// </summary>
    public static int Next()
    {
        return Interlocked.Increment(ref _id);
    }

    /// <summary>
    /// 필요 시 초기화 (테스트/리플레이 용)
    /// </summary>
    public static void Reset(int start = 0)
    {
        Interlocked.Exchange(ref _id, start);
    }
}

public abstract class ActionContext
{
    public bool IsDone;

    public readonly int ID;

    public ActionContext()
    {
        IsDone = false;
        ID = ContextIdGenerator.Next();
    }
}

public class BattleContext : ActionContext
{
    public SkillTableData SkillData;
    
    public bool IsCritical;

    // 연출상 공격 또는 이동 대상
    public Unit PresentationTargetUnit;

    // 스킬 효과를 적용할 대상 전체
    public List<Unit> EffectTargetUnits;

    public BattleContext() : base()
    {
        EffectTargetUnits = new List<Unit>();
    }
}

public class TurnEndActionContext : ActionContext
{
    public TurnEndActionContext() : base()
    {
    }
}

public class RoundEndActionContext : ActionContext
{
    public RoundEndActionContext() : base()
    {
    }
}

public class UnitDyingActionContext : ActionContext
{
    public Unit Victim;
    public UnitDyingActionContext() : base()
    {

    }
}

public class DrawCardActionContext : ActionContext
{
    public int Amount;
    public DrawCardActionContext() : base()
    {
    }
}