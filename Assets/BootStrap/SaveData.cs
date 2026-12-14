using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Unity.VisualScripting;

// DTO schema v1 draft. Keep UnityEngine.Object references out of these types.
[Serializable]
public abstract class SaveData
{
    [JsonProperty(Required = Required.Always)] 
    public int SaveVersion = 1;
    [JsonProperty(Required = Required.Always)] 
    public string GameVersion = "";
    [JsonProperty(Required = Required.Always)] 
    public long LastSaveTime;
    
    public virtual void Validate() { }
}

[Serializable]
public sealed class PlayData : SaveData
{
    public long LastLoginTime;
    public string Language = "ko";
    public float BGMVolume = 1f;
    public float SFXVolume = 1f;
    public float VoiceVolume = 1f;
    public int ScreenWidth;
    public int ScreenHeight;
    public bool IsFullScreen = true;
    public bool Tutorial0IsClear = false;
    public bool IsFullScreen = true;
    public override void Validate()
    {
        if (string.IsNullOrWhiteSpace(Language) ||
            ScreenWidth < 0 ||
            ScreenHeight < 0 ||
            !ValidVolume(BGMVolume) ||
            !ValidVolume(SFXVolume) ||
            !ValidVolume(VoiceVolume))
            throw new InvalidOperationException("Invalid PlayData settings.");
    }

    private static bool ValidVolume(float v) => !float.IsNaN(v) && v >= 0f && v <= 1f;
}


public enum ENodeType
{
    Battle = 1,
    Rest = 2,
    Shop = 3,
    RandomEvent = 4
}

public enum EBattleType
{
    Normal = 1,
    Elite = 2,
    Boss = 3
}

/*
 
NodeType	ContentID의 의미
일반 전투	일반 몬스터 조합 ID
엘리트 전투	엘리트 몬스터 조합 ID
보스 전투	보스 몬스터 조합 ID
상점	상점 구성 데이터 ID
임시 거처	휴식 구성 데이터 ID
이벤트	이벤트 데이터 ID

 */
[Serializable]
public abstract class NodeSaveData
{
    public int NodeID;

    public abstract ENodeType NodeType { get; }

    public float Column;
    public float Index;

    public bool IsCompleted;
    public List<int> ConnectedNodeIDs = new List<int>();
    public virtual void Validate()
    {
        // 공통 노드 정보 검증
    }
}

[Serializable]
public sealed class BattleNodeSaveData : NodeSaveData
{
    public override ENodeType NodeType => ENodeType.Battle;

    public EBattleType BattleType;

    public int MonsterGroupID = -1;
    public float StatMultiplier = 1f;

    public override void Validate()
    {
        base.Validate();

        if (!Enum.IsDefined(typeof(EBattleType), BattleType))
        {
            throw new InvalidOperationException(
                "Invalid BattleType.");
        }

        if (StatMultiplier <= 0f ||
            float.IsNaN(StatMultiplier) ||
            float.IsInfinity(StatMultiplier))
        {
            throw new InvalidOperationException(
                "Invalid StatMultiplier.");
        }
    }
}

[Serializable]
public sealed class RestNodeSaveData : NodeSaveData
{
    public override ENodeType NodeType => ENodeType.Rest;
}


[Serializable]
public sealed class ShopOpartsData
{
    public int OpartsID;
    public int Price;
}

[Serializable]
public sealed class ShopNodeSaveData : NodeSaveData
{
    public override ENodeType NodeType => ENodeType.Shop;

    [JsonProperty(Required = Required.Always)]
    public List<ShopOpartsData> Oparts = new();

    public override void Validate()
    {
        base.Validate();

        foreach (var opart in Oparts)
        {
            // 오파츠 ID 검증

            if (opart.Price <= 0f ||
                float.IsNaN(opart.Price) ||
                float.IsInfinity(opart.Price))
            {
                throw new InvalidOperationException(
                    "Invalid Opart Price.");
            }
        }
    }
}

[Serializable]
public sealed class RandomEventNodeSaveData : NodeSaveData
{
    public override ENodeType NodeType => ENodeType.RandomEvent;
}



[Serializable]
public sealed class RogueLiteSaveData : SaveData
{
    public int Point;

    public List<int> ActivatedNodeIDs = new List<int>();
}


[Serializable]
public sealed class UnitRunSaveData
{
    public int UnitID;
    public int Position;
    public bool IsDead;
    public int CurrentHP;
    public int SkillPoint;
    public float Assimilation;
    public bool IsSkillUpgraded = false;
}

[Serializable]
public sealed class CardRunSaveData
{
    public int UnitID;
    public int CardID;
    public bool IsUpgrade;
    public float MemoryImprintRate;
}

// Shared checkpoint fields. The exact node, card and unit schema will be expanded later.
[Serializable]
public abstract class RunSaveData : SaveData
{
    public int CurrentNodeID = -1;
    public int PublishLastestNodeID = -1;
    [JsonProperty(Required = Required.Always)] public List<NodeSaveData> Nodes = new List<NodeSaveData>();
    [JsonProperty(Required = Required.Always)] public List<UnitRunSaveData> Units = new List<UnitRunSaveData>();
    [JsonProperty(Required = Required.Always)] public List<CardRunSaveData> Cards = new List<CardRunSaveData>();
    [JsonProperty(Required = Required.Always)] public List<int> OpartsIDs = new List<int>();
    public int Credit = 0;

    public override void Validate()
    {
        if (Nodes == null || Units == null || OpartsIDs == null || Cards == null ||
            Nodes.Exists(x => x == null || x.ConnectedNodeIDs == null) ||
            Units.Exists(x => x == null) || 
            Cards.Exists(x => x == null))
            throw new InvalidOperationException("Invalid run checkpoint.");
    }
}

[Serializable]
public sealed class RogueLikeRunData : RunSaveData
{
    public int PageIndex;
    public int Level = 1;
    public int Experience;
}

/*
[Serializable]
public sealed class StoryRoguelikeRunData : RunSaveData
{
    public int StoryID;
    public int ChapterID;
    public int ActID;
}

[Serializable]
public sealed class StoryClearData
{
    public int StoryID;
    public int ChapterID;
    public int ActID;
}

[Serializable]
public sealed class StoryProgressData : SaveData
{
    // StoryID distinguishes main / sub 1 / sub 2; exact IDs are not fixed here.
    [JsonProperty(Required = Required.Always)] public List<StoryClearData> ClearedActs = new List<StoryClearData>();
    public override void Validate()
    {
        if (ClearedActs == null || ClearedActs.Exists(x => x == null))
            throw new InvalidOperationException("Invalid story clear records.");
    }
    public void MarkCleared(int storyID, int chapterID, int actID)
    {
        if (!ClearedActs.Exists(x => x.StoryID == storyID && x.ChapterID == chapterID && x.ActID == actID))
            ClearedActs.Add(new StoryClearData { StoryID = storyID, ChapterID = chapterID, ActID = actID });
    }
}
 
 */

[Serializable]
public sealed class CharacterArchiveData
{
    public int UnitID;

    public List<int> AcquiredCardIDs = new();

    public List<int> UpgradedCardIDs = new();

    public bool IsSkillUpgraded;

    public bool IsCalamityRevealed;
}

[Serializable]
public sealed class ArchiveSaveData : SaveData
{
    public List<CharacterArchiveData> Characters = new();

    public List<int> DiscoveredMonsterIDs = new();

    public List<int> AcquiredOpartsIDs = new();
}


