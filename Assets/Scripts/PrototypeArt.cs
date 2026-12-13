using UnityEngine;

// Small code-drawn prototype markers; character actions use the source-sheet pixels.
public static class PrototypeArt
{
    static readonly Sprite[] kinds=new Sprite[3];
    public static Sprite TowerForKind(int kind)
    {
        if(kind==3)return Tower;
        if(kinds[kind])return kinds[kind];
        var t=new Texture2D(32,40,TextureFormat.RGBA32,false){filterMode=FilterMode.Point};var p=new Color[32*40];
        Color stone=new Color(.55f,.65f,.7f),wood=new Color(.65f,.4f,.23f),dark=new Color(.12f,.17f,.23f),gold=new Color(1,.78f,.35f);
        void R(int x,int y,int w,int h,Color c){for(int yy=y;yy<y+h;yy++)for(int xx=x;xx<x+w;xx++)if(xx>=0 && xx<32 && yy>=0 && yy<40)p[yy*32+xx]=c;}
        R(3,2,26,4,dark);R(5,6,22,3,stone);
        if(kind==0){R(9,9,14,19,stone);R(13,10,5,8,dark);R(6,27,20,5,stone);for(int x=6;x<27;x+=8)R(x,31,4,5,stone);R(14,21,4,5,dark);}
        else if(kind==1){R(7,9,19,5,wood);R(9,14,5,9,dark);R(10,23,18,8,stone);R(24,24,5,6,dark);R(10,29,17,2,gold);R(6,8,6,6,dark);R(21,8,6,6,dark);}
        else{R(8,9,4,18,wood);R(21,9,4,18,wood);R(6,26,21,4,wood);R(10,30,14,3,gold);R(15,30,2,8,gold);R(19,33,5,2,gold);R(23,30,2,4,gold);R(19,28,5,2,gold);}
        var outlined=(Color[])p.Clone();
        for(int y=1;y<39;y++)for(int x=1;x<31;x++)if(p[y*32+x].a==0 && (p[y*32+x-1].a>0 || p[y*32+x+1].a>0 || p[(y-1)*32+x].a>0 || p[(y+1)*32+x].a>0))outlined[y*32+x]=dark;
        t.SetPixels(outlined);t.Apply();return kinds[kind]=Sprite.Create(t,new Rect(0,0,32,40),new Vector2(.5f,2f/40f),32);
    }
    static Sprite tower,white,orb;
    public static Sprite White
    {
        get
        {
            if(!white){var t=new Texture2D(1,1);t.SetPixel(0,0,Color.white);t.Apply();white=Sprite.Create(t,new Rect(0,0,1,1),new Vector2(.5f,.5f),1);}
            return white;
        }
    }
    public static Sprite Orb
    {
        get
        {
            if(!orb)
            {
                var t=new Texture2D(7,7,TextureFormat.RGBA32,false);t.filterMode=FilterMode.Point;
                for(int y=0;y<7;y++)for(int x=0;x<7;x++)t.SetPixel(x,y,(x-3)*(x-3)+(y-3)*(y-3)<=9?new Color(.5f,1,1):Color.clear);
                t.SetPixel(3,3,Color.white);t.Apply();orb=Sprite.Create(t,new Rect(0,0,7,7),new Vector2(.5f,.5f),24);
            }
            return orb;
        }
    }
    public static Sprite Tower
    {
        get
        {
            if(!tower)
            {
                const int w=28,h=36;var t=new Texture2D(w,h,TextureFormat.RGBA32,false);t.filterMode=FilterMode.Point;
                var pixels=new Color[w*h];
                void Rect(int x0,int y0,int x1,int y1,Color c){for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++)pixels[y*w+x]=c;}
                Rect(3,1,24,4,new Color(.13f,.2f,.23f));Rect(5,5,22,8,new Color(.46f,.56f,.59f));
                Rect(8,9,19,23,new Color(.25f,.35f,.43f));Rect(9,10,12,22,new Color(.44f,.57f,.64f));
                Rect(5,22,22,25,new Color(.59f,.71f,.73f));
                for(int y=25;y<35;y++)for(int x=9;x<19;x++)if(Mathf.Abs(x-14)+Mathf.Abs(y-30)*.65f<4)pixels[y*w+x]=new Color(.35f,.95f,.9f);
                Rect(13,27,14,33,new Color(.86f,1,1));t.SetPixels(pixels);t.Apply();
                tower=Sprite.Create(t,new Rect(0,0,w,h),new Vector2(.5f,2f/h),32);
            }
            return tower;
        }
    }
    public static SpriteRenderer Renderer(string name,Transform parent,Sprite sprite,int order,Color color)
    {
        var obj=new GameObject(name);obj.transform.SetParent(parent,false);
        var result=obj.AddComponent<SpriteRenderer>();result.sprite=sprite;result.sortingOrder=order;result.color=color;return result;
    }
}
