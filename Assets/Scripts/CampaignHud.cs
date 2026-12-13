using TeamGame.TowerDefense;
using System.Linq;
using UnityEngine;

public sealed partial class CampaignHud
{
    bool battle,inLevel,settings;
    internal static int PreviewModal;
    static readonly bool preview=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"--campaign-preview")>=0;
    Color ivory=>inLevel?Color.white:battle?new Color(1,.96f,.9f):ink;
    Color muted=>inLevel?new Color(.84f,.86f,.88f):battle?new Color(1,.8f,.77f):grey;
    Color gold=>battle?new Color(1,.83f,.48f):ochre;
    Color dark=>inLevel?new Color(0,0,0,.71f):battle?new Color(.21f,.025f,.08f,.88f):paper;
    readonly Color ink=new Color(.19f,.22f,.25f),grey=new Color(.38f,.40f,.41f),ochre=new Color(.65f,.31f,.08f),paper=new Color(1f,.96f,.84f,1);
    Texture2D heart,coin;bool sound,policy,resetPrompt;Vector2 menuScroll;

    readonly BossIdentityHud bossIdentity=new BossIdentityHud();
    void R(Rect rect,Color color){var old=GUI.color;GUI.color=color;GUI.DrawTexture(rect,Texture2D.whiteTexture);GUI.color=old;}
    void Text(Rect rect,string text,int size,Color color,bool center=false,bool bold=false){PixelGameFont.Label(rect,text,size,color,center);}
    void Line(Vector2 a,Vector2 b,float width,Color color)
    {
        var matrix=GUI.matrix;GUIUtility.RotateAroundPivot(Mathf.Atan2(b.y-a.y,b.x-a.x)*Mathf.Rad2Deg,a);
        R(new Rect(a.x,a.y,(b-a).magnitude,width),color);GUI.matrix=matrix;
    }
    void Frame(Rect r,Color edge,bool selected=false)
    {
        if(settings || battle){
            var fill=selected?new Color(.78f,.065f,.16f,.89f):new Color(.35f,.018f,.083f,r.width>1000?.75f:.8f);
            var trim=selected?gold:new Color(1,.46f,.43f,.86f);
            if(inLevel || settings){
                fill=selected?new Color(.14f,.14f,.14f,.88f):new Color(0,0,0,settings?.83f:r.width>1000?.63f:.71f);
                trim=selected?gold:new Color(1,1,1,.29f);
            }
            R(new Rect(r.x+4,r.y,r.width-8,r.height),fill);
            R(new Rect(r.x,r.y+4,4,r.height-8),fill);
            R(new Rect(r.xMax-4,r.y+4,4,r.height-8),fill);
            R(new Rect(r.x+4,r.y,r.width-8,2),trim);
            R(new Rect(r.x+4,r.yMax-3,r.width-8,3),(settings || inLevel)?new Color(0,0,0,.48f):new Color(.14f,.01f,.04f,.78f));
            return;
        }
        if(r.y==16 || r.y==630){
            R(r,new Color(1,.973f,.89f,.78f));
            R(new Rect(r.x,r.yMax-3,r.width,3),new Color(.23f,.1f,.21f,.45f));
            return;
        }
        R(r,ivory);R(new Rect(r.x+3,r.y+3,r.width-6,r.height-6),selected?new Color(1,.86f,.5f):dark);
        R(new Rect(r.x+6,r.y+4,r.width-12,3),Color.white);
        R(new Rect(r.x+6,r.yMax-6,r.width-12,2),new Color(.76f,.68f,.5f));
        if(selected)R(new Rect(r.x+3,r.y+3,5,r.height-6),edge);
    }
    bool Button(Rect rect,string text,bool selected=false,int size=18)
    {
        if(settings)return Night(rect,text,selected && size>=23,selected);
        bool hover=rect.Contains(Event.current.mousePosition);Frame(rect,selected?gold:hover?Color.white:ivory,selected);
        Text(rect,text,size,ivory,true,true);return GUI.Button(rect,GUIContent.none,GUIStyle.none);
    }
    Texture2D Icon(string[] rows)
    {
        var t=new Texture2D(rows[0].Length,rows.Length,TextureFormat.RGBA32,false){filterMode=FilterMode.Point};
        for(int y=0;y<rows.Length;y++)for(int x=0;x<rows[0].Length;x++)t.SetPixel(x,rows.Length-1-y,rows[y][x]=='1'?new Color(1,.42f,.47f):Color.clear);
        t.Apply();return t;
    }
    void InitIcons()
    {
        if(heart)return;
        heart=Icon(new[]{"01100110","11111111","11111111","11111111","01111110","00111100","00011000","00000000"});
        coin=new Texture2D(16,16,TextureFormat.RGBA32,false){filterMode=FilterMode.Point};
        for(int y=0;y<16;y++)for(int x=0;x<16;x++){
            float dx=x-7.5f,dy=y-7.5f,d=dx*dx+dy*dy;
            Color c=d>60?Color.clear:d>44?new Color(1,.75f,.53f):y<4 || (x>9 && y<8)?new Color(.62f,.01f,.1f):
                (x-5)*(x-5)+(y-11)*(y-11)<5?new Color(1,.72f,.58f):
                (x-10)*(x-10)+(y-9)*(y-9)<6 || (x-5)*(x-5)+(y-6)*(y-6)<4?new Color(.81f,.04f,.13f):new Color(1,.2f,.23f);
            coin.SetPixel(x,y,c);
        }
        coin.Apply();
    }
    Vector2 ScreenPoint(Vector3 point,float scale,float ox,float oy)
    {
        var p=Camera.main.WorldToScreenPoint(point);return new Vector2((p.x-ox)/scale,(Screen.height-p.y-oy)/scale);
    }
    public void Draw(PrototypeGame game)
    {
        if(preview){
            if(Event.current.isMouse || Event.current.isKey){Event.current.Use();return;}
            sound=PreviewModal==1 || PreviewModal==2 || PreviewModal==4;resetPrompt=PreviewModal==4;
            policy=PreviewModal==2;exitPrompt=PreviewModal==3;
        }
        if(Event.current.type==EventType.KeyDown && Event.current.keyCode==KeyCode.Escape)
        {
            if(game.Chance!=PrototypeGame.Rescue.None){Event.current.Use();return;}
            if(exitPrompt)exitPrompt=false;else if(resetPrompt)resetPrompt=false;else if(policy)policy=false;else if(sound)sound=false;
            else if(game.SelectedBuildPad>=0 || game.FocusedTower)game.CloseTowerPanel();
            else if(game.Running)game.SetPaused(!game.Paused);
            else MenuPage=Mathf.Max(0,MenuPage-1);
            Event.current.Use();
        }
        if(Event.current.type==EventType.KeyDown && Event.current.keyCode==KeyCode.F1){game.ToggleDebug();Event.current.Use();}
        inLevel=game.State!=CampaignState.Selection;battle=inLevel || sound;InitIcons();
        if(Event.current.type==EventType.MouseDown && Event.current.button==1){game.CloseTowerPanel();Event.current.Use();}
        Rect viewport=MobileHudLayout.Viewport(Screen.width,Screen.height,Screen.safeArea);
        float scale=viewport.width/1280f,ox=viewport.x,oy=viewport.y;
        Matrix4x4 previousMatrix = GUI.matrix;
        GUI.matrix=Matrix4x4.TRS(new Vector3(ox,oy,0),Quaternion.identity,new Vector3(scale,scale,1));
        bool rescue=game.Chance!=PrototypeGame.Rescue.None;
        game.SetBanner(!sound && !exitPrompt && !rescue &&
            ((game.State==CampaignState.Selection && MenuPage==0) || (game.Running && game.Paused)));
        if(rescue){
            if(Camera.main)game.DrawTowers(point=>ScreenPoint(point,scale,ox,oy));
            RescuePanel(game);GUI.matrix=previousMatrix;return;
        }
        if(game.State==CampaignState.Selection)
        {
            bool enabled=GUI.enabled;GUI.enabled=enabled && !sound;
            Menu(game);GUI.enabled=enabled;
            if(sound)SoundPanel(game);
            GUI.matrix=previousMatrix;return;
        }
        if (game.Running && Camera.main)
            game.DrawTowers(point => ScreenPoint(point, scale, ox, oy));
        bool headerEnabled=GUI.enabled;GUI.enabled=headerEnabled && !sound;
        Header(game);GUI.enabled=headerEnabled;
        if(game.Running)
        {
            if (!game.Paused && !sound && Camera.main)
            {
                for (int i = 0; i < game.route.mapSource.BuildPads.Count; i++)
                {
                    PrototypeTower tower = game.Towers.Find(t => t && t.PadIndex == i);
                    Vector2 point = ScreenPoint(game.route.mapSource.BuildPads[i], scale, ox, oy);
                    if (tower)
                    {
                        var hitArea = new Rect(point.x - 48, point.y - 76, 96, 104);
                        if (!PanelContains(game,scale,ox,oy,Event.current.mousePosition) && GUI.Button(hitArea, GUIContent.none, GUIStyle.none)) game.FocusTower(tower);
                    }
                    else if (BuildPadButton(point,game.SelectedBuildPad==i,!PanelContains(game,scale,ox,oy,Event.current.mousePosition)))
                    {
                        game.SelectBuildPad(i);
                    }
                }
            }
            foreach(var actor in game.Active.ToArray())
            {
                if(!actor || actor.Finished)continue;
                Vector2 p=ScreenPoint(actor.transform.position,scale,ox,oy);
                if(!actor.Ability)
                {
                    float height=actor.definition.name=="Scout"?43:actor.definition.name=="Heavy"?62:49;
                    R(new Rect(p.x-23,p.y-height,46,5),dark);
                    R(new Rect(p.x-22,p.y-height+1,44*actor.Health/actor.definition.maxHealth,3),actor.definition.accent);
                }
                if(game.DebugTools && GUI.Button(new Rect(p.x-35,p.y-90,70,95),GUIContent.none,GUIStyle.none))actor.Damage(200);
            }
            Footer(game);
            if(game.State==CampaignState.Preparation || game.State==CampaignState.BetweenWaves)
            {
                Frame(new Rect(452,127,376,49),ivory);
                Text(new Rect(460,128,360,46),(game.State==CampaignState.Preparation?"Приготовься":"Следующая волна")+"  "+Mathf.CeilToInt(game.Countdown),20,ivory,true,true);
            }
        }
        if(game.State==CampaignState.Victory || game.State==CampaignState.Defeat)
        {bool enabled=GUI.enabled;GUI.enabled=enabled && !sound;EndScreen(game);GUI.enabled=enabled;}
        if(game.AudioController && game.AudioController.CurrentSpeaker)QuotePanel(game);
        if(game.Running && !game.Paused && !sound)TowerInteraction(game,scale,ox,oy);
        if(game.Paused)
        {
            R(new Rect(0,0,1280,720),new Color(.1f,.13f,.17f,.35f));
            Frame(new Rect(420,190,440,330),gold);
            Text(new Rect(460,213,360,48),"ПАУЗА",32,ivory,true);
            bool enabled=GUI.enabled;GUI.enabled=enabled && !sound;
            if(Button(new Rect(510,300,260,68),"ПРОДОЛЖИТЬ",true,22))game.SetPaused(false);
            if(Button(new Rect(510,384,260,50),"ВЫБОР УРОВНЯ",false,18))game.ShowLevelSelect();
            GUI.enabled=enabled;
        }
        if(sound)SoundPanel(game);
        if(game.DebugTools)Text(new Rect(24,118,370,25),"F1 · тестовый урон кликом: 200 HP",13,gold);
        if(game.Message!=null && game.Running)Text(new Rect(24,614,450,25),game.Message,14,gold);
        GUI.matrix = previousMatrix;
    }
    void Header(PrototypeGame game)
    {
        Frame(new Rect(20,16,292,80),ivory);
        GUI.DrawTexture(new Rect(38,36,25,25),heart);
        Text(new Rect(77,25,73,52),game.Lives.ToString(),29,ivory,false,true);
        R(new Rect(155,33,2,38),new Color(1,1,1,.38f));
        GUI.DrawTexture(new Rect(168,35,36,36),coin);
        Text(new Rect(213,25,93,52),(game.State==CampaignState.Selection?game.World.levels[0].gold:game.Gold).ToString(),29,gold,false,true);
        var boss=game.CurrentBoss;
        if(boss)bossIdentity.Draw(game,boss);
        else
        {
            Frame(new Rect(362,16,552,80),WorldColors[WorldIndex(game)]);
            Text(new Rect(375,23,526,30),"УРОВЕНЬ "+LevelCode(game,game.SelectedLevel),19,ivory,true,true);
            string wave=game.CurrentLevel==null?"Выбери свой путь":"ВОЛНА "+Mathf.Max(1,game.WaveIndex+1)+" / "+game.CurrentLevel.waves.Count;
            Text(new Rect(402,54,460,27),wave,19,gold,true);
            R(new Rect(410,88,438,5),new Color(.15f,.22f,.32f));
            if(game.WaveSize>0)R(new Rect(410,88,438*game.WaveResolved/game.WaveSize,5),gold);
        }
        if(boss)
        {
            R(new Rect(541,148,178,20),dark);
            Text(new Rect(405,148,450,20),"ВОЛНА "+Mathf.Max(1,game.WaveIndex+1)+" / "+game.CurrentLevel.waves.Count,12,muted,true);
        }
        Frame(new Rect(939,16,80,80),gold);
        R(new Rect(956,49,10,15),ivory);
        for(int j=0;j<4;j++)R(new Rect(966+j*3,46-j*3,3,21+j*6),ivory);
        for(int j=0;j<3;j++)R(new Rect(983+j*6,51-j*4,3,11+j*8),ivory);
        if(GUI.Button(new Rect(939,16,80,80),GUIContent.none,GUIStyle.none)){sound=!sound;if(sound && game.Running)game.SetPaused(true);}
        if(Button(new Rect(1031,16,104,80),"×"+game.Speed.ToString("0"),false,25))game.CycleSpeed();
        if(Button(new Rect(1147,16,104,80),game.Paused?"▶":"Ⅱ",false,27) && game.Running)game.SetPaused(!game.Paused);
    }
    void Footer(PrototypeGame game)
    {
        if(game.FocusedTower || game.SelectedBuildPad>=0)return;
        Frame(new Rect(24,630,1016,76),WorldColors[WorldIndex(game)]);
        Text(new Rect(40,639,984,58),"КОСНИСЬ ПЛОЩАДКИ + И ВЫБЕРИ ГЕРОЯ",24,ivory,true);
        bool enabled=GUI.enabled;GUI.enabled=enabled && !game.Paused && !sound;
        if(Button(new Rect(1060,630,192,76),"МЕНЮ",false,20)){game.ShowLevelSelect();game.ShowInterstitialAd();}GUI.enabled=enabled;
    }

    void EndScreen(PrototypeGame game)
    {
        R(new Rect(0,112,1280,608),new Color(0,0,0,.68f));
        Frame(new Rect(330,207,620,300),ivory);
        Text(new Rect(360,232,560,55),game.State==CampaignState.Victory?"УРОВЕНЬ ПРОЙДЕН":game.BossEscaped?"БОСС ПРОРВАЛСЯ":"БАЗА ПАЛА",33,ivory,true,true);
        Text(new Rect(360,293,560,51),game.BossEscaped?"Чтобы пройти уровень, босса нужно уничтожить.":game.CurrentLevel.title,18,muted,true);
        if(game.State==CampaignState.Victory && game.SelectedLevel+1<game.World.levels.Count)
        {if(Button(new Rect(395,357,490,53),"Следующий уровень",true,22))game.StartLevel(game.SelectedLevel+1);}
        else if(Button(new Rect(395,357,490,53),"Повторить уровень",true,22))game.StartLevel(game.SelectedLevel);
        if(Button(new Rect(395,425,490,48),"Выбрать уровень",false,19))game.ShowLevelSelect();
    }
    void QuotePanel(PrototypeGame game)
    {
        var audio=game.AudioController;var actor=audio.CurrentSpeaker;var profile=BossAbilityCatalog.For(actor);
        float targetY=game.FocusedTower?297:game.SelectedBuildPad>=0?329:500;
        float t=Mathf.SmoothStep(0,1,Mathf.Clamp01(audio.CaptionAge/.28f)),y=Mathf.Lerp(730,targetY,t);
        Frame(new Rect(148,y,984,119),actor.accent);
        var theme=BossIdentityHud.For(actor);var portrait=theme.portrait;
        if(theme.background)
        {
            if(theme.id=="Madara")
            {
                // V3 was composed for this narrow strip, with disposable vertical overscan.
                // Matching source/destination aspect ratios keeps clouds and symbols round.
                float uvHeight=(theme.background.width*105f/972f)/theme.background.height;
                uvHeight=Mathf.Clamp01(uvHeight);
                float uvY=Mathf.Clamp(.526f-uvHeight*.5f,0,1-uvHeight);
                GUI.DrawTextureWithTexCoords(new Rect(154,y+7,972,105),theme.background,new Rect(0,uvY,1,uvHeight));
            }
            else GUI.DrawTexture(new Rect(154,y+7,972,105),theme.background,ScaleMode.ScaleAndCrop);
        }
          R(new Rect(154,y+7,972,105),new Color(0,0,0,.22f));
        R(new Rect(151,y+4,978,3),theme.fill);
        Frame(new Rect(163,y+12,78,95),theme.border);
        if(portrait)GUI.DrawTexture(new Rect(170,y+19,64,80),portrait);
        if(theme.id!="Madara")GUI.DrawTexture(new Rect(1079,y+13,32,32),theme.emblem);
        Text(new Rect(265,y+11,840,29),actor.displayName.ToUpperInvariant(),20,Color.black,false,true);
        Text(new Rect(263,y+9,840,29),actor.displayName.ToUpperInvariant(),20,theme.light,false,true);
        Text(new Rect(265,y+42,833,67),"«"+audio.Quote+"»",22,Color.black);
        Text(new Rect(263,y+40,833,67),"«"+audio.Quote+"»",22,new Color(.96f,.9f,.78f));
    }
    float MoonSlider(Rect r,float value)
    {
        int id=GUIUtility.GetControlID(FocusType.Passive,r);
        var e=Event.current;
        float left=r.x+20,width=r.width-40;
        if(e.type==EventType.MouseDown && e.button==0 && r.Contains(e.mousePosition))GUIUtility.hotControl=id;
        if(GUIUtility.hotControl==id && (e.type==EventType.MouseDown || e.type==EventType.MouseDrag || e.type==EventType.MouseUp)){
            value=Mathf.Round(Mathf.Clamp01((e.mousePosition.x-left)/width)*100)/100f;
            if(e.type==EventType.MouseUp)GUIUtility.hotControl=0;
            e.Use();
        }
        float y=r.center.y-3;
        R(new Rect(left-5,y-12,width+10,24),new Color(.34f,.075f,.14f));
        R(new Rect(left-3,y-10,width+6,20),new Color(.055f,.018f,.055f));
        for(int i=0;i<25;i++){
            float x=left+i*width/25, span=width/25-3;
            R(new Rect(x,y-6,span,12),new Color(.27f,.15f,.21f));
            float fill=span*Mathf.Clamp01(value*25-i);
            if(fill>0){
                R(new Rect(x,y-6,fill,12),new Color(.85f,.045f,.2f));
                R(new Rect(x,y-6,fill,3),new Color(1,.39f,.44f));
            }
        }
        float size=GUIUtility.hotControl==id?48:40;
        GUI.DrawTexture(new Rect(left+width*value-size/2,y-size/2,size,size),coin);
        return value;
    }
    void SoundPanel(PrototypeGame game)
    {
        settings=true;
        bool previous=inLevel;
        inLevel=true;
        try{DrawSettings(game);}
        finally{settings=false;inLevel=previous;}
    }
    void DrawSettings(PrototypeGame game)
    {
        if(resetPrompt){
            Frame(new Rect(225,152,830,416),gold);
            Text(new Rect(249,196,782,52),"СБРОСИТЬ ПРОГРЕСС?",30,ivory,true);
            Text(new Rect(273,264,734,78),"Снять отметки о прохождении во всех трёх мирах? Отменить сброс нельзя.",20,ivory,true);
            Text(new Rect(255,350,770,56),game.Running?"ТЕКУЩИЙ БОЙ ЗАВЕРШИТСЯ":"ЯЗЫК И ГРОМКОСТЬ СОХРАНЯТСЯ",18,gold,true);
            if(Button(new Rect(275,431,345,82),"ОТМЕНА"))resetPrompt=false;
            if(Button(new Rect(660,431,345,82),"СБРОСИТЬ",true,24)){
                resetPrompt=false;sound=false;menuScroll=Vector2.zero;
                game.ResetCampaignProgress();
            }
            return;
        }
        if(policy){
            Frame(new Rect(182,96,916,528),gold);
            Text(new Rect(210,137,860,58),"ПОЛИТИКА КОНФИДЕНЦИАЛЬНОСТИ",24,ivory,true);
            string[] info={
                "Прогресс, язык и громкость хранятся на устройстве.",
                "На Android Google AdMob может передавать IP, идентификаторы, диагностику и события для тестовой рекламы, аналитики и защиты от обмана.",
                "Для удаления сохранений и настроек очисти данные приложения."};
            for(int i=0;i<3;i++)Text(new Rect(240,214+i*92,800,76),info[i],19,ivory);
            Text(new Rect(230,465,820,36),"Tower of Desire · yepandcontext@mail.ru",18,gold,true);
            if(Button(new Rect(240,516,380,76),"ПЕРЕЙТИ НА САЙТ",true))Application.OpenURL("https://towerofdesire.onrender.com/");
            if(Button(new Rect(660,516,380,76),"НАЗАД"))policy=false;
            return;
        }
        R(new Rect(0,0,1280,720),new Color(0,0,0,.38f));
        var audio=game.AudioController;Frame(new Rect(245,26,790,672),ivory);
        Text(new Rect(300,55,680,45),"НАСТРОЙКИ",30,ivory,true);
        Text(new Rect(315,180,650,28),"МУЗЫКА",20,muted);
        float music=MoonSlider(new Rect(315,221,650,64),audio.MusicVolume);
        Text(new Rect(315,291,650,28),"ГОЛОСА БОССОВ",20,muted);
        float voice=MoonSlider(new Rect(315,333,650,64),audio.VoiceVolume);
        Text(new Rect(315,401,650,28),"ЗВУКОВЫЕ ЭФФЕКТЫ",20,muted);
        float effects=MoonSlider(new Rect(315,442,650,64),game.TowerEffectsVolume);
        if(Mathf.Abs(effects-game.TowerEffectsVolume)>.001f)game.SetTowerEffectsVolume(effects);
        if(Button(new Rect(315,109,210,60),"РУССКИЙ",GameLanguage.Current==GameLanguage.Language.Russian))GameLanguage.Current=GameLanguage.Language.Russian;
        if(Button(new Rect(535,109,210,60),"ҚАЗАҚША",GameLanguage.Current==GameLanguage.Language.Kazakh))GameLanguage.Current=GameLanguage.Language.Kazakh;
        if(Button(new Rect(755,109,210,60),"ENGLISH",GameLanguage.Current==GameLanguage.Language.English))GameLanguage.Current=GameLanguage.Language.English;
        Text(new Rect(878,180,94,28),Mathf.RoundToInt(music*100)+"%",18,gold);
        Text(new Rect(878,291,94,28),Mathf.RoundToInt(voice*100)+"%",18,gold);
        Text(new Rect(878,401,94,28),Mathf.RoundToInt(effects*100)+"%",18,gold);
        if(Button(new Rect(315,512,650,65),"ПОЛИТИКА КОНФИДЕНЦИАЛЬНОСТИ"))policy=true;
        if(Button(new Rect(315,594,315,80),"СБРОС УРОВНЕЙ"))resetPrompt=true;
        if(Button(new Rect(650,594,315,80),"ГОТОВО",true,23)){sound=false;PlayerPrefs.Save();}
        if(Mathf.Abs(music-audio.MusicVolume)>.001f || Mathf.Abs(voice-audio.VoiceVolume)>.001f)audio.SetVolumes(music,voice);
    }
}

