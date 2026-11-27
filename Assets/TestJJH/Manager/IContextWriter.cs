using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Windows;

class ContextWriterFactory
{
    private Dictionary<Type, IContextWriter> _writers;

    public ContextWriterFactory()
    {
        _writers = new Dictionary<Type, IContextWriter>
        {
            { typeof(BattleContext), new BattleContextWriter() },
            { typeof(TurnEndActionContext), new TurnEndContextWriter() },
            { typeof(RoundEndActionContext), new RoundEndContextWriter() },
            { typeof(UnitDyingActionContext), new UnitDyingContextWriter() },
            { typeof(DrawCardActionContext), new DrawCardContextWriter() },
        };
    }

    public void Write(Flow flow, ActionContext context)
    {
        _writers[context.GetType()].WriteContext(flow, context);
    }
}

interface IContextWriter
{
    void WriteContext(Flow flow, ActionContext context);
}

class BattleContextWriter : IContextWriter
{
    public void WriteContext(Flow flow, ActionContext context)
    {
        var ctx = context as BattleContext;

        float CriticalTriggerRate = ((CardAbilityFlowInput)(flow.Input)).CasterUnit.CriticalRateValue.Now;
        ctx.IsCritical = (UnityEngine.Random.Range(0, 100) < (CriticalTriggerRate * 100));
    }
}

class TurnEndContextWriter : IContextWriter
{
    public void WriteContext(Flow flow, ActionContext context)
    {
        // 턴 종료 시 필요한 값 세팅
        var ctx = context as TurnEndActionContext;

    }
}

class RoundEndContextWriter : IContextWriter
{
    public void WriteContext(Flow flow, ActionContext context)
    {
        var ctx = context as RoundEndActionContext;
    }
}

class UnitDyingContextWriter : IContextWriter
{
    public void WriteContext(Flow flow, ActionContext context)
    {
        var ctx = context as UnitDyingActionContext;

        ctx.Victim = ((UnitDyingFlowInput)(flow.Input)).Victim;
    }
}

class DrawCardContextWriter : IContextWriter
{
    public void WriteContext(Flow flow, ActionContext context)
    {
        var ctx = context as DrawCardActionContext;

        var CasterUnit = ((SystemDrawCardFlowInput)(flow.Input)).CasterUnit;

        // Caster 드로우시 특수능력 후처리 세팅
        // 현재는 없음
    }
}