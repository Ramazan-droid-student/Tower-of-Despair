using System;
using System.Collections.Generic;
using UnityEngine;

public enum BossAbilityKind { Susanoo, Threads, Illusion }
public enum BossAbilityPhase { Cooldown, Warning, Casting, Active }

[Serializable]
public class BossAbilityProfile
{
    public string id;
    public BossAbilityKind kind;
    public string title;
    public float cooldown=12,duration=4,warningDuration=.65f,castDuration=.6f,firstDelay=3;
    public float shieldPoints=600,slowMultiplier=.35f;
    public float triggerHealthFraction=.5f;
    public float armorReduction=.35f,cloneLifetime=8,cloneRespawn=3;
    public int threadTargets=4,cloneCount=2;
    [NonSerialized] public Sprite[] castFrames,effectFrames;
}

public static class BossAbilityCatalog
{
    static readonly Dictionary<string,BossAbilityProfile> cache=new Dictionary<string,BossAbilityProfile>();
    public static BossAbilityProfile For(BossDefinition definition)
    {
        string id=definition.universe=="NARUTO"?"Madara":definition.universe=="ONE PIECE"?"Doflamingo":definition.universe=="BLEACH"?"Aizen":null;
        return id==null?null:Load(id);
    }
    public static BossAbilityProfile Load(string id)
    {
        if(cache.TryGetValue(id,out var found))return found;
        var json=Resources.Load<TextAsset>("Abilities/"+id+"/config");
        if(!json)throw new InvalidOperationException("Missing ability configuration: "+id);
        var profile=JsonUtility.FromJson<BossAbilityProfile>(json.text);
        profile.castFrames=Frames("Abilities/"+id+"/Cast");
        profile.effectFrames=Frames("Abilities/"+id+"/Effect");
        if(profile.castFrames.Length<3 || profile.duration<=0 || profile.cooldown<=0)throw new InvalidOperationException("Invalid ability: "+id);
        cache.Add(id,profile);return profile;
    }
    static Sprite[] Frames(string path)
    {
        var textures=Resources.LoadAll<Texture2D>(path);
        Array.Sort(textures,(a,b)=>string.CompareOrdinal(a.name,b.name));
        var sprites=new Sprite[textures.Length];
        for(int i=0;i<textures.Length;i++)
        {
            var texture=textures[i];texture.filterMode=FilterMode.Point;
            sprites[i]=Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),new Vector2(.5f,2f/texture.height),36,0,SpriteMeshType.FullRect);
        }
        return sprites;
    }
}
