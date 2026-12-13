using System;
using UnityEngine;
using TeamGame.Maps;

public static class MobRoster
{
    public static string UniverseName(MapTheme theme)
    {
        return theme==MapTheme.PirateIsland?"ONE PIECE":theme==MapTheme.SoulCity?"BLEACH":"NARUTO";
    }
    public static BossDefinition[] Load(MapTheme theme=MapTheme.LeafVillage)
    {
        string[] folders={"FootSoldier","Scout","Heavy"};
        string[] names=theme==MapTheme.PirateIsland?new[]{"Пират","Сабельщик","Громила"}:theme==MapTheme.SoulCity?new[]{"Пустой","Дзибакурай","Менос"}:new[]{"Ниндзя","Разведчик","Тяжёлый ниндзя"};
        string prefix=theme==MapTheme.PirateIsland?"OnePiece/":theme==MapTheme.SoulCity?"Bleach/":"";
        float[] health={96,54,240};
        float[] speed={1.035f,1.665f,.675f};
        Color[] colors={new Color(.9f,.65f,.35f),new Color(.8f,.5f,.9f),new Color(.45f,.85f,.5f)};
        var result=new BossDefinition[3];
        for(int i=0;i<result.Length;i++)
        {
            var textures=Resources.LoadAll<Texture2D>("Mobs/"+prefix+folders[i]);
            Array.Sort(textures,(a,b)=>String.CompareOrdinal(a.name,b.name));
            if(textures.Length<2)throw new InvalidOperationException("Missing mob movement: "+prefix+folders[i]);
            var data=ScriptableObject.CreateInstance<BossDefinition>();
            data.name=folders[i];data.displayName=names[i];data.universe="ОБЫЧНЫЙ МОБ · "+UniverseName(theme);
            data.maxHealth=health[i];data.speed=speed[i];data.accent=colors[i];
            data.nativeFacingLeft=true;data.framesPerSecond=i==1?10:8;
            data.visualScale=.42f;
            data.walkFrames=new Sprite[textures.Length];
            for(int n=0;n<textures.Length;n++)
            {
                if(textures[n].width!=112 || textures[n].height!=96)throw new InvalidOperationException("Mob texture must retain 112 x 96 pixels: "+textures[n].name);
                textures[n].filterMode=FilterMode.Point;textures[n].wrapMode=TextureWrapMode.Clamp;
                data.walkFrames[n]=Sprite.Create(textures[n],new Rect(0,0,textures[n].width,textures[n].height),new Vector2(.5f,2f/96f),36,0,SpriteMeshType.FullRect);
            }
            result[i]=data;
        }
        return result;
    }
}
