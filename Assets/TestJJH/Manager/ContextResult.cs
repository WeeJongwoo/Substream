using System.Collections;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;

public static class ResultIdGenerator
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


public enum EResultType
{
    E_DEFAULT = 0,

    // 유닛 행동
    E_UNITANIMATION,

    // 수치 변화
    E_CHANGEHP,
    E_CHANGEMAXHP,
    E_CHANGESHIELD,
    E_CHANGESTACK,
    E_CHANGEAETHER,

    // 카드 관련
    E_CARDDRAW,
    E_CARDDISCARD,
    E_CARDUSE,
    E_RESERVEDCARDCANCEL,

    // 시스템
    E_CHANGEHPSLIDER,
    E_CHANGEAETHERTEXT,
    E_UNITDYING,
    E_TURNEND,
    E_ROUNDEND,
    E_PAUSE,
}

public class ContextResult
{
    public EResultType ResultType;

    public readonly int ID;

    public int SourceSkillID;
    public int SourceContextID;
    public EPresentationGroupType PresentationGroupType;

    public ContextResult(EResultType resultType)
    {
        ResultType = resultType;
        ID = ResultIdGenerator.Next();
        PresentationGroupType = EPresentationGroupType.E_MERGE_PREVIOUS;
    }
}

public class CardUseResult : ContextResult
{
    public Card Card;

    public CardUseResult() : base(EResultType.E_CARDUSE)
    {

    }
}


public class UnitAnimationResult : ContextResult
{
    public Unit Unit;
    public EPresentationType PresentationType;
    public Unit Target;

    public UnitAnimationResult() : base(EResultType.E_UNITANIMATION)
    {

    }
}

public enum EChangeType
{
    Remove,
    Add,
    Adjust,
    Broken
}

public enum EChangeSource
{
    Card,
    Overload,
    Bleed,
    Shock,
    System,
    Self
}


public class ChangeHPResult : ContextResult
{
    /// <summary>
    /// 대상
    /// 체력 변경 상황 유형
    /// 공격 종류(안쓸듯)
    /// 체력 변경 수치
    /// 오버된 수치
    /// </summary>
    public Unit Target;

    public EChangeType ChangeType;
    public EChangeSource ChangeSource;

    public float CurrentAmount; // 감소 후 현재 체력
    public float Amount; // 피해량

    public ChangeHPResult() : base(EResultType.E_CHANGEHP)
    {

    }
}

public class ChangeAboutHPSlider : ContextResult
{
    public Unit Target;

    public HealthBarState HealthBarState;

    public ChangeAboutHPSlider() : base(EResultType.E_CHANGEHPSLIDER)
    {

    }
}

public class ChangeMaxHPResult : ContextResult
{
    /// <summary>
    /// 대상
    /// 체력 변경 상황 유형
    /// 공격 종류(안쓸듯)
    /// 체력 변경 수치
    /// 오버된 수치
    /// </summary>
    public Unit Target;

    public EChangeType ChangeType;
    public EChangeSource ChangeSource;

    public float CurrentAmount; // 최대 체력 감소 후 수치
    public float Amount; // 그로 인해 감소한 현재 체력

    public ChangeMaxHPResult() : base(EResultType.E_CHANGEMAXHP)
    {

    }
}


public class ChangeShieldResult : ContextResult
{
    public Unit Target;

    public EChangeType ChangeType;
    public EChangeSource ChangeSource;

    public float CurrentAmount; // 최대 체력 감소 후 수치
    public float Amount;

    public ChangeShieldResult() : base(EResultType.E_CHANGESHIELD)
    {

    }
}

public class ChangeStackResult : ContextResult
{
    public Unit Target;
    public EStatusEffectType StatusType;
    public int Stack;

    public bool IsNew;

    public ChangeStackResult() : base(EResultType.E_CHANGESTACK)
    {
        
    }
}

public class ChangeAboutAetherText : ContextResult
{
    public bool ChangePossessed;
    public bool ChangeMax;

    public int PossessedPrevious;
    public int PossessedCurrent;
    public int MaxPrevious;
    public int MaxCurrent;

    public ChangeAboutAetherText() : base(EResultType.E_CHANGEAETHERTEXT)
    {

    }
}

public class ChangeAetherResult : ContextResult
{
    public bool IsMax;
    public int Previous;
    public int Amount;
    public int Current;

    public ChangeAetherResult() : base(EResultType.E_CHANGEAETHER)
    {

    }
}


public class CardDrawResult : ContextResult
{
    public List<Card> Cards;
    public Unit Drawer;

    public CardDrawResult() : base(EResultType.E_CARDDRAW)
    {
        Cards = new List<Card>();
    }
}



public class UnitDyingResult : ContextResult
{
    public Unit Victim;

    public UnitDyingResult() : base(EResultType.E_UNITDYING)
    {

    }
}

public class TurnEndResult : ContextResult
{
    public TurnEndResult() : base(EResultType.E_TURNEND)
    {

    }
}

public class RoundEndResult : ContextResult
{
    public int round;

    public RoundEndResult() : base(EResultType.E_ROUNDEND)
    {

    }
}

public class PauseResult : ContextResult
{
    public bool IsPause;

    public PauseResult() : base(EResultType.E_PAUSE)
    {

    }
}

public class ReservedCardCancelResult : ContextResult
{
    public List<int> CancelledFlowIDs = new();
    public List<Card> CancelledCards = new();

    // 취소된 카드들로부터 반환받은 에테르
    public int RefundedAether;

    public ReservedCardCancelResult()
        : base(EResultType.E_RESERVEDCARDCANCEL)
    {
    }
}