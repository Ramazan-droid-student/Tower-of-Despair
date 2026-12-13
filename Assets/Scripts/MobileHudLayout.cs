using UnityEngine;

public static class MobileHudLayout
{
    // Unity safeArea uses bottom-left coordinates; IMGUI uses top-left.
    public static Rect Viewport(float screenWidth,float screenHeight,Rect safe)
    {
        if(safe.width<=0 || safe.height<=0)safe=new Rect(0,0,screenWidth,screenHeight);
        float scale=Mathf.Min(safe.width/1280f,safe.height/720f);
        return new Rect(safe.x+(safe.width-1280*scale)/2,screenHeight-safe.yMax+(safe.height-720*scale)/2,1280*scale,720*scale);
    }
}
