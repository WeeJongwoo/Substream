using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public abstract class FlowInput 
{

}

public class CardAbilityFlowInput : FlowInput
{
    public Unit CasterUnit;
    public Card CasterCard;
    public Unit SelectUnit;

    public readonly int ReservedAetherCost;

    public CardAbilityFlowInput(Unit unit, Card card, Unit targetUnit)
    {
        CasterUnit = unit;
        CasterCard = card;
        SelectUnit = targetUnit;

        ReservedAetherCost = card.CardData.Cost;
    }
}

public class UltimateAbilityFlowInput : FlowInput
{
    public Unit CasterUnit;
    public Card CasterCard;
    public Unit SelectUnit;

    public UltimateAbilityFlowInput(Unit unit, Card card, Unit targetUnit)
    {
        CasterUnit = unit;
        CasterCard = card;
        SelectUnit = targetUnit;
    }
}

public class UnitDyingFlowInput : FlowInput
{
    public Unit Victim;

    public UnitDyingFlowInput(Unit victim)
    {
        Victim = victim;    
    }
}

public class TurnEndFlowInput : FlowInput
{
    public Unit CurrentUnit;

    public TurnEndFlowInput(Unit currentUnit)
    {
        CurrentUnit = currentUnit;  
    }
}

public class RoundEndFlowInput : FlowInput
{
    public RoundEndFlowInput()
    {

    }
}

public class SystemDrawCardFlowInput : FlowInput
{
    public Unit CasterUnit;
    public int Amount;
    public SystemDrawCardFlowInput(Unit unit, int amount)
    {
        CasterUnit = unit;
        Amount = amount;    
    }
}

public class ReservationCancelFlowInput : FlowInput
{
    public ReservationCancelFlowInput()
    {

    }
}