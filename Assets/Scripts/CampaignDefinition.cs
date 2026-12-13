using System;
using System.Collections.Generic;
using UnityEngine;
using TeamGame.Maps;

public enum EnemyRole { FootSoldier, Scout, Heavy, Boss }
[Serializable] public class EnemyGroup
{
    public EnemyRole role;
    public int count=5;
    public float health=96,speed=1.035f,interval=1,startDelay;
}
[Serializable] public class CampaignWave
{
    public string title="Волна";
    public float breakAfter=3;
    public List<EnemyGroup> groups=new List<EnemyGroup>();
}
[Serializable] public class CampaignLevel
{
    public string title="Уровень",description;
    public int lives=5,gold=350,killReward=15;
    public float preparation=5;
    public float bossHealth=1980,bossSpeed=.532f;
    public int bossBaseDamage=5;
    public float shieldPoints=600,armorReduction=.35f,threadSlow=.35f;
    public int threadTargets=4,cloneCount=2;
    public float cloneLifetime=8;
    [HideInInspector] public float cloneRespawn=3; // Kept for older campaign assets; clones no longer respawn.
    public List<CampaignWave> waves=new List<CampaignWave>();
}
[Serializable] public class CampaignWorld
{
    public MapTheme theme;
    public List<CampaignLevel> levels=new List<CampaignLevel>();
}
[CreateAssetMenu(menuName="Tower of Desire/Кампания")]
public class CampaignDefinition : ScriptableObject
{
    public List<CampaignWorld> worlds=new List<CampaignWorld>();
    public CampaignWorld World(MapTheme theme)=>worlds.Find(w=>w.theme==theme);
    public static CampaignDefinition Load()=>Resources.Load<CampaignDefinition>("Levels/Campaign") ?? CreateDefaults();
    public void Validate()
    {
        var seen=new HashSet<MapTheme>();
        foreach(var world in worlds)
        {
            if(!seen.Add(world.theme) || world.levels.Count==0)throw new InvalidOperationException("У мира должны быть уникальная тема и хотя бы один уровень.");
            foreach(var level in world.levels)
            {
                if(level.lives<1 || level.gold<0 || level.killReward<0 || level.preparation<0 || level.bossHealth<=0 || level.bossSpeed<=0 || level.bossBaseDamage<1 || level.waves.Count==0)throw new InvalidOperationException("Проверь параметры уровня: "+level.title);
                if(level.cloneLifetime<=0 || level.cloneCount<1 || level.threadTargets<1 || level.threadTargets>4 || level.threadSlow<=0 || level.threadSlow>1 || level.armorReduction<0 || level.armorReduction>=1 || level.shieldPoints<0)throw new InvalidOperationException("Проверь способность босса: "+level.title);
                foreach(var wave in level.waves)
                {
                    if(wave.groups.Count==0 || wave.breakAfter<0)throw new InvalidOperationException("Пустая волна: "+level.title);
                    foreach(var group in wave.groups)
                        if(group.count<1 || group.count>500 || group.interval<.05f || group.startDelay<0 || group.health<0 || group.speed<0)throw new InvalidOperationException("Проверь группу врагов: "+level.title);
                }
            }
        }
        foreach(MapTheme theme in Enum.GetValues(typeof(MapTheme)))if(!seen.Contains(theme))throw new InvalidOperationException("Нет мира: "+theme);
    }
    static EnemyGroup G(EnemyRole role,int count,float interval,float delay=0)
    {
        return new EnemyGroup{role=role,count=count,interval=interval,startDelay=delay,health=role==EnemyRole.Boss?0:role==EnemyRole.Heavy?240:role==EnemyRole.Scout?54:96,speed=role==EnemyRole.Boss?0:role==EnemyRole.Heavy?.675f:role==EnemyRole.Scout?1.665f:1.035f};
    }
    static CampaignWave W(string title,params EnemyGroup[] groups)=>new CampaignWave{title=title,groups=new List<EnemyGroup>(groups)};
    public static CampaignDefinition CreateDefaults()
    {
        var data=CreateInstance<CampaignDefinition>();
        foreach(MapTheme theme in Enum.GetValues(typeof(MapTheme)))
        {
            float bossHP=theme==MapTheme.LeafVillage?1980:theme==MapTheme.PirateIsland?1800:2420;
            float bossSpeed=theme==MapTheme.LeafVillage?.532f:theme==MapTheme.PirateIsland?.644f:.448f;
            var world=new CampaignWorld{theme=theme};
            var first=new CampaignLevel{title="Первый рубеж",description="Обычные враги. В конце — бронированное подкрепление.",bossHealth=bossHP,bossSpeed=bossSpeed};
            first.waves.Add(W("Разведка",G(EnemyRole.FootSoldier,4,1.5f)));
            first.waves.Add(W("Основной отряд",G(EnemyRole.FootSoldier,6,1.2f)));
            first.waves.Add(W("Подкрепление",G(EnemyRole.FootSoldier,4,1.2f),G(EnemyRole.Heavy,2,1.8f,5)));
            var second=new CampaignLevel{title="Нарастающая угроза",description="Темп растёт. С середины наступают быстрые бойцы.",bossHealth=bossHP,bossSpeed=bossSpeed};
            second.waves.Add(W("Натиск",G(EnemyRole.FootSoldier,7,.95f)));
            second.waves.Add(W("Быстрый фланг",G(EnemyRole.FootSoldier,5,.85f),G(EnemyRole.Scout,4,.65f,2.5f)));
            second.waves.Add(W("Погоня",G(EnemyRole.FootSoldier,6,.7f),G(EnemyRole.Scout,5,.55f,1.5f)));
            second.waves.Add(W("Прорыв",G(EnemyRole.FootSoldier,6,.65f),G(EnemyRole.Scout,6,.5f,1),G(EnemyRole.Heavy,3,1.2f,4)));
            var third=new CampaignLevel{title="Прибытие босса",description="Останови отряды врагов. Босс выйдет с последним подкреплением.",gold=400,bossHealth=bossHP,bossSpeed=bossSpeed};
            third.waves.Add(W("Авангард",G(EnemyRole.FootSoldier,8,.9f)));
            third.waves.Add(W("Обход",G(EnemyRole.FootSoldier,7,.675f),G(EnemyRole.Scout,4,.6f,2)));
            third.waves.Add(W("Броня",G(EnemyRole.FootSoldier,6,.7f),G(EnemyRole.Heavy,4,1.1f,3)));
            third.waves.Add(W("Давление",G(EnemyRole.Scout,6,.55f),G(EnemyRole.Heavy,3,1.1f,2)));
            third.waves.Add(W("Последний отряд",G(EnemyRole.FootSoldier,8,.85f),G(EnemyRole.Heavy,3,1.1f,4.5f),G(EnemyRole.Boss,1,1,5.2f)));
            world.levels.AddRange(new[]{first,second,third});data.worlds.Add(world);
        }
        return data;
    }
}
