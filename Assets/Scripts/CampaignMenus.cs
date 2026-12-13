using UnityEngine;
using TeamGame.Maps;

public sealed partial class CampaignHud
{
    // Kept across scene loads so world selection opens the destination's levels.
    public static int MenuPage;
    readonly Texture2D[] worldArt=new Texture2D[3];
    static readonly string[] WorldNames={"NARUTO","ONE PIECE","BLEACH"};
    static readonly string[] Places={"ДЕРЕВНЯ ЛИСТА","ПИРАТСКИЙ ОСТРОВ","ОБЩЕСТВО ДУШ"};
    static readonly string[] BossNames={"МАДАРА","ДОФЛАМИНГО","АЙЗЕН"};
    static readonly string[] WorldKeys={"LeafVillage","PirateIsland","SoulCity"};
    static readonly string[] Heroes={"НАРУТО · САСКЕ · КАКАШИ","ЛУФФИ · САНДЖИ · ЗОРО","ИЧИГО · РУКИЯ · УРЮ"};
    static readonly Color[] WorldColors={new Color(.68f,.31f,.06f),new Color(.65f,.17f,.36f),new Color(.38f,.26f,.64f)};
    static int WorldIndex(PrototypeGame game)=>game.Theme==MapTheme.LeafVillage?0:game.Theme==MapTheme.PirateIsland?1:2;
    public static string LevelCode(PrototypeGame game,int level)=>(WorldIndex(game)+1)+"."+(level+1);
    void MenuArt(Rect rect,int world,float alpha=1)
    {
        if(!worldArt[world])worldArt[world]=Resources.Load<Texture2D>("UI/WorldCards/"+WorldKeys[world]);
        if(!worldArt[world])return;
        var old=GUI.color;GUI.color=new Color(1,1,1,alpha);
        GUI.DrawTexture(rect,worldArt[world],ScaleMode.ScaleAndCrop);GUI.color=old;
    }
    void Menu(PrototypeGame game)
    {
        int world=WorldIndex(game);Color accent=WorldColors[world];

        if(!logo)logo=Resources.Load<Texture2D>("UI/TitleLogo");
        if(!land)land=Resources.Load<Texture2D>("UI/ThreeWorlds");
        float w=Screen.width/GUI.matrix.m00,h=Screen.height/GUI.matrix.m11;
        var screen=new Rect(-GUI.matrix.m03/GUI.matrix.m00,-GUI.matrix.m13/GUI.matrix.m11,w,h);
        GUI.DrawTexture(screen,land,ScaleMode.ScaleAndCrop);
        if(MenuPage==0){
            if(!shade){
                shade=new Texture2D(128,1,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
                for(int i=0;i<128;i++)shade.SetPixel(i,0,new Color(.084f,.015f,.095f,.17f+.52f*(1-Mathf.SmoothStep(0,1,Mathf.Abs(i-63.5f)/53f))));
                shade.Apply();
            }
            GUI.DrawTexture(screen,shade);
            for(int i=0;i<22;i++){
                float time=Time.unscaledTime;
                float x=screen.x+Mathf.Repeat(i*191+time*(14+i%5),screen.width);
                float y=screen.y+Mathf.Repeat(i*83+time*(19+i%7)+8*Mathf.Sin(i+time),screen.height);
                R(new Rect(x,y,6,4),new Color(1,.41f,.59f,.72f));
                R(new Rect(x+4,y-2,5,3),new Color(1,.78f,.82f,.8f));
            }
            var original=GUI.matrix;
            var safe=Screen.safeArea;
            float factor=safe.height>0?Mathf.Clamp(safe.height/(720*original.m11),1,1.3f):1;
            float reserve=AndroidAds.Available?Mathf.Min(200,Mathf.Max(110,Screen.dpi*.36f/original.m11)):0;
            factor*=1-reserve/720;
            GUI.matrix=original*Matrix4x4.TRS(new Vector3(640,360-reserve/2,0),Quaternion.identity,new Vector3(factor,factor,1))*
                Matrix4x4.Translate(new Vector3(-320,-348,0));
            GUI.DrawTexture(new Rect(12,46,616,308),logo,ScaleMode.ScaleToFit);
            if(exitPrompt){
                R(new Rect(92,382,456,222),new Color(.15f,.01f,.065f,.93f));
                Text(new Rect(100,405,440,54),"ВЫЙТИ ИЗ ИГРЫ?",24,Color.white,true);
                if(Night(new Rect(112,492,192,78),"НАЗАД"))exitPrompt=false;
                if(Night(new Rect(334,492,192,78),"ВЫХОД",true)){
                    PlayerPrefs.Save();
#if UNITY_EDITOR
                    UnityEditor.EditorApplication.isPlaying=false;
#else
                    Application.Quit();
#endif
                }
            }else{
                if(Night(new Rect(124,384,392,86),"СТАРТ",true))MenuPage=1;
                if(Night(new Rect(124,488,392,72),"НАСТРОЙКИ")){sound=true;game.ShowInterstitialAd();}
                if(Night(new Rect(124,578,392,72),"ВЫХОД"))exitPrompt=true;
            }
            GUI.matrix=original;
            return;
        }
        R(screen,new Color(.06f,.025f,.14f,MenuPage==1?.14f:.56f));
        if(MenuPage==1)WorldSelection(game);
        else LevelSelection(game,world,accent);
        if(Night(new Rect(958,610,280,78),"НАСТРОЙКИ")){sound=true;game.ShowInterstitialAd();}
    }
    Texture2D shade,logo,land;
    bool exitPrompt;
    bool Night(Rect r,string title,bool primary=false,bool chosen=false)
    {
        Color rim=primary || chosen?new Color(1,.78f,.46f):new Color(1,.78f,.82f,.88f);
        R(new Rect(r.x+5,r.y+7,r.width,r.height),new Color(.08f,.01f,.09f,.55f));
        R(r,primary || chosen?new Color(.76f,.035f,.16f,.96f):settings?new Color(.49f,.02f,.1f,.95f):new Color(.27f,.015f,.09f,.84f));
        R(new Rect(r.x,r.y,r.width,3),rim);R(new Rect(r.x,r.yMax-3,r.width,3),rim);
        foreach(float x in new[]{r.x,r.xMax-3}){R(new Rect(x,r.y,3,r.height),rim);R(new Rect(x-4,r.center.y-5,11,11),rim);}
        Text(r,title,primary?32:20,Color.white,true);
        return GUI.Button(r,GUIContent.none,GUIStyle.none);
    }
    void WorldSelection(PrototypeGame game)
    {
        R(new Rect(370,38,540,76),new Color(.09f,.03f,.17f,.75f));
        Text(new Rect(370,38,540,76),"ВЫБЕРИ СВОЙ МИР",28,Color.white,true);
        for(int i=0;i<3;i++)
        {
            int slot=i==0?1:i==1?0:2;
            float x=54+slot*398;
            Rect r=new Rect(x,426,376,144);
            R(r,new Color(.24f,.012f,.085f,.83f));
            Color c=i==0?new Color(1,.72f,.28f):i==1?new Color(1,.49f,.6f):new Color(.65f,.79f,1);
            R(new Rect(x,426,376,5),c);
            Text(new Rect(x,439,376,42),(i+1)+" · "+WorldNames[i],24,c,true);
            Text(new Rect(x,489,376,24),Places[i],16,Color.white,true);
            Text(new Rect(x,528,376,24),"БОСС: "+BossNames[i],15,c,true);
            if(GUI.Button(r,GUIContent.none,GUIStyle.none))game.LoadWorld(i);
        }
        if(Night(new Rect(42,610,260,78),"← ГЛАВНАЯ")){MenuPage=0;game.ShowInterstitialAd();}
    }
    void LevelSelection(PrototypeGame game,int world,Color accent)
    {
        Text(new Rect(165,66,950,50),WorldNames[world]+"  /  "+Places[world],28,Color.white,true);
        Text(new Rect(190,121,900,28),"Выбери уровень. Волны начнутся автоматически.",17,Color.white,true);
        int count=game.World.levels.Count;
        menuScroll=GUI.BeginScrollView(new Rect(65,192,1165,390),menuScroll,new Rect(0,0,1138,Mathf.Max(370,Mathf.Ceil(count/3f)*385)),false,false,GUIStyle.none,GUIStyle.none);
        for(int i=0;i<count;i++)
        {
            var level=game.World.levels[i];float x=i%3*388,y=i/3*385;Rect r=new Rect(x,y,374,364);
            bool bossLevel=level.waves.Exists(w=>w.groups.Exists(g=>g.role==EnemyRole.Boss));
            var rim=bossLevel?new Color(1,.73f,.39f):new Color(1,.46f,.52f);
            R(r,new Color(.23f,.008f,.068f,.86f));
            var banner=new Rect(x+3,y+4,368,100);
            MenuArt(banner,world,.9f);
            R(banner,new Color(.12f,.01f,.09f,.52f));
            if(bossLevel && game.bosses.Length>0){
                var theme=BossIdentityHud.For(game.bosses[0]);
                if(theme.portrait)GUI.DrawTexture(new Rect(x+275,y+6,88,96),theme.portrait,ScaleMode.ScaleToFit);
            }
            R(new Rect(x,y,374,4),rim);
            R(new Rect(x,y+104,374,2),rim);
            Text(new Rect(x+19,y+10,120,54),LevelCode(game,i),38,Color.white);
            string status=PlayerPrefs.GetInt("ToD.Completed."+game.Theme,0)>i?"ПРОЙДЕН":"ДОСТУПЕН";
            R(new Rect(x+16,y+63,136,30),new Color(.23f,.01f,.05f,.89f));
            Text(new Rect(x+16,y+63,136,30),status,16,new Color(1,.87f,.67f),true);
            Text(new Rect(x+19,y+115,336,38),bossLevel?"БОСС: "+BossNames[world]:level.title,24,bossLevel?rim:Color.white);
            Text(new Rect(x+20,y+157,334,84),level.description,16,new Color(1,.87f,.85f));
            Text(new Rect(x+20,y+251,170,30),"ВОЛН: "+level.waves.Count,17,Color.white);
            GUI.DrawTexture(new Rect(x+242,y+251,28,28),coin);
            Text(new Rect(x+280,y+251,86,30),level.gold.ToString(),17,new Color(1,.83f,.54f));
            var action=new Rect(x+4,y+296,366,64);
            R(action,bossLevel?new Color(.8f,.04f,.15f,.93f):new Color(.54f,.04f,.14f,.8f));
            R(new Rect(x,y+360,374,4),rim);
            Text(action,bossLevel?"БИТВА С БОССОМ  →":"В БОЙ  →",19,Color.white,true);
            if(GUI.Button(r,GUIContent.none,GUIStyle.none))game.StartLevel(i);
        }
        GUI.EndScrollView();
        if(Night(new Rect(42,610,300,78),"← ВЫБОР МИРА"))MenuPage=1;
    }
}
