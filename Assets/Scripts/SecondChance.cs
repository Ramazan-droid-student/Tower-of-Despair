using UnityEngine;

// Google demo units only. JNI calls are absent from Windows and Editor players.
internal static class AndroidAds
{
    internal static bool Available {
        get {
#if UNITY_ANDROID && !UNITY_EDITOR
            return !failed;
#else
            return false;
#endif
        }
    }
#if UNITY_ANDROID && !UNITY_EDITOR
    static bool failed;
    static AndroidJavaClass bridge;
    static AndroidJavaClass Bridge=>bridge??(bridge=new AndroidJavaClass("com.towerofdesire.ads.RewardBridge"));
    static AndroidJavaObject Activity(){
        using(var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            return player.GetStatic<AndroidJavaObject>("currentActivity");
    }
    static void Error(System.Exception e){failed=true;Debug.LogWarning("AdMob: "+e.Message);}
#endif
    internal static void Banner(bool show,int bottom){
#if UNITY_ANDROID && !UNITY_EDITOR
        if(!Available)return;
        try{using(var activity=Activity())Bridge.CallStatic("setBanner",activity,show,bottom);}
        catch(System.Exception e){Error(e);}
#endif
    }
    internal static void Watch(string token){
#if UNITY_ANDROID && !UNITY_EDITOR
        try{using(var activity=Activity())Bridge.CallStatic("watch",activity,token);}
        catch(System.Exception e){Error(e);}
#endif
    }
    internal static void Interstitial(){
#if UNITY_ANDROID && !UNITY_EDITOR
        if(!Available)return;
        try{using(var activity=Activity())Bridge.CallStatic("showInterstitial",activity);}
        catch(System.Exception e){Error(e);}
#endif
    }
    internal static void Cancel(string token){
#if UNITY_ANDROID && !UNITY_EDITOR
        if(!Available || token==null)return;
        try{Bridge.CallStatic("cancel",token);}catch(System.Exception e){Error(e);}
#endif
    }
    internal static string Poll(){
#if UNITY_ANDROID && !UNITY_EDITOR
        if(Available)try{return Bridge.CallStatic<string>("poll");}catch(System.Exception e){Error(e);}
#endif
        return null;
    }
}
public partial class PrototypeGame
{
    internal enum Rescue { None, Offer, Loading, Showing, Failed, Granted }
    internal Rescue Chance {get;private set;}
    internal bool UsedRescue {get;private set;}
    string adToken;
    float requestAt;
    bool bannerOn;
    int bottomInset;
    internal void SetBanner(bool show){
        show &= AndroidAds.Available;
        int inset=Mathf.RoundToInt(Screen.safeArea.yMin);
        if(show==bannerOn && (!show || bottomInset==inset))return;
        bannerOn=show;bottomInset=inset;
        AndroidAds.Banner(show,inset);
    }
    void ResetAd(){
        AndroidAds.Cancel(adToken);
        adToken=null;Chance=Rescue.None;
    }
    internal void RequestRescue(){
        if(Chance!=Rescue.Offer && Chance!=Rescue.Failed)return;
        adToken=System.Guid.NewGuid().ToString("N");
        Chance=Rescue.Loading;requestAt=Time.realtimeSinceStartup;
        AndroidAds.Watch(adToken);
    }
    internal void ShowInterstitialAd(){
        AndroidAds.Interstitial();
    }
    internal void EndAttempt(){
        if(Chance==Rescue.Showing || Chance==Rescue.Granted || Chance==Rescue.None)return;
        ClearActors();State=CampaignState.Defeat;SetPaused(false);
        if(Lives==0)ShowInterstitialAd();
    }
    internal void ResumeRescue(){
        if(Chance!=Rescue.Granted)return;
        ResetAd();SetPaused(false);
    }
    void ProcessAdEvent(string message){
        if(adToken==null || !message.StartsWith(adToken+":",System.StringComparison.Ordinal))return;
        switch(message.Substring(adToken.Length+1)){
            case "showing":
                if(Chance==Rescue.Loading)Chance=Rescue.Showing;
                break;
            case "earned":
                if(Chance!=Rescue.Showing || UsedRescue || Lives!=0 || BossEscaped || !Running)return;
                Lives=2;UsedRescue=true;
                break;
            case "closed":
            case "failed":
                ResetAd();Chance=UsedRescue?Rescue.Granted:Rescue.Failed;
                break;
        }
    }
    void PollAds(){
        if(adToken==null)return;
        string msg;
        while((msg=AndroidAds.Poll())!=null)ProcessAdEvent(msg);
        if(Chance==Rescue.Loading && (!AndroidAds.Available || Time.realtimeSinceStartup-requestAt>25)){
            ResetAd();Chance=Rescue.Failed;
        }
    }

#if !UNITY_ANDROID || UNITY_EDITOR
    internal void TestRescueEvents(){
        void Require(bool ok){if(!ok)throw new System.Exception("Reward gating failed");}
        StartLevel(0);Lives=0;SetPaused(true);Chance=Rescue.Loading;adToken="test1";
        ProcessAdEvent("test1:failed");Require(Lives==0 && Chance==Rescue.Failed);
        adToken="test2";Chance=Rescue.Loading;
        ProcessAdEvent("test2:showing");ProcessAdEvent("test2:closed");
        Require(Lives==0 && !UsedRescue);
        adToken="test3";Chance=Rescue.Loading;
        ProcessAdEvent("test2:earned");Require(Lives==0);
        ProcessAdEvent("test3:showing");ProcessAdEvent("test3:earned");ProcessAdEvent("test3:earned");
        Require(Lives==2 && UsedRescue && Paused);
        ProcessAdEvent("test3:closed");ResumeRescue();Require(!Paused && Chance==Rescue.None && Lives==2);
        ShowLevelSelect();Debug.Log("TOWER_REWARD_PASS: simulated events / failed / closed / stale / duplicate / +2");
    }
#endif
}
