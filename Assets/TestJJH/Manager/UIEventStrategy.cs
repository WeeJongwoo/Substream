using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public abstract class UIEventStrategy
{
    protected UIFacade Facade;
    public abstract IEnumerator Execute(ContextResult contextResult);
}



class UIDefaultEvent : UIEventStrategy
{
    public UIDefaultEvent(UIFacade facade)
    {
        Facade = facade;
    }

    public override IEnumerator Execute(ContextResult contextResult)
    {
        Debug.Log("UI디폴트 이벤트 실행");
        yield return null;
    }
}

class UIUseCardEvent : UIEventStrategy
{
    public UIUseCardEvent(UIFacade facade)
    {
        Facade = facade;
    }

    public override IEnumerator Execute(ContextResult contextResult)
    {
        var result = contextResult as CardUseResult;

        yield return Facade.FlowScheduleUIManager.StartCardUse(result.Card);
    }
}

class UIUnitAnimEvent : UIEventStrategy
{ 
    public UIUnitAnimEvent(UIFacade facade)
    {
        Facade = facade;
    }

    public override IEnumerator Execute(ContextResult contextResult)
    {
        var result =  contextResult as UnitAnimationResult;

        switch (result.PresentationType)
        {
            case EPresentationType.E_DEFAULT:
                break;
            case EPresentationType.E_UNITANIM1:
                if (result.Unit.IsCharacter)
                {
                    yield return Facade.CharacterUIManager.UnitAnim(result.Unit, result.Unit.UnitAnim1, result.Target);
                }
                else
                {
                    yield return Facade.MonsterUIManager.UnitAnim(result.Unit, result.Unit.UnitAnim1, result.Target);
                }
                break;
            case EPresentationType.E_UNITANIM2:
                if (result.Unit.IsCharacter)
                {
                    yield return Facade.CharacterUIManager.UnitAnim(result.Unit, result.Unit.UnitAnim2, result.Target);
                }
                else
                {
                    yield return Facade.MonsterUIManager.UnitAnim(result.Unit, result.Unit.UnitAnim2, result.Target);
                }
                break;
            case EPresentationType.E_SPECIAL:
                if (result.Unit.IsCharacter)
                {
                    yield return Facade.CharacterUIManager.UnitAnim(result.Unit, EUnitAnimType.E_SPECIAL, result.Target);
                }
                else
                {
                    yield return Facade.MonsterUIManager.UnitAnim(result.Unit, EUnitAnimType.E_SPECIAL, result.Target);
                }
                break;
        }
    }
}

class UIChangeAboutHPSlider : UIEventStrategy
{
    public UIChangeAboutHPSlider(UIFacade facade)
    {
        Facade = facade;
    }

    public override IEnumerator Execute(ContextResult contextResult)
    {
        var result = contextResult as ChangeAboutHPSlider;

        if (result.Target.IsCharacter)
        {
            yield return Facade.CharacterUIManager.HPSliderChangeEvent(result.Target, result.HealthBarState);
        }
        else
        {
            yield return Facade.MonsterUIManager.HPSliderChangeEvent(result.Target, result.HealthBarState);
        }
    }
}

class UIChangeMaxHPEvent : UIEventStrategy
{
    public UIChangeMaxHPEvent(UIFacade facade)
    {
        Facade = facade;
    }

    public override IEnumerator Execute(ContextResult contextResult)
    {
        var result = contextResult as ChangeMaxHPResult;

        if (result.Target.IsCharacter)
        {
            //yield return Facade.CharacterUIManager.StartMaxHPChangeEvent(result.Target, result.ChangeType, result.ChangeSource, (int)result.Amount);
        }
        else
        {
            //yield return Facade.MonsterUIManager.StartMaxHPChangeEvent(result.Target, result.ChangeType, result.ChangeSource, result.PreviousAmount, result.CurrentAmount, (int)result.Amount);
        }
        yield break;
    }
}

class UIChangeHPEvent : UIEventStrategy
{
    public UIChangeHPEvent(UIFacade facade)
    {
        Facade = facade;
    }

    public override IEnumerator Execute(ContextResult contextResult)
    {
        var result = contextResult as ChangeHPResult;

        if (result.Target.IsCharacter)
        {
             yield return Facade.CharacterUIManager.StartHPChangeEvent(result.Target, result.ChangeType, result.ChangeSource, (int)result.Amount);
        }
        else
        {
            yield return Facade.MonsterUIManager.StartHPChangeEvent(result.Target, result.ChangeType, result.ChangeSource, (int)result.Amount);
        }
        yield break;    
    }
}

class UIChangeShieldEvent : UIEventStrategy
{
    public UIChangeShieldEvent(UIFacade facade)
    {
        Facade = facade;
    }

    public override IEnumerator Execute(ContextResult contextResult)
    {
        var result = contextResult as ChangeShieldResult;
        if (result.Target.IsCharacter)
        {
            Facade.CharacterUIManager.StartShieldChangeEvent(result.Target, result.ChangeType, result.ChangeSource, (int)result.Amount);
        }
        else
        {
            Facade.MonsterUIManager.StartShieldChangeEvent(result.Target, result.ChangeType, result.ChangeSource, (int)result.Amount);
        }
        yield break;
    }
}

class UIChangeStackEvent : UIEventStrategy
{
    public UIChangeStackEvent(UIFacade facade)
    {
        Facade = facade;
    }

    public override IEnumerator Execute(ContextResult contextResult)
    {
        var result = contextResult as ChangeStackResult;
        if (result.IsNew)
        {
            if (result.Target.IsCharacter)
            {
                yield return Facade.CharacterUIManager.NewStack(result.Target, result.StatusType, result.Stack);
            }
            else
            {
                yield return Facade.MonsterUIManager.NewStack(result.Target, result.StatusType, result.Stack);
            }
        }
        else
        {
            if (result.Target.IsCharacter)
            {
                yield return Facade.CharacterUIManager.ChangeStack(result.Target, result.StatusType, result.Stack);
            }
            else
            {
                yield return Facade.MonsterUIManager.ChangeStack(result.Target, result.StatusType, result.Stack);
            }
        }
        yield break;
    }
}

class UIChangeAetherTextEvent : UIEventStrategy
{
    public UIChangeAetherTextEvent(UIFacade facade)
    {
        Facade = facade;
    }

    public override IEnumerator Execute(ContextResult contextResult)
    {
        var result = contextResult as ChangeAboutAetherText;

        yield return Facade.TurnUIManager.ChangeAetherInfo(
            result.ChangePossessed,
            result.ChangeMax,
            result.PossessedPrevious, result.PossessedCurrent,
            result.MaxPrevious, result.MaxCurrent
            );
    }
}


class UIChangeAetherEvent : UIEventStrategy
{
    public UIChangeAetherEvent(UIFacade facade)
    {
        Facade = facade;
    }

    public override IEnumerator Execute(ContextResult contextResult)
    {
        var result = contextResult as ChangeAetherResult;

        yield return null; //  Facade.TurnUIManager.ChangeAetherInfo(result); 
    }
}











class UIDrawCardEvent : UIEventStrategy
{
    public UIDrawCardEvent(UIFacade facade)
    {
        Facade = facade;
    }

    public override IEnumerator Execute(ContextResult contextResult)
    {
        var result = contextResult as CardDrawResult;
        
        yield return Facade.CardUIManager.DrawNewHandCard(result.Drawer, result.Cards);
    }
}

class UIReservedCardCancel : UIEventStrategy
{
    public UIReservedCardCancel(UIFacade facade)
    {
        Facade = facade;
    }

    public override IEnumerator Execute(
        ContextResult contextResult)
    {
        var result = contextResult as ReservedCardCancelResult;

        yield return Facade.FlowScheduleUIManager.CancelReservation(result.CancelledCards);

        if (result.RefundedAether > 0)
        {
            Facade.TurnUIManager.RefreshAvailableAether();
        }

        Facade.CardUIManager.DeckAndGraveyardGridUpdate();
    }
}

class UIUnitDeathEvent : UIEventStrategy
{
    public UIUnitDeathEvent(UIFacade facade)
    {
        Facade = facade;
    }

    public override IEnumerator Execute(
        ContextResult contextResult)
    {
        var result = contextResult as UnitDyingResult;

        yield return Facade.MasterManager.ApplyUIUnitDying(
            result.Victim
        );
    }
}

class UITurnEndEvent : UIEventStrategy
{
    public UITurnEndEvent(UIFacade facade)
    {
        Facade = facade;
    }
    public override IEnumerator Execute(ContextResult contextResult)
    {
        yield return null;
        Facade.MasterManager.ApplyUISetTurn();
    }
}

class UIRoundEndEvent : UIEventStrategy
{
    public UIRoundEndEvent(UIFacade facade)
    {
        Facade = facade;
    }
    public override IEnumerator Execute(ContextResult contextResult)
    {
        yield return null;
        Facade.MasterManager.ApplyUISetRound();
    }
}

class UIPausaeEvent : UIEventStrategy
{
    public UIPausaeEvent(UIFacade facade)
    {
        Facade = facade;
    }
    public override IEnumerator Execute(ContextResult contextResult)
    {
        var result = contextResult as PauseResult;
        yield return null;
    }
}

