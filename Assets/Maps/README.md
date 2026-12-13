# Pixel map module

Unity 6000.6.0f1. Open the three scenes in `Assets/Maps/Scenes` and press Play. Each uses its own complete 1672 × 941 pixel art landscape background with point filtering. The editor generator is **Tools > Team Game > Create Three Pixel Maps**; running it again overwrites these three map scenes.

`PixelMap.Route` lists world-space waypoints from the left entrance to the right exit, following the visible road. Enemy movement should follow these points in order. `PixelMap.BuildPads` lists six tower placement centers per scene. Both collections use world-space coordinates; placement and enemy scripts can read them directly. The three scenes are reusable locations; waves and balance can vary across eight stages.

Owner: map/level contributor. Other team systems should read the public route and pad collections. The map module supplies location backgrounds and music; enemies, placement interactions, waves, menu and phone build belong to teammates.

Three original procedural music loops live in `Assets/Maps/Audio`. Each scene has a looping 2D AudioSource at volume 0.8 with Play On Awake enabled; the camera has an Audio Listener. Unity 6 stores the clip reference in `m_Resource` in scene YAML. The Python generator is included for revisions; WAV files are already generated and do not require Python in Unity. Check actual speaker output and mobile build audio during team integration.
