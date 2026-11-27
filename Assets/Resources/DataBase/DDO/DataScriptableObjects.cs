using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public abstract class DataScriptableObjects 
{
    public abstract bool TranslateListToDic(int SelectUserID);
    public abstract void TranslateDicToListAtSaveDatas(int SelectUserID);
    public abstract void ClearContainer();
}

[System.Serializable]
public enum ECastingType
{
    E_DEFAULT = 0,
    E_ATTACK,
    E_CASTING
}

[System.Serializable]
public enum EActionCategory
{
    E_NONE = 0,
    E_AETHER,
    E_BLADE,
    E_BLUNT,
    E_SHIELD,
    E_HACK,
    E_DRONE,
    E_ARROW,
    E_FIREARMS,
    E_EXPLOSIVE,
}


[System.Serializable]
public enum ECardRarity
{
    E_NONE = 0,
    E_NORMAL,
    E_RARE,
    E_SUPERRARE
}

public enum ESelectType
{
    E_NONE,
    E_SELECT,
    E_ALLIES,
    E_ENEMY,
    E_SELF,
}

[System.Serializable]
public enum ETargetType
{
    E_NONE,
    E_SELECT,
    E_CASTER,
    E_TARGET,
    E_ALLIES,
    E_ENEMY,
    E_ADJACENT,
    E_CHAINBEHIND,
}

[System.Serializable]
public enum ESkillType
{
    E_DEFAULT = 0,

    E_VARIATION,
    E_DRAW,
    E_STATUSEFFECT,

    E_DAMAGE,
    E_SELFHARM,
    E_BOUNCE,
    E_HEAL,
    E_SHIELD,
    
    //100번부터는 스킬이 아닌 시스템 액션
    E_TURNEND = 100,
    E_ROUNDEND,
    E_UNITDYING,
}

[System.Serializable]
public enum EUnitAnimType
{
    E_DEFAULT,
    E_CASTING,
    E_ATTACK,
    E_SPECIAL
}

[System.Serializable]
public enum EPresentationType
{
    E_DEFAULT = 0,   
    E_UNITANIM1,
    E_UNITANIM2,
    E_SPECIAL,
}

public enum EPresentationGroupType
{
    E_MERGE_PREVIOUS = 0,
    E_NEW_GROUP
}

public enum ETriggerCompareType
{
    E_GREATER,          // >
    E_GREATER_EQUAL,    // >=
    E_LESS,             // <
    E_LESS_EQUAL,       // <=
    E_EQUAL,            // ==
    E_NOT_EQUAL         // !=
}

[System.Serializable]
public enum EStatSource
{
    E_NONE,
    E_FIXED,
    E_MAXAETHER,
    E_AETHER,
    E_MAXSKILLPOINT,
    E_SKILLPOINT,
    E_DECK,
    E_POSITION,
    E_DAMAGED_INFLICTED,
    E_TOTALDAMAGE,

    E_MAXHP,
    E_DEFAULTHP,
    E_LOSTHP,
    E_HP,

    E_DEFAULTATK,
    E_ATK,

    E_DEFAULTDEF,
    E_DEF,

    E_SPEED,

    E_CRITICALRATE,
    E_CRITICALDAMAGE,

    E_AETHERRECOVER,
    E_PENETRATION,
    E_AGGRORATE,
    E_ASSIMILATION,
    E_SHIELD,
}

[System.Serializable]
public enum EValueSource
{
    E_NONE,
    E_FIXED,
    E_MAXAETHER,
    E_AETHER,
    E_MAXSKILLPOINT,
    E_SKILLPOINT,
    E_DECK,
    E_POSITION,
    E_DISTANCE,
    E_DAMAGED_INFLICTED,
    E_TOTALDAMAGE,

    E_MAXHP,
    E_DEFAULTHP,
    E_LOSTHP,
    E_HP,

    E_DEFAULTATK,
    E_ATK,

    E_DEFAULTDEF,
    E_DEF,

    E_SPEED,

    E_CRITICALRATE,
    E_CRITICALDAMAGE,

    E_AETHERRECOVER,
    E_PENETRATION,
    E_AGGRORATE,
    E_SHIELD,

    // 상태이상 관련
    E_BLEED,
    E_SHOCK,
    E_OVERLOAD,
    E_PROVOKE,
}

[System.Serializable]
public enum EScaleApplyType
{
    E_NONE,
    E_FINAL_MULTIPLY,
    E_COEFFICIENT_ADD,
    E_JUST_SCALE,
    E_HITCOUNT_ADD,
    E_BOUNCECOUNT_ADD
}

[System.Serializable]
public enum EStatusEffectType
{
    E_NONE = 0,
    E_BUFF,
    E_DEBUFF,
    E_BLEED,
    E_SHOCK,
    E_OVERLOAD,
    E_PROVOKE,
}

[System.Serializable]
public enum EAnchorResolveType
{
    E_DEFAULT,
    E_KEEP,
    E_SELECT,
    E_SELF,
    E_NEW
}

[System.Serializable]
public enum ETargetResolveMode
{
    E_NONE,
    E_GENERATE,
    E_USESAVED
}

[System.Serializable]
public enum ETargetRuleSource
{
    E_SELECT,
    E_CASTER,
    E_ANCHOR,
    E_SAVED_TARGETS,
    E_ANCHOR_ADJACENT,
    E_ANCHOR_BEHIND
}

[System.Serializable]
public enum ETargetRuleOperation
{
    E_IGNORE,
    E_INCLUDE,
    E_EXCLUDE
}