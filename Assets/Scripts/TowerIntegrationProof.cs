using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TeamGame.TowerDefense;

// Explicit development-only launch mode; never runs during a normal game.
public sealed class TowerIntegrationProof : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install(){if(Array.IndexOf(Environment.GetCommandLineArgs(),"--tower-proof")>=0)new GameObject("Tower integration proof").AddComponent<TowerIntegrationProof>();}
    static void Check(bool ok,string reason){if(!ok)throw new InvalidOperationException("Tower integration: "+reason);}
    IEnumerator Start()
    {
        DontDestroyOnLoad(gameObject);Application.runInBackground=true;
        yield return null;var game=FindAnyObjectByType<PrototypeGame>();
        GameLanguage.Validate();
        var previous=GameLanguage.Current;
        GameLanguage.Preview(GameLanguage.Language.Kazakh);
        Check(PixelGameFont.Supports("ӘҒҚҢӨҰҮҺІ ҚАЗАҚША") && GameLanguage.Translate("УРОВЕНЬ 2.3")=="ДЕҢГЕЙ 2.3","Kazakh glyphs or HUD");
        GameLanguage.Preview(GameLanguage.Language.English);
        Check(GameLanguage.Translate("УРОВЕНЬ 2.3")=="LEVEL 2.3","Language cache");
        GameLanguage.Preview(previous);
        Debug.Log("TOWER_LANGUAGE_PASS: KK/RU/EN");
#if !UNITY_ANDROID || UNITY_EDITOR
        game.TestRescueEvents();
#endif
        var removed=new HashSet<string>();
        PrototypeGame.ClearCompletionKeys(key=>removed.Add(key));
        Check(removed.SetEquals(new[]{"ToD.Completed.LeafVillage","ToD.Completed.PirateIsland","ToD.Completed.SoulCity"}),"Reset key scope");
        Check(PixelGameFont.Supports("СВОЙ МИР · ЁЖ · СБРОС УРОВНЕЙ"),"Cyrillic coverage");
        Debug.Log("TOWER_RESET_KEYS_PASS: only three campaign keys, no live preferences modified");
        foreach(var screen in new[]{new Vector2(1280,720),new Vector2(2400,1080),new Vector2(1920,1080)})
        {
            var safe=new Rect(80,24,screen.x-160,screen.y-48);
            var viewport=MobileHudLayout.Viewport(screen.x,screen.y,safe);
            Check(viewport.x>=safe.x && viewport.xMax<=safe.xMax+.01f,"HUD enters horizontal cutout");
            Check(viewport.y>=screen.y-safe.yMax && viewport.yMax<=screen.y-safe.y+.01f,"HUD enters vertical cutout");
            Check(Mathf.Abs(viewport.width/viewport.height-16f/9)<.001f,"HUD aspect distorted");
        }
        Check(CampaignHud.MobileSheet(false).width>=1200 && CampaignHud.MobileSheet(true).yMax<=720,"Bottom sheet outside UI viewport");
        Debug.Log("MOBILE_LAYOUT_PASS: safe-area invariants at 16:9 and ultrawide resolutions / bottom-sheet bounds");
        for(int world=0;world<3;world++)
        {
            if(world>0){game.LoadWorld(world);yield return null;game=FindAnyObjectByType<PrototypeGame>();}
            game.PersistProgress=false;
            yield return null;
            Check(Assigned(game,"Menu"),"Menu audio");
            foreach(string suffix in new[]{"0","1","2","3","4","5","6"})
                Check(Resources.Load<Texture2D>("Units/"+game.Theme+"_"+suffix),"Missing hero atlas");
            game.StartLevel(2);game.CurrentLevel.killReward=0;
            yield return null;Check(Assigned(game,"Battle"),"Battle audio");
            Check(CampaignHud.LevelCode(game,2)==(world+1)+".3","World/level numbering");
            game.SelectBuildPad(0);Check(game.SelectedBuildPad==0 && !game.FocusedTower,"Pad-first placement selection");
            Check(!game.BuildTower(0,3,true),"Obsolete fourth hero still accepted");
            int gold=game.Gold;var tower=game.BuildTower(0,0);
            Check(tower && game.Gold==gold-PrototypeTower.Costs[0],"Purchase debit");
            game.FocusTower(tower);Check(game.SelectedBuildPad==-1 && game.FocusedTower==tower,"Purchase-to-upgrade flow");
            Check(!game.BuildTower(0,1) && game.Gold==gold-PrototypeTower.Costs[0],"Duplicate purchase");
            game.CurrentLevel.waves[0].groups=new List<EnemyGroup>{new EnemyGroup{role=EnemyRole.FootSoldier,count=1,health=100000,speed=.01f}};
            game.BeginWave(0);var actor=game.Active[0];actor.definition.speed=0;
            actor.transform.position=tower.transform.position+Vector3.right*.5f;
            float health=actor.Health;yield return new WaitForSeconds(2.8f);
            Check(tower.ShotCount>0 && actor.Health<health,"Hero does not damage live campaign enemies");
            game.SetPaused(true);int shots=tower.ShotCount;health=actor.Health;
            yield return new WaitForSeconds(.4f);
            Check(shots==tower.ShotCount && health==actor.Health,"Pause allowed combat");
            Check(!game.BuildTower(1,0),"Pause allowed purchase");game.SetPaused(false);
            int price=tower.Combat.UpgradePrice;gold=game.Gold;game.UpgradeTower(tower);
            Check(tower.Combat.Level==2 && game.Gold==gold-price,"First upgrade");
            yield return new WaitForSeconds(1);
            price=tower.Combat.UpgradePrice;gold=game.Gold;game.UpgradeTower(tower);
            Check(tower.Combat.Level==3 && game.Gold==gold-price,"Second upgrade");
            yield return new WaitForSeconds(1);
            Check(!game.CanUpgradeTower(tower),"Upgrade exceeds level three");
            gold=game.Gold;int refund=tower.Combat.SellPrice;game.FocusedTower=tower;game.SellTower(tower);
            Check(game.Gold==gold+refund && !game.FocusedTower && game.Towers.Count==0,"Sale/refund/focus cleanup");
            for(int kind=0;kind<3;kind++)Check(game.BuildTower(kind,kind,true),"Hero kind rejected");
            Check(game.BuildTower(3,0,true) && game.BuildTower(4,0,true),"Third copy denied");
            int cash=game.Gold;
            Check(!game.BuildTower(5,0,true) && !game.BuildTower(5,0) && game.Gold==cash,"Hero limit or debit");
            game.SellTower(game.Towers[0]);
            Check(game.BuildTower(5,0,true) && game.HeroCount(0)==3,"Sale did not release a slot");
            Debug.Log("TOWER_LIMIT_PASS: "+game.Theme);
            game.ShowLevelSelect();yield return null;
            Check(game.Towers.Count==0 && game.Active.Count==0 && game.Decoys.Count==0 && game.SelectedBuildPad==-1,"Reset left combat objects or placement selection");
            Debug.Log("TOWER_WORLD_PASS: "+game.Theme+" / atlases / purchases / real damage / pause / upgrades / sale / reset");
        }
        Debug.Log("TOWER_PROOF_COMPLETE");Application.Quit();
    }
    static bool Assigned(PrototypeGame game,string name){
        var clip=Resources.Load<AudioClip>("LevelAudio/"+name);
        foreach(var source in game.route.mapSource.GetComponents<AudioSource>())
            if(clip && clip.length>10 && source.clip==clip && source.loop)return true;
        return false;
    }
}
