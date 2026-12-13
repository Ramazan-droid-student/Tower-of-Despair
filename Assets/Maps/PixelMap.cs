using System.Collections.Generic;
using UnityEngine;

namespace TeamGame.Maps
{
    public enum MapTheme { LeafVillage, PirateIsland, SoulCity }

    public sealed class PixelMap : MonoBehaviour
    {
        public MapTheme theme;
        public int seed = 42;
        public Sprite backgroundSprite;
        public float roadWidth = 1.8f;
        public List<Vector2> route = new List<Vector2>();
        public List<Vector2> buildPads = new List<Vector2>();
        public IReadOnlyList<Vector2> Route => route;
        public IReadOnlyList<Vector2> BuildPads => buildPads;

        void Awake() { if (route.Count == 0) SetDefaults(); Draw(); }

        public void InitializeRoute() { if (route.Count == 0) SetDefaults(); }

        void SetDefaults()
        {
            Vector2 P(float x,float y) => new Vector2(x / 83.6f - 10f, 5.625f - y / 83.6f);
            if (theme == MapTheme.LeafVillage)
            {
                route.AddRange(new [] { P(-20,620),P(170,620),P(360,540),P(500,385),P(620,365),P(810,470),P(970,555),P(1120,530),P(1270,455),P(1380,310),P(1510,280),P(1690,280) });
                buildPads.AddRange(new [] { P(365,350),P(820,285),P(1260,235),P(460,665),P(760,615),P(1320,610) });
            }
            else if (theme == MapTheme.PirateIsland)
            {
                route.AddRange(new [] { P(-20,660),P(220,650),P(410,550),P(510,465),P(625,470),P(780,580),P(890,620),P(1040,560),P(1160,480),P(1330,465),P(1440,360),P(1500,275),P(1690,275) });
                buildPads.AddRange(new [] { P(365,390),P(855,405),P(1215,355),P(490,660),P(855,735),P(1275,635) });
            }
            else
            {
                route.AddRange(new [] { P(-20,620),P(210,615),P(345,535),P(465,390),P(580,370),P(710,420),P(850,545),P(1000,590),P(1140,530),P(1300,405),P(1440,345),P(1690,350) });
                buildPads.AddRange(new [] { P(365,340),P(775,280),P(1100,345),P(460,680),P(780,690),P(1240,680) });
            }
        }

        void Draw()
        {
            if (backgroundSprite != null)
            {
                var renderer = GetComponent<SpriteRenderer>();
                if (renderer == null) renderer = gameObject.AddComponent<SpriteRenderer>();
                renderer.sprite = backgroundSprite;
                renderer.sortingOrder = -100;
                return;
            }
            const int w = 320, h = 180;
            var texture = new Texture2D(w,h,TextureFormat.RGBA32,false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[w*h];
            var ground = theme == MapTheme.PirateIsland ? new Color32(35,151,181,255) : theme == MapTheme.SoulCity ? new Color32(98,99,126,255) : new Color32(61,119,64,255);
            var grass = theme == MapTheme.PirateIsland ? new Color32(220,188,119,255) : theme == MapTheme.SoulCity ? new Color32(180,171,185,255) : new Color32(103,174,82,255);
            var road = theme == MapTheme.SoulCity ? new Color32(215,210,205,255) : theme == MapTheme.PirateIsland ? new Color32(236,210,150,255) : new Color32(210,168,107,255);
            var edge = theme == MapTheme.SoulCity ? new Color32(110,116,109,255) : new Color32(121,92,67,255);
            var rng = new System.Random(seed);
            for (int y=0;y<h;y++) for (int x=0;x<w;x++)
            {
                var p = new Vector2((x+0.5f)/w*20-10,(y+0.5f)/h*11.25f-5.625f);
                float d = DistanceToRoute(p);
                bool island = theme != MapTheme.PirateIsland || Mathf.Abs(p.x) < 8.8f - Mathf.Max(0,p.y)*0.15f;
                Color32 c = island ? grass : ground;
                if (d < roadWidth*0.5f+0.16f) c = edge;
                if (d < roadWidth*0.5f) c = road;
                if (d > roadWidth*0.5f+0.22f && island && rng.Next(12)==0) c = ground;
                if (d < roadWidth*0.5f-0.1f && rng.Next(14)==0) c = theme == MapTheme.SoulCity ? new Color32(174,174,158,255) : new Color32(229,191,132,255);
                foreach (var pad in buildPads)
                {
                    float r = Vector2.Distance(p,pad);
                    if (r < 0.76f) c = edge;
                    if (r < 0.64f) c = grass;
                    if (r < 0.52f && rng.Next(9)==0) c = ground;
                }
                pixels[y*w+x]=c;
            }
            texture.SetPixels32(pixels); texture.Apply();
            var sprite = Sprite.Create(texture,new Rect(0,0,w,h),new Vector2(.5f,.5f),16);
            var background = new GameObject("Pixel map artwork"); background.transform.SetParent(transform,false);
            background.AddComponent<SpriteRenderer>().sprite = sprite;
            AddDecorations();
        }

        float DistanceToRoute(Vector2 p)
        {
            float best = float.MaxValue;
            for (int i=1;i<route.Count;i++)
            {
                Vector2 a=route[i-1], ab=route[i]-a;
                float t=Mathf.Clamp01(Vector2.Dot(p-a,ab)/ab.sqrMagnitude);
                best=Mathf.Min(best,Vector2.Distance(p,a+ab*t));
            }
            return best;
        }

        void AddDecorations()
        {
            var rng = new System.Random(seed+7);
            for (int i=0;i<80;i++)
            {
                var p=new Vector2((float)rng.NextDouble()*19-9.5f,(float)rng.NextDouble()*10.4f-5.2f);
                if (DistanceToRoute(p)<roadWidth*0.5f+0.6f) continue;
                bool nearPad=false;
                foreach(var pad in buildPads) if(Vector2.Distance(p,pad)<1.2f) nearPad=true;
                if(nearPad) continue;
                var go=new GameObject(theme == MapTheme.PirateIsland ? "Palm / rock" : theme == MapTheme.SoulCity ? "Cherry tree / roof" : "Tree / village roof");
                go.transform.SetParent(transform,false); go.transform.localPosition=new Vector3(p.x,p.y,-0.1f);
                int size= rng.Next(0,3)==0 ? 12 : 8;
                var tex=new Texture2D(size,size,TextureFormat.RGBA32,false) { filterMode=FilterMode.Point };
                var color=theme == MapTheme.PirateIsland ? new Color32(39,111,67,255) : theme == MapTheme.SoulCity ? new Color32(232,146,189,255) : new Color32(39,106,55,255);
                var shadow=theme == MapTheme.SoulCity ? new Color32(126,77,112,255) : new Color32(36,76,49,255);
                for(int y=0;y<size;y++) for(int x=0;x<size;x++)
                {
                    float dx=x-size/2f,dy=y-size/2f;
                    tex.SetPixel(x,y,dx*dx+dy*dy<size*size*0.19f ? ((x+y)%5==0?shadow:color) : Color.clear);
                }
                tex.Apply(); go.AddComponent<SpriteRenderer>().sprite=Sprite.Create(tex,new Rect(0,0,size,size),new Vector2(.5f,.5f),8);
            }

        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color=Color.cyan;
            for(int i=1;i<route.Count;i++) Gizmos.DrawLine(route[i-1],route[i]);
            Gizmos.color=Color.yellow;
            foreach(var p in buildPads) Gizmos.DrawWireSphere(p,.65f);
        }
    }
}
