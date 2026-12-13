using System.Collections.Generic;
using UnityEngine;

public class BossAudioDirector : MonoBehaviour
{
    sealed class Request {public BossDefinition speaker;public AudioClip clip;public string line;}
    public PrototypeGame game;
    public float MusicVolume { get; private set; }
    public float VoiceVolume { get; private set; }
    public int PlayedVoiceCount { get; private set; }
    public int QueuedVoiceCount=>queue.Count;
    public float VoicePosition=>voice?voice.time:0;
    public bool IsThemePlaying=>theme && theme.isPlaying;
    public float ThemePosition=>theme?theme.time:0;
    public bool IsSpeaking=>current!=null;
    public BossDefinition CurrentSpeaker=>current==null?null:current.speaker;
    public string Quote=>current==null?null:current.line;
    public string Subtitle=>current==null?null:current.speaker.displayName+" — "+current.line;
    public float CaptionAge { get; private set; }
    public string ThemeId { get; private set; }
    public int AvailableVoiceCount=>Count("Voice");
    public int AvailableThemeCount=>Count("Theme");
    int Count(string slot){int n=0;foreach(string id in new[]{"Madara","Doflamingo","Aizen"})if(Resources.Load<AudioClip>("BossAudio/"+id+"/"+slot))n++;return n;}
    AudioSource voice,theme;AudioSource[] mapMusic;float[] originalVolumes;bool[] musicWasPlaying;
    readonly Queue<Request> queue=new Queue<Request>();
    readonly HashSet<BossAbilityController> announced=new HashSet<BossAbilityController>();
    readonly Dictionary<string,AudioClip> clips=new Dictionary<string,AudioClip>();
    AudioClip menuClip,battleClip;
    bool wasPaused,voiceWasPlaying,themeWasPlaying;float themeGain,captionRemaining;Request current;
    public void Initialize(PrototypeGame controller)
    {
        game=controller;MusicVolume=PlayerPrefs.GetFloat("ToD.MusicVolume",.45f);VoiceVolume=PlayerPrefs.GetFloat("ToD.VoiceVolume",.85f);
        voice=gameObject.AddComponent<AudioSource>();voice.playOnAwake=false;voice.spatialBlend=0;
        theme=gameObject.AddComponent<AudioSource>();theme.playOnAwake=false;theme.loop=true;theme.spatialBlend=0;
        mapMusic=game.route.mapSource?game.route.mapSource.GetComponents<AudioSource>():new AudioSource[0];
        originalVolumes=new float[mapMusic.Length];musicWasPlaying=new bool[mapMusic.Length];
        menuClip=Clip("LevelAudio/Menu");battleClip=Clip("LevelAudio/Battle");
        var levelTheme=menuClip;
        for(int i=0;i<mapMusic.Length;i++)
        {
            originalVolumes[i]=mapMusic[i].volume;
            if(levelTheme)
            {
                mapMusic[i].Stop();mapMusic[i].clip=levelTheme;mapMusic[i].loop=true;
                originalVolumes[i]=.65f;mapMusic[i].volume=0;mapMusic[i].Play();
            }
        }
    }
    AudioClip Clip(string path){if(!clips.TryGetValue(path,out var clip)){clip=Resources.Load<AudioClip>(path);clips[path]=clip;}return clip;}
    public void FocusBoss(BossDefinition definition)
    {
        var profile=BossAbilityCatalog.For(definition);if(profile==null || ThemeId==profile.id)return;
        ThemeId=profile.id;theme.clip=Clip("BossAudio/"+profile.id+"/Theme");
        if(theme.clip){themeGain=0;theme.volume=0;theme.Play();}else theme.Stop();
    }
    public void ClearTheme(){ThemeId=null;theme.Stop();}
    public void AbilityActivated(BossAbilityController ability)
    {
        if(!announced.Add(ability))return;
        FocusBoss(ability.Owner.definition);
        string id=ability.Profile.id;
        string line=id=="Aizen"?"Добро пожаловать в моё Общество душ.":id=="Madara"?"Взгляни на реальность…":"Я пришёл спасти эту страну… Моё имя — Донкихот Дофламинго!";
        queue.Enqueue(new Request{speaker=ability.Owner.definition,clip=Clip("BossAudio/"+id+"/Voice"),line=line});
    }
    public void SetVolumes(float music,float speech)
    {
        MusicVolume=Mathf.Clamp01(music);VoiceVolume=Mathf.Clamp01(speech);
        PlayerPrefs.SetFloat("ToD.MusicVolume",MusicVolume);PlayerPrefs.SetFloat("ToD.VoiceVolume",VoiceVolume);
    }
    public void ResetForWave()
    {
        queue.Clear();announced.Clear();current=null;captionRemaining=0;CaptionAge=0;PlayedVoiceCount=0;ThemeId=null;
        if(voice)voice.Stop();if(theme)theme.Stop();
    }
    void Update()
    {
        if(!game)return;
        var desired=game.State==CampaignState.Selection?menuClip:battleClip;
        if(desired && !game.Paused)foreach(var source in mapMusic)
            if(source && source.clip!=desired){source.Stop();source.clip=desired;source.volume=0;source.Play();}
        if(game.Paused!=wasPaused)
        {
            if(game.Paused)
            {
                voiceWasPlaying=voice.isPlaying;themeWasPlaying=theme.isPlaying;voice.Pause();theme.Pause();
                for(int i=0;i<mapMusic.Length;i++){musicWasPlaying[i]=mapMusic[i] && mapMusic[i].isPlaying;if(mapMusic[i])mapMusic[i].Pause();}
            }
            else
            {
                if(voiceWasPlaying)voice.UnPause();if(themeWasPlaying)theme.UnPause();
                for(int i=0;i<mapMusic.Length;i++)if(mapMusic[i] && musicWasPlaying[i])mapMusic[i].UnPause();
            }
            wasPaused=game.Paused;
        }
        if(game.Paused)return;
        if(!game.Running){if(theme.isPlaying)theme.Stop();if(voice.isPlaying)voice.Stop();queue.Clear();current=null;}
        if(current!=null)
        {
            CaptionAge+=Time.unscaledDeltaTime;captionRemaining-=Time.unscaledDeltaTime;
            if(captionRemaining<=0 && !voice.isPlaying)current=null;
        }
        if(current==null && queue.Count>0)
        {
            current=queue.Dequeue();CaptionAge=0;captionRemaining=current.clip?Mathf.Max(4,current.clip.length):5;
            if(current.clip){voice.clip=current.clip;voice.volume=VoiceVolume;voice.Play();PlayedVoiceCount++;}
        }
        voice.volume=VoiceVolume;
        float duck=IsSpeaking?.16f:1;
        themeGain=Mathf.MoveTowards(themeGain,MusicVolume*duck,Time.unscaledDeltaTime*1.5f);theme.volume=themeGain;
        float background=MusicVolume*duck*(theme.isPlaying?0:1);
        for(int i=0;i<mapMusic.Length;i++)if(mapMusic[i])mapMusic[i].volume=Mathf.MoveTowards(mapMusic[i].volume,originalVolumes[i]*background,Time.unscaledDeltaTime*2);
    }
    void OnDestroy(){if(mapMusic!=null)for(int i=0;i<mapMusic.Length;i++)if(mapMusic[i])mapMusic[i].volume=originalVolumes[i];}
}
