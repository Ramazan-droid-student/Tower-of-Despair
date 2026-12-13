using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class CampaignPreview : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install(){if(Array.IndexOf(Environment.GetCommandLineArgs(),"--campaign-preview")>=0)new GameObject("Campaign preview").AddComponent<CampaignPreview>();}
    IEnumerator Start()
    {
        Application.runInBackground=true;DontDestroyOnLoad(gameObject);
        string folder=Path.GetFullPath(Path.Combine(Application.dataPath,"../.."));
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"--wide-preview")>=0){folder=Path.Combine(folder,"Mobile Preview");Directory.CreateDirectory(folder);}
        bool tablet=Array.IndexOf(Environment.GetCommandLineArgs(),"--tablet-preview")>=0;
        if(tablet){folder=Path.Combine(folder,"Tablet Preview");Directory.CreateDirectory(folder);}
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"--kk")>=0){
            GameLanguage.Preview(GameLanguage.Language.Kazakh);
            folder=Path.Combine(folder,"Kazakh");Directory.CreateDirectory(folder);
        }else if(Array.IndexOf(Environment.GetCommandLineArgs(),"--en")>=0){
            GameLanguage.Preview(GameLanguage.Language.English);
            folder=Path.Combine(folder,"English");Directory.CreateDirectory(folder);
        }else GameLanguage.Preview(GameLanguage.Language.Russian);
        var game=FindAnyObjectByType<PrototypeGame>();
        yield return new WaitForSeconds(1);
        CampaignHud.MenuPage=0;
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(Path.Combine(folder,"Tower of Desire Main Menu.png"));
        foreach(string panel in new[]{"Settings","Privacy","Exit","Reset"}){
            yield return new WaitForSeconds(.35f);
            CampaignHud.PreviewModal++;
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(folder,"Tower of Desire "+panel+".png"));
        }
        yield return new WaitForSeconds(.4f);CampaignHud.PreviewModal=0;CampaignHud.MenuPage=1;
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(Path.Combine(folder,"Tower of Desire Worlds.png"));
        yield return new WaitForSeconds(.4f);CampaignHud.MenuPage=2;
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(Path.Combine(folder,"Tower of Desire Level Selection.png"));
        yield return new WaitForSeconds(.5f);
        if(tablet){Debug.Log("TABLET_PREVIEW_COMPLETE");Application.Quit();yield break;}
        for(int map=0;map<3;map++)
        {
            if(map>0){game.LoadNextMap();yield return null;game=FindAnyObjectByType<PrototypeGame>();}
            if(map>0)
            {
                CampaignHud.MenuPage=2;yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(Path.Combine(folder,"Tower of Desire World "+(map+1)+" Levels.png"));
                yield return new WaitForSeconds(.3f);
            }
            game.StartLevel(2);
            game.SelectBuildPad(4);yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(folder,"Tower of Desire World "+(map+1)+" Placement.png"));
            yield return new WaitForSeconds(.3f);game.CloseTowerPanel();
            game.CurrentLevel.waves[0].groups=new List<EnemyGroup>{
                new EnemyGroup{role=EnemyRole.Boss,count=1,health=0,speed=0,interval=1},
                new EnemyGroup{role=EnemyRole.FootSoldier,count=8,health=0,speed=0,interval=.8f,startDelay=1}};
            game.BeginWave(0);
            for(int pad=0;pad<4;pad++){var tower=game.BuildTower(pad,pad%PrototypeTower.Costs.Length,true);tower.damage=0;}
            var boss=game.CurrentBoss;boss.Damage(boss.definition.maxHealth*.5f);
            yield return new WaitForSeconds(3.8f);
            string id=boss.Ability.Profile.id;
            ScreenCapture.CaptureScreenshot(Path.Combine(folder,"Tower of Desire "+id+" HUD.png"));
            if(map==0)ScreenCapture.CaptureScreenshot(Path.Combine(folder,"Tower of Desire Campaign HUD.png"));
            yield return new WaitForSeconds(1);
            if(game.Towers.Count==0){Debug.LogError("Missing demonstration towers at "+game.Theme);Application.Quit(1);yield break;}
            game.FocusedTower=game.Towers[0];
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(folder,"Tower of Desire "+id+" Tower Controls.png"));
            yield return new WaitForSeconds(.4f);game.FocusedTower=null;
        }
        Debug.Log("CAMPAIGN_PREVIEW_COMPLETE");Application.Quit();
    }
}
