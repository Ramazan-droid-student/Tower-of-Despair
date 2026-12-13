using UnityEngine;

public sealed class BossIdentityHud
{
    public sealed class Theme
    {
        public string id;
        public Color border,light,fill,dark,ghost;
        public Texture2D frame,portrait,emblem,background,ornament;
    }
    static readonly Theme[] themes=new Theme[3];
    BossWalker actor;float previous,trail,hitAge;int tick=-1;
    static Color C(string hex){ColorUtility.TryParseHtmlString(hex,out var c);return c;}
    public static Theme For(BossDefinition boss)
    {
        int index=boss.universe=="ONE PIECE"?1:boss.universe=="BLEACH"?2:0;
        if(themes[index]!=null)return themes[index];
        var theme=new Theme{id=new[]{"Madara","Doflamingo","Aizen"}[index],
            border=C(new[]{"#897a79","#d9af58","#b9dbe4"}[index]),
            light=C(new[]{"#ff8d81","#ffd6f4","#edffff"}[index]),
            fill=C(new[]{"#b82946","#e34e9d","#9c59e9"}[index]),
            dark=C(new[]{"#1d1a27","#2d1831","#112b41"}[index]),
            ghost=C(new[]{"#d99b5a","#e9b574","#a391eb"}[index])};
        theme.portrait=Resources.Load<Texture2D>("UI/BossPortraits/"+theme.id);
        theme.background=Resources.Load<Texture2D>("UI/BossDialogueBackgrounds/"+(index==0?"MadaraWideV3":theme.id));
        theme.ornament=Resources.Load<Texture2D>("UI/BossHealthFrames/"+theme.id);
        if(theme.ornament)theme.ornament.filterMode=FilterMode.Point;
        if(theme.background)theme.background.filterMode=FilterMode.Point;
        if(theme.portrait)theme.portrait.filterMode=FilterMode.Point;
        theme.frame=MakeFrame(theme,index);theme.emblem=MakeEmblem(theme,index);return themes[index]=theme;
    }
    static Texture2D MakeFrame(Theme t,int kind)
    {
        const int w=480,h=78;var pixels=new Color[w*h];
        void R(int x,int y,int width,int height,Color c){for(int yy=y;yy<y+height;yy++)for(int xx=x;xx<x+width;xx++)if(xx>=0 && yy>=0 && xx<w && yy<h)pixels[(h-1-yy)*w+xx]=c;}
        R(4,3,472,72,C("#070b16"));R(2,7,476,64,t.border);R(6,5,468,68,t.border);R(7,8,466,62,t.dark);
        R(8,8,464,1,Color.Lerp(t.border,Color.white,.3f));R(7,68,466,2,C("#070b16"));
        if(kind==0)
        {
            for(int x=66;x<464;x+=38){R(x,3,21,4,C("#44434b"));R(x+3,2,15,2,t.border);R(x+6,4,2,3,t.light);}
            R(3,21,4,37,t.fill);R(3,22,1,35,t.light);
            for(int x=80;x<421;x+=29){R(x,67,19,2,C("#5d343e"));R(x,66,2,5,t.border);}
        }
        else if(kind==1)
        {
            for(int x=69;x<470;x+=16){R(x,2,10,4,t.fill);R(x+2,0,7,3,t.light);R(x+5,0,1,8,C("#8c386b"));}
            for(int x=72;x<417;x+=13){R(x,67,8,1,t.light);R(x+2,65,1,5,t.border);}
            R(3,13,3,51,t.fill);R(4,13,1,51,t.light);
        }
        else
        {
            R(7,5,466,3,t.light);R(3,14,4,49,t.light);R(473,14,4,49,t.light);
            for(int x=81;x<450;x+=61){R(x,4,3,3,t.dark);R(x+2,7,3,3,t.dark);R(x+4,10,2,2,t.light);}
            R(74,67,344,1,t.fill);R(90,69,311,1,t.border);
        }
        var tex=new Texture2D(w,h,TextureFormat.RGBA32,false){filterMode=FilterMode.Point};tex.SetPixels(pixels);tex.Apply();return tex;
    }
    static Texture2D MakeEmblem(Theme t,int kind)
    {
        const int size=24;var tex=new Texture2D(size,size,TextureFormat.RGBA32,false){filterMode=FilterMode.Point};
        for(int y=0;y<size;y++)for(int x=0;x<size;x++)
        {
            float dx=x-11.5f,dy=y-11.5f,d=dx*dx+dy*dy;Color c=Color.clear;
            if(kind==0 && d<116){c=d>83?t.border:t.fill;if(d<12)c=C("#110c19");for(int n=0;n<3;n++){float a=n*Mathf.PI*2/3;float px=11.5f+Mathf.Cos(a)*6,py=11.5f+Mathf.Sin(a)*6;if((x-px)*(x-px)+(y-py)*(y-py)<7)c=C("#110c19");}}
            if(kind==1){if(y>7 && y<16 && ((x>0 && x<10)||(x>13 && x<23)))c=t.light;if(y>9 && y<14 && ((x>2 && x<8)||(x>15 && x<21)))c=t.fill;if(y==12 && x>=9 && x<=14)c=t.border;}
            if(kind==2 && Mathf.Abs(dx)+Mathf.Abs(dy)<12){c=Mathf.Abs(dx)+Mathf.Abs(dy)>9?t.border:t.fill;if(d<21)c=t.light;}
            tex.SetPixel(x,y,c);
        }
        tex.Apply();return tex;
    }
    static void R(Rect r,Color c){var old=GUI.color;GUI.color=c;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=old;}
    public void Draw(PrototypeGame game,BossWalker boss)
    {
        var t=For(boss.definition);float ratio=boss.Health/boss.definition.maxHealth;
        if(actor!=boss){actor=boss;previous=trail=ratio;hitAge=5;}
        if(tick!=Time.frameCount)
        {
            if(ratio<previous){trail=Mathf.Max(trail,previous);hitAge=0;}
            float dt=game.Paused?0:Time.unscaledDeltaTime;hitAge+=dt;
            if(hitAge>.3f)trail=Mathf.MoveTowards(trail,ratio,dt*.4f);previous=ratio;tick=Time.frameCount;
        }
        // Full ornament stays visible: do not crop this sprite to the old 78px strip.
        const float x=345,y=17,width=570,height=128;
        GUI.DrawTexture(new Rect(x,y,width,height),t.ornament?t.ornament:t.frame,ScaleMode.StretchToFill);
        // Each sprite has its own empty well; keep runtime text/fill inside it.
        bool madara=t.id=="Madara",pirate=t.id=="Doflamingo";
        float left=madara?72:pirate?106:100,barWidth=madara?426:pirate?358:370;
        float nameY=madara?74:pirate?55:63,barY=madara?96:pirate?80:88;
        PixelGameFont.Label(new Rect(x+left+1,y+nameY+1,barWidth,20),boss.definition.displayName.ToUpperInvariant(),18,Color.black,true);
        PixelGameFont.Label(new Rect(x+left,y+nameY,barWidth,20),boss.definition.displayName.ToUpperInvariant(),18,t.light,true);
        Rect bar=new Rect(x+left,y+barY,barWidth,12);
        R(new Rect(bar.x-2,bar.y-2,bar.width+4,bar.height+4),C("#030812"));
        R(new Rect(bar.x-1,bar.y-1,bar.width+2,bar.height+2),t.border);R(bar,C("#101423"));
        float fill=Mathf.Round(barWidth*Mathf.Clamp01(ratio));
        R(new Rect(bar.x,bar.y,barWidth*trail,bar.height),t.ghost);
        R(new Rect(bar.x,bar.y,fill,3),t.light);R(new Rect(bar.x,bar.y+3,fill,6),t.fill);
        R(new Rect(bar.x,bar.y+9,fill,3),Color.Lerp(t.fill,Color.black,.35f));
        string health=Mathf.CeilToInt(boss.Health)+" / "+Mathf.CeilToInt(boss.definition.maxHealth);
        PixelGameFont.Label(new Rect(bar.x+1,bar.y+2,bar.width,10),health,11,Color.black,true);
        PixelGameFont.Label(new Rect(bar.x,bar.y+1,bar.width,10),health,11,Color.white,true);
        if(boss.Ability.ShieldRemaining>0)R(new Rect(bar.x,bar.y+bar.height+3,bar.width*boss.Ability.ShieldRemaining/Mathf.Max(1,boss.Ability.Profile.shieldPoints),2),C("#62bdff"));
    }
}
