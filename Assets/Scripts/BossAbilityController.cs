using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class BossAbilityController : MonoBehaviour
{
    public BossWalker Owner { get; private set; }
    public BossAbilityProfile Profile { get; private set; }
    public BossAbilityPhase Phase { get; private set; }
    public float CooldownRemaining=>0;
    public float ShieldRemaining { get; private set; }
    public float PhaseElapsed { get; private set; }
    public int ActivationCount { get; private set; }
    public bool HasTriggered { get; private set; }
    public int AliveDecoys=>decoys.Count(d=>d && d.Alive);
    public int BoundTowerCount=>targets.Count(t=>t && t.gameObject.activeInHierarchy);
    public bool BlocksMovement=>Phase==BossAbilityPhase.Warning || Phase==BossAbilityPhase.Casting;
    public bool BlocksDamage=>Phase==BossAbilityPhase.Active && Profile.kind==BossAbilityKind.Illusion && AliveDecoys>0;
    public string StatusText=>Phase==BossAbilityPhase.Active?Profile.title:"";
    public Sprite OverrideSprite=>Phase==BossAbilityPhase.Warning?Profile.castFrames[0]:Phase==BossAbilityPhase.Casting?Profile.castFrames[Mathf.Min(Profile.castFrames.Length-1,(int)(PhaseElapsed/Profile.castDuration*Profile.castFrames.Length))]:null;
    PrototypeGame game;
    SpriteRenderer shieldEffect;
    readonly List<AizenDecoy> decoys=new List<AizenDecoy>();
    readonly List<PrototypeTower> targets=new List<PrototypeTower>();
    readonly List<SpriteRenderer> visuals=new List<SpriteRenderer>();
    public void Initialize(BossWalker actor,PrototypeGame controller,BossAbilityProfile template)
    {
        Owner=actor;game=controller;
        Profile=JsonUtility.FromJson<BossAbilityProfile>(JsonUtility.ToJson(template));
        Profile.castFrames=template.castFrames;Profile.effectFrames=template.effectFrames;
        var level=game.CurrentLevel;
        if(level!=null)
        {
            Profile.shieldPoints=level.shieldPoints;Profile.armorReduction=level.armorReduction;
            Profile.threadTargets=level.threadTargets;Profile.slowMultiplier=level.threadSlow;
            Profile.cloneCount=level.cloneCount;Profile.cloneLifetime=level.cloneLifetime;Profile.cloneRespawn=level.cloneRespawn;
        }
        Phase=BossAbilityPhase.Cooldown;
    }
    public bool TryActivate(bool ignoreCooldown=false,bool announce=true)
    {
        if(!Owner || Owner.Finished || !game.AbilitiesEnabled)return false;
        if(!ignoreCooldown && (HasTriggered || Phase!=BossAbilityPhase.Cooldown || Owner.Health>Owner.definition.maxHealth*Profile.triggerHealthFraction))return false;
        Cleanup();ShieldRemaining=0;PhaseElapsed=0;HasTriggered=true;ActivationCount++;Phase=BossAbilityPhase.Warning;
        game.AudioController.AbilityActivated(this);return true;
    }
    public void OnHealthChanged(){if(!HasTriggered && Owner.Health>0 && Owner.Health<=Owner.definition.maxHealth*Profile.triggerHealthFraction)TryActivate(false,false);}
    public void Tick(float dt)
    {
        if(dt<=0 || !Owner || Owner.Finished)return;
        if(!game.AbilitiesEnabled){Cancel();return;}
        if(Phase==BossAbilityPhase.Cooldown){OnHealthChanged();return;}
        PhaseElapsed+=dt;
        if(Phase==BossAbilityPhase.Warning && PhaseElapsed>=Profile.warningDuration){Phase=BossAbilityPhase.Casting;PhaseElapsed=0;}
        else if(Phase==BossAbilityPhase.Casting && PhaseElapsed>=Profile.castDuration)BeginActive();
        else if(Phase==BossAbilityPhase.Active)
        {
            if(Profile.kind==BossAbilityKind.Threads)RefreshTargets();
            UpdateEffects();
        }
        Owner.visual.color=Phase==BossAbilityPhase.Warning?new Color(1,.8f,.5f):BlocksDamage?new Color(.8f,.75f,1,.55f):Color.white;
    }
    void BeginActive()
    {
        Phase=BossAbilityPhase.Active;PhaseElapsed=0;
        if(Profile.kind==BossAbilityKind.Susanoo)
        {
            ShieldRemaining=Profile.shieldPoints;
            shieldEffect=PrototypeArt.Renderer("Susanoo",Owner.transform,Profile.effectFrames[0],Owner.visual.sortingOrder+2,new Color(.6f,.75f,1,1));
            shieldEffect.transform.localPosition=Vector3.up*.04f;shieldEffect.transform.localScale=Vector3.one*.55f;
        }
        else if(Profile.kind==BossAbilityKind.Threads)RefreshTargets();
        else SpawnDecoys();
        UpdateEffects();
    }
    void SpawnDecoys()
    {
        for(int i=0;i<Profile.cloneCount;i++)
        {
            var decoy=new GameObject("Aizen timed illusion").AddComponent<AizenDecoy>();
            decoy.transform.SetParent(game.transform,false);
            float side=(i-(Profile.cloneCount-1)*.5f)*1.5f;
            decoy.Initialize(this,game,side);decoys.Add(decoy);
        }
    }
    void RefreshTargets()
    {
        bool changed=false;
        foreach(var target in targets.ToArray())
            if(!target || !target.gameObject.activeInHierarchy){if(target)target.Release(this);targets.Remove(target);changed=true;}
        foreach(var target in game.Towers.Where(t=>t && t.gameObject.activeInHierarchy && !targets.Contains(t)).OrderBy(t=>(t.transform.position-Owner.transform.position).sqrMagnitude))
        {
            if(targets.Count>=Profile.threadTargets)break;
            targets.Add(target);target.Bind(this);changed=true;
        }
        if(!changed)return;
        foreach(var visual in visuals)if(visual)Destroy(visual.gameObject);visuals.Clear();
        foreach(var target in targets)
        {
            var effect=PrototypeArt.Renderer("Thread binding",target.transform,Profile.effectFrames[0],1450,Color.white);effect.transform.localScale=Vector3.one*.55f;visuals.Add(effect);
            for(int i=0;i<6;i++)visuals.Add(PrototypeArt.Renderer("String",Owner.transform,PrototypeArt.White,1440,new Color(1,.8f,.95f,.8f)));
        }
    }
    void UpdateEffects()
    {
        if(shieldEffect)
        {
            shieldEffect.sprite=Profile.effectFrames[Mathf.Min((int)(PhaseElapsed*6),Profile.effectFrames.Length-1)];shieldEffect.sortingOrder=Owner.visual.sortingOrder+2;
            shieldEffect.color=new Color(.6f,.75f,1,1);
        }
        for(int i=0;i<targets.Count;i++)
        {
            if(!targets[i] || visuals.Count<(i+1)*7)continue;
            var effect=visuals[i*7];if(effect)effect.sprite=Profile.effectFrames[(int)(PhaseElapsed*6)%Profile.effectFrames.Length];
            Vector3 from=Owner.transform.position+Vector3.up*.7f,to=targets[i].transform.position+Vector3.up*.5f;
            for(int n=0;n<6;n++)
            {
                Vector3 P(float t)=>Vector3.Lerp(from,to,t)+Vector3.up*Mathf.Sin(t*12+PhaseElapsed*8)*.035f;
                var a=P(n/6f);var b=P((n+1)/6f);var line=visuals[i*7+n+1];if(!line)continue;
                line.transform.position=(a+b)*.5f;line.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(b.y-a.y,b.x-a.x)*Mathf.Rad2Deg);
                line.transform.localScale=new Vector3(Vector3.Distance(a,b),.02f,1);
            }
        }
    }
    public float FilterDamage(float amount)
    {
        if(BlocksDamage)return 0;
        if(Phase==BossAbilityPhase.Active && Profile.kind==BossAbilityKind.Susanoo)
        {
            float absorbed=Mathf.Min(ShieldRemaining,amount);ShieldRemaining-=absorbed;amount-=absorbed;
            amount*=1-Profile.armorReduction;
        }
        return amount;
    }
    public void DecoyDestroyed(AizenDecoy decoy){decoys.Remove(decoy);}
    public void Cancel(){Cleanup();ShieldRemaining=0;Phase=BossAbilityPhase.Cooldown;PhaseElapsed=0;}
    void Cleanup()
    {
        foreach(var target in targets)if(target)target.Release(this);targets.Clear();
        foreach(var visual in visuals)if(visual)Destroy(visual.gameObject);visuals.Clear();
        if(shieldEffect)Destroy(shieldEffect.gameObject);shieldEffect=null;
        foreach(var decoy in decoys.ToArray())if(decoy)decoy.Dismiss();decoys.Clear();
        if(Owner && Owner.visual)Owner.visual.color=Color.white;
    }
    void OnDestroy(){Cleanup();}
}
