using UnityEngine;

public static class MobileFrameRate
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void UnlockFrameRate()
    {
        QualitySettings.vSyncCount = 0;
        int refresh = Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value);
        Application.targetFrameRate = refresh >= 60 ? refresh : 120;
    }
}
