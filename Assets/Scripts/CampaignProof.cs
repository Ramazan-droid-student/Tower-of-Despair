using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class CampaignProof : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"--campaign-proof")>=0)new GameObject("Campaign verification").AddComponent<CampaignProof>();
    }
    static void Check(bool value,string message){if(!value)throw new Exception(message);}
    IEnumerator Start()
    {
        Application.runInBackground=true;DontDestroyOnLoad(gameObject);
        var game=FindAnyObjectByType<PrototypeGame>();
        game.PersistProgress=false;
        Check(game.State==CampaignState.Selection && !game.Running,"Game did not start on level selection");
        Check(game.World.levels.Count>=3,"Naruto levels missing");
        foreach(TeamGame.Maps.MapTheme theme in Enum.GetValues(typeof(TeamGame.Maps.MapTheme)))
        {
            var roster=MobRoster.Load(theme);
            Check(roster[0].maxHealth==96 && roster[1].maxHealth==54 && roster[2].maxHealth==240,"Unexpected reduced mob HP");
            foreach(var definition in roster)Destroy(definition);
        }
        Debug.Log("BALANCE_DEFAULTS_PASS: all nine mob types retain 30 percent HP");
        var first=game.World.levels[0];var second=game.World.levels[1];var third=game.World.levels[2];
        foreach(var level in game.World.levels)Check(PixelGameFont.Supports(level.title+" "+level.description),"Pixel alphabet does not cover level text");
        Check(PixelGameFont.Supports("TOWER OF DESIRE МАДАРА ДОФЛАМИНГО АЙЗЕН ВЗГЛЯНИ НА РЕАЛЬНОСТЬ… ДОБРО ПОЖАЛОВАТЬ В МОЁ ОБЩЕСТВО ДУШ. ◉ × Ⅱ ▶ → «»"),"Pixel alphabet does not cover game UI");
        Check(first.waves.All(w=>w.groups.All(g=>g.role!=EnemyRole.Scout && g.role!=EnemyRole.Boss)) && first.waves.Last().groups.Any(g=>g.role==EnemyRole.Heavy),"Level one roster incorrect");
        Check(!second.waves[0].groups.Any(g=>g.role==EnemyRole.Scout) && second.waves.Skip(1).Any(w=>w.groups.Any(g=>g.role==EnemyRole.Scout)),"Level two scout timing incorrect");
        Check(third.waves.Last().groups.Any(g=>g.role==EnemyRole.Boss) && third.waves.Take(third.waves.Count-1).All(w=>w.groups.All(g=>g.role!=EnemyRole.Boss)),"Madara finale missing");
        for(int level=0;level<3;level++)
        {
            game.StartLevel(level);Check(game.State==CampaignState.Preparation,"Preparation missing");
            int initialGold=game.Gold;var paid=game.BuildTower(0,0);
            Check(paid && game.Gold==initialGold-PrototypeTower.Costs[0],"Tower purchase did not debit gold");
            Check(!game.BuildTower(0,0) && game.Gold==initialGold-PrototypeTower.Costs[0],"Duplicate pad purchase spent gold");
            game.CycleSpeed();game.CycleSpeed();
            float deadline=Time.realtimeSinceStartup+55;bool bossSeen=false;
            var waveIds=new HashSet<int>();
            while(game.Running && Time.realtimeSinceStartup<deadline)
            {
                if(game.State==CampaignState.Wave)waveIds.Add(game.WaveIndex);
                foreach(var actor in game.Active.ToArray())
                {
                    if(!actor || actor.Finished)continue;
                    Check(actor.RoutePoints.Select(p=>(Vector2)p).SequenceEqual(game.route.mapSource.Route),"Enemy uses another route");
                    Check(actor.Ability?actor.definition.universe=="NARUTO":actor.definition.universe=="ОБЫЧНЫЙ МОБ · NARUTO","Wrong universe enemy");
                    if(actor.Ability){bossSeen=true;Check(game.WaveIndex==game.CurrentLevel.waves.Count-1,"Boss arrived early");Check(game.SpawnedInWave<game.WaveSize,"Boss did not arrive with final mob groups");}
                    game.Defeat(actor);
                }
                yield return null;
            }
            Check(game.State==CampaignState.Victory && waveIds.Count==game.CurrentLevel.waves.Count,"Automatic campaign waves did not finish");
            Check(bossSeen==(level==2),"Boss appeared on wrong level");
            Check(game.Gold>initialGold-PrototypeTower.Costs[0],"Kill rewards missing");
            Debug.Log("CAMPAIGN_LEVEL_PASS: Naruto "+(level+1)+" automatic waves / composition / final boss / own route / tower purchase / rewards / victory");
        }
        game.StartLevel(2);
        game.CurrentLevel.bossHealth=9876;game.CurrentLevel.bossSpeed=.42f;
        game.CurrentLevel.waves[0].groups=new List<EnemyGroup>{
            new EnemyGroup{role=EnemyRole.FootSoldier,count=3,health=777,speed=1.33f,interval=.1f},
            new EnemyGroup{role=EnemyRole.Boss,count=1,health=0,speed=0,interval=1,startDelay=.1f}};
        game.BeginWave(0);yield return new WaitForSeconds(.3f);
        var mob=game.Active.Find(a=>!a.Ability);var configuredBoss=game.CurrentBoss;
        Check(game.Active.Count==4 && mob.Health==777 && Mathf.Abs(mob.definition.speed-1.33f)<.001f,"Mob quantity or overrides ignored");
        Check(configuredBoss.Health==9876 && Mathf.Abs(configuredBoss.definition.speed-.42f)<.001f && game.bosses[0].maxHealth!=9876,"Boss overrides mutated source or were ignored");
        int lives=game.Lives;mob.Tick(1000);Check(game.Lives==lives-1,"Base damage missing");
        game.ShowLevelSelect();yield return null;
        Check(game.Active.Count==0 && game.Towers.Count==0 && game.Decoys.Count==0,"Selection left gameplay objects");
        Debug.Log("CAMPAIGN_SETTINGS_PASS: mob count / HP / speed / boss HP / speed / base damage / reset / immutable templates");
        game.StartLevel(2);
        game.CurrentLevel.waves[0].groups=new List<EnemyGroup>{new EnemyGroup{role=EnemyRole.Boss,count=1,health=0,speed=0,interval=1}};
        game.CurrentLevel.bossBaseDamage=1; // Isolate the escape rule while the base still has lives.
        game.BeginWave(0);game.CurrentBoss.Tick(1000);yield return null;
        Check(game.State==CampaignState.Defeat && game.BossEscaped && game.Lives>0 && game.BossesDefeated==0,"Escaped boss incorrectly allowed level completion");
        Debug.Log("CAMPAIGN_BOSS_ESCAPE_PASS: boss exit fails level even with base lives remaining");
        game.ShowLevelSelect();yield return null;
        for(int map=0;map<3;map++)
        {
            if(map>0){game.LoadNextMap();yield return null;game=FindAnyObjectByType<PrototypeGame>();game.PersistProgress=false;}
            game.StartLevel(2);game.CurrentLevel.bossHealth=100000;game.CurrentLevel.bossSpeed=.01f;
            game.CurrentLevel.cloneLifetime=2;
            game.CurrentLevel.waves[0].groups=new List<EnemyGroup>{
                new EnemyGroup{role=EnemyRole.Boss,count=1,health=0,speed=0,interval=1},
                new EnemyGroup{role=EnemyRole.FootSoldier,count=1,health=160,speed=1,interval=1,startDelay=100}};
            game.BeginWave(0);var actor=game.CurrentBoss;var ability=actor.Ability;
            Check(actor.definition.universe==MobRoster.UniverseName(game.Theme),"Map boss mismatch");
            actor.Damage(49000);Check(!ability.HasTriggered,"Ability triggered above 50 percent");
            actor.Damage(1000);Check(ability.ActivationCount==1,"Ability failed at 50 percent");
            yield return new WaitForSeconds(1.6f);
            Check(ability.Phase==BossAbilityPhase.Active && game.AudioController.CurrentSpeaker && !string.IsNullOrEmpty(game.AudioController.Quote),"Persistent ability or portrait caption missing");
            game.SetPaused(true);yield return null;
            float position=game.AudioController.VoicePosition,phase=ability.PhaseElapsed,distance=actor.DistanceTravelled;
            float cloneTime=game.Decoys.Count>0?game.Decoys[0].RemainingLifetime:0;
            yield return new WaitForSeconds(.25f);
            Check(Mathf.Abs(game.AudioController.VoicePosition-position)<.04f && ability.PhaseElapsed==phase && actor.DistanceTravelled==distance,"Pause advanced voice or ability");
            if(game.Decoys.Count>0)Check(game.Decoys[0].RemainingLifetime==cloneTime,"Pause advanced clone lifetime");
            game.SetPaused(false);
            if(ability.Profile.kind==BossAbilityKind.Susanoo)
            {
                float health=actor.Health;actor.Damage(100);Check(actor.Health==health && ability.ShieldRemaining==500,"Shield absorption incorrect");
                actor.Damage(600);Check(Mathf.Abs(actor.Health-(health-65))<.01f && ability.ShieldRemaining==0,"Persistent armor overflow incorrect");
                health=actor.Health;actor.Damage(100);Check(Mathf.Abs(actor.Health-(health-65))<.01f,"Permanent armor reduction absent");
                var effect=actor.transform.Find("Susanoo").GetComponent<SpriteRenderer>();
                for(int sample=0;sample<5;sample++)
                {
                    yield return new WaitForSeconds(1.13f);
                    Check(effect.sprite==ability.Profile.effectFrames.Last() && effect.color.a==1,"Susanoo restarted its appearance animation or faded after shield break");
                }
                Check(ability.Phase==BossAbilityPhase.Active && !ability.TryActivate(),"Susanoo expired or repeated");
                Debug.Log("SUSANOO_HOLD_PASS: last frame remains visible and fully opaque after shield depletion");
            }
            else if(ability.Profile.kind==BossAbilityKind.Threads)
            {
                Check(ability.BoundTowerCount==0,"Unexpected tower before construction");
                for(int pad=0;pad<6;pad++){var tower=game.BuildTower(pad,pad%PrototypeTower.Costs.Length,true);tower.damage=0;}
                yield return null;yield return null;
                Check(ability.BoundTowerCount==4 && game.Towers.Count(t=>t.FireRateMultiplier<1)==4,"Threads must affect exactly four of six towers");
                yield return new WaitForSeconds(5);
                Check(ability.Phase==BossAbilityPhase.Active && ability.BoundTowerCount==4,"Threads expired");
            }
            else
            {
                Check(ability.AliveDecoys==2,"Timed clones missing");
                var clone=game.Decoys[0];for(int hit=0;hit<100;hit++)clone.Hit();
                Check(clone.Alive && clone.HitsAbsorbed==100 && ability.AliveDecoys==2,"Clone was destroyed by hits");
                float health=actor.Health;actor.Damage(10000);Check(actor.Health==health,"Clone protection absent");
                float deadline=Time.realtimeSinceStartup+4;
                while(ability.AliveDecoys>0 && Time.realtimeSinceStartup<deadline)yield return null;
                Check(ability.AliveDecoys==0 && !ability.BlocksDamage && ability.Phase==BossAbilityPhase.Active,"Timed expiry or vulnerability window missing");
                actor.Damage(100);Check(actor.Health==health-100,"Aizen remained invulnerable during gap");
                yield return new WaitForSeconds(5);
                Check(ability.AliveDecoys==0 && ability.ActivationCount==1 && !ability.TryActivate(),"Aizen recreated clones or activated twice");
                actor.Damage(100);Check(actor.Health==health-200,"Aizen unexpectedly regained protection");
                Debug.Log("AIZEN_ONCE_PASS: clones absorb hits until timed expiry and never respawn later");
            }
            game.Defeat(actor);yield return null;yield return null;
            Check(game.Decoys.Count==0 && game.Towers.All(t=>t.FireRateMultiplier==1),"Boss death left clones or tower bindings");
            game.ShowLevelSelect();yield return null;
            Check(!game.AudioController.IsSpeaking && !game.AudioController.IsThemePlaying && game.Towers.Count==0,"Level reset left sound or towers");
            Debug.Log("CAMPAIGN_BOSS_PASS: "+game.gameObject.scene.name+" half HP / permanent effect / timed clones or four turret bindings / Russian portrait caption / pause / death cleanup / reset");
        }
        Debug.Log("CAMPAIGN_PROOF_COMPLETE");Application.Quit();
    }
}
