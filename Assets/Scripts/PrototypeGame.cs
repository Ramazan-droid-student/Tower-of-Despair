using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using TeamGame.Maps;

public enum CampaignState { Selection, Preparation, Wave, BetweenWaves, Victory, Defeat }

public partial class PrototypeGame : MonoBehaviour
{
    public RoutePath route;
    public BossDefinition[] bosses;
    public BossWalker bossPrefab;
    public string mapTitle="ДЕРЕВНЯ ЛИСТА";
    public List<BossWalker> Active { get; }=new List<BossWalker>();
    public List<AizenDecoy> Decoys { get; }=new List<AizenDecoy>();
    public List<PrototypeTower> Towers { get; }=new List<PrototypeTower>();
    public bool Paused { get; private set; }
    public float Speed { get; private set; }=1;
    public int Lives { get; private set; }=5;
    public int Gold { get; private set; }
    public int Resolved { get; private set; }
    public int BossesRequired { get; private set; }
    public int BossesDefeated { get; private set; }
    public bool BossEscaped { get; private set; }
    public int WaveIndex { get; private set; }=-1;
    public int SelectedLevel { get; private set; }
    public int SpawnedInWave => nextSpawn;
    public int WaveSize=>plan.Count;
    public int WaveResolved { get; private set; }
    public float Countdown { get; private set; }
    public CampaignState State { get; private set; }=CampaignState.Selection;
    public bool Running=>State==CampaignState.Preparation || State==CampaignState.Wave || State==CampaignState.BetweenWaves;
    public bool MobsMode=>!Active.Any(a=>a && a.Ability);
    public bool AbilitiesEnabled { get; private set; }=true;
    public bool TowerEnabled=>Towers.Any(t=>t && t.gameObject.activeInHierarchy);
    public PrototypeTower Tower=>Towers.FirstOrDefault(t=>t);
    public BossAudioDirector AudioController { get; private set; }
    public CampaignLevel CurrentLevel { get; private set; }
    public MapTheme Theme=>route.mapSource?route.mapSource.theme:MapTheme.LeafVillage;
    public CampaignWorld World=>campaign.World(Theme);
    public string Message { get; private set; }
    public bool DebugTools { get; private set; }
    public bool PersistProgress { get; set; }=true;
    public int SelectedTower { get; set; }
    public BossWalker CurrentBoss=>Active.Find(a=>a && !a.Finished && a.Ability);
    CampaignDefinition campaign;
    BossDefinition[] mobDefinitions;
    readonly CampaignHud hud=new CampaignHud();
    sealed class SpawnOrder {public BossDefinition data;public float due;public int order;}
    readonly List<SpawnOrder> plan=new List<SpawnOrder>();
    readonly List<BossDefinition> runtimeDefinitions=new List<BossDefinition>();
    float waveClock;
    int nextSpawn;
    void Awake()
    {
        campaign=CampaignDefinition.Load();campaign.Validate();
        mobDefinitions=MobRoster.Load(Theme);
        string universe=MobRoster.UniverseName(Theme);
        bosses=bosses.Where(b=>b && b.universe==universe).ToArray();
        AudioController=gameObject.AddComponent<BossAudioDirector>();AudioController.Initialize(this);
        InitializeTowerSystem();
    }
    public void Notify(string value){Message=value;}
    public void SetPaused(bool value){Paused=value;PauseTowerSound(value);}
    public void ToggleDebug(){DebugTools=!DebugTools;}
    public void CycleSpeed(){Speed=Speed==1?2:Speed==2?4:1;}
    public void SetAbilitiesEnabled(bool value)
    {
        AbilitiesEnabled=value;
        if(!value)foreach(var actor in Active.ToArray())if(actor && actor.Ability)actor.Ability.Cancel();
    }
    public void StartLevel(int index)
    {
        ClearActors();UsedRescue=false;SelectedLevel=Mathf.Clamp(index,0,World.levels.Count-1);
        CurrentLevel=JsonUtility.FromJson<CampaignLevel>(JsonUtility.ToJson(World.levels[SelectedLevel]));
        Lives=CurrentLevel.lives;Gold=CurrentLevel.gold;Resolved=0;WaveIndex=-1;WaveResolved=0;
        BossesRequired=CurrentLevel.waves.Sum(w=>w.groups.Where(g=>g.role==EnemyRole.Boss).Sum(g=>g.count));
        BossesDefeated=0;BossEscaped=false;
        Paused=false;Speed=1;SelectedTower=0;AbilitiesEnabled=true;
        Countdown=CurrentLevel.preparation;State=CampaignState.Preparation;Message=null;
    }
    public void ShowLevelSelect(){ClearActors();SetPaused(false);State=CampaignState.Selection;CampaignHud.MenuPage=2;}
    internal static void ClearCompletionKeys(System.Action<string> remove)
    {
        foreach(MapTheme world in Enum.GetValues(typeof(MapTheme)))
            remove("ToD.Completed."+world);
    }
    internal void ResetCampaignProgress()
    {
        ShowLevelSelect();
        SelectedLevel=0;
        ClearCompletionKeys(PlayerPrefs.DeleteKey);
        PlayerPrefs.Save();
        CampaignHud.MenuPage=1;
    }
    public void ResetWave(){ShowLevelSelect();}
    public void StartWave(){StartLevel(SelectedLevel);}
    public void StartMobWave(){StartLevel(0);}
    public void SetMobMode(bool value){ShowLevelSelect();}
    public void SetTowerEnabled(bool value)
    {
        if(!value){foreach(var t in Towers.ToArray())if(t){t.ResetForWave();Destroy(t.gameObject);}Towers.Clear();}
        else if(!TowerEnabled)for(int i=0;i<Mathf.Min(4,route.mapSource.BuildPads.Count);i++)BuildTower(i,i%3,true);
    }
    public const int HeroLimit=3;
    public int HeroCount(int kind)=>Towers.Count(t=>t && t.Kind==kind);
    public PrototypeTower BuildTower(int pad,int kind,bool free=false)
    {
        if(Paused && !free)return null;
        if(!Running || pad<0 || pad>=route.mapSource.BuildPads.Count || kind<0 || kind>=PrototypeTower.Costs.Length || Towers.Any(t=>t && t.PadIndex==pad))return null;
        if(HeroCount(kind)>=HeroLimit)return null;
        int cost=PrototypeTower.Costs[kind];
        if(!free && Gold<cost){Notify("Не хватает лун");return null;}
        if(!free)Gold-=cost;
        var tower=new GameObject("Tower "+pad).AddComponent<PrototypeTower>();
        tower.transform.SetParent(transform,false);tower.Initialize(this,pad,kind);Towers.Add(tower);return tower;
    }
    public void LoadNextMap()
    {
        string[] names={"Prototype","PirateIsland","SoulCity"};
        int current=Array.IndexOf(names,gameObject.scene.name);
        ClearActors();SceneManager.LoadScene(names[(current+1)%names.Length],LoadSceneMode.Single);
    }
    public void LoadWorld(int index)
    {
        string[] names={"Prototype","PirateIsland","SoulCity"};
        index=Mathf.Clamp(index,0,names.Length-1);CampaignHud.MenuPage=2;
        if(gameObject.scene.name==names[index]){ShowLevelSelect();return;}
        ClearActors();SceneManager.LoadScene(names[index],LoadSceneMode.Single);
    }
    public void BeginWave(int index)
    {
        foreach(var data in runtimeDefinitions)if(data)Destroy(data);runtimeDefinitions.Clear();
        plan.Clear();WaveIndex=index;nextSpawn=0;WaveResolved=0;waveClock=0;State=CampaignState.Wave;
        var wave=CurrentLevel.waves[index];
        foreach(var group in wave.groups)
        {
            var template=group.role==EnemyRole.Boss?bosses.FirstOrDefault():mobDefinitions[(int)group.role];
            if(!template)throw new InvalidOperationException("Missing map boss");
            var definition=Instantiate(template);runtimeDefinitions.Add(definition);
            definition.name=template.name;
            definition.maxHealth=group.health>0?group.health:group.role==EnemyRole.Boss?CurrentLevel.bossHealth:template.maxHealth;
            definition.speed=group.speed>0?group.speed:group.role==EnemyRole.Boss?CurrentLevel.bossSpeed:template.speed;
            if(group.role==EnemyRole.Boss)definition.baseDamage=CurrentLevel.bossBaseDamage;
            for(int n=0;n<group.count;n++)plan.Add(new SpawnOrder{data=definition,due=group.startDelay+n*group.interval,order=plan.Count});
        }
        plan.Sort((a,b)=>a.due==b.due?a.order.CompareTo(b.order):a.due.CompareTo(b.due));
        SpawnDue();
    }
    void SpawnDue()
    {
        while(nextSpawn<plan.Count && plan[nextSpawn].due<=waveClock)
        {
            var actor=Instantiate(bossPrefab);actor.name=plan[nextSpawn].data.displayName;
            actor.Initialize(plan[nextSpawn++].data,route.Points,this);Active.Add(actor);
            if(actor.Ability)AudioController.FocusBoss(actor.definition);
        }
    }
    void Update()
    {
        PollAds();
        if(!Running || Paused)return;
        float dt=Time.deltaTime*Speed;
        TickTowerSystem(dt);
        if(State==CampaignState.Preparation || State==CampaignState.BetweenWaves)
        {
            Countdown=Mathf.Max(0,Countdown-dt);
            if(Countdown<=0)BeginWave(State==CampaignState.Preparation?0:WaveIndex+1);
        }
        else
        {
            waveClock+=dt;SpawnDue();
            if(nextSpawn==plan.Count && Active.Count==0)
            {
                if(WaveIndex+1==CurrentLevel.waves.Count)
                {
                    State=!BossEscaped && BossesDefeated==BossesRequired?CampaignState.Victory:CampaignState.Defeat;
                    if(State==CampaignState.Victory && PersistProgress)PlayerPrefs.SetInt("ToD.Completed."+Theme,Mathf.Max(SelectedLevel+1,PlayerPrefs.GetInt("ToD.Completed."+Theme,0)));
                    AudioController.ResetForWave();
                }
                else{Countdown=CurrentLevel.waves[WaveIndex].breakAfter;State=CampaignState.BetweenWaves;}
            }
        }
    }
    public void ReachTower(BossWalker actor)
    {
        if(!Active.Contains(actor))return;
        bool boss=actor.Ability;
        Lives=Mathf.Max(0,Lives-actor.definition.baseDamage);Resolve(actor);
        if(boss)BossEscaped=true;
        if(!boss && Lives==0 && !UsedRescue && AndroidAds.Available){
            CloseTowerPanel();SetPaused(true);Chance=Rescue.Offer;return;
        }
        if(boss || Lives==0){ClearActors();State=CampaignState.Defeat;Paused=false;if(Lives==0)ShowInterstitialAd();}
    }
    public void Defeat(BossWalker actor)
    {
        if(!Active.Contains(actor))return;
        if(actor.Ability)BossesDefeated++;
        Gold+=CurrentLevel.killReward*(actor.Ability?5:1);Resolve(actor);
    }
    void Resolve(BossWalker actor)
    {
        if(!Active.Remove(actor))return;
        Resolved++;WaveResolved++;
        bool boss=actor.Ability;Destroy(actor.gameObject);
        if(boss && !CurrentBoss)AudioController.ClearTheme();
    }
    void ClearActors()
    {
        ResetAd();SetBanner(false);
        foreach(var actor in Active.ToArray())if(actor)Destroy(actor.gameObject);Active.Clear();
        foreach(var phantom in Decoys.ToArray())if(phantom)phantom.Dismiss();Decoys.Clear();
        foreach(var tower in Towers.ToArray())if(tower){tower.ResetForWave();Destroy(tower.gameObject);}Towers.Clear();
        foreach(var data in runtimeDefinitions)if(data)Destroy(data);runtimeDefinitions.Clear();
        plan.Clear();nextSpawn=0;waveClock=0;
        ResetTowerSystem();
        if(AudioController)AudioController.ResetForWave();
    }
    void OnGUI(){hud.Draw(this);}
}

