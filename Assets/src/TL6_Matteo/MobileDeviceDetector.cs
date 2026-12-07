using UnityEngine;
using System.Runtime.InteropServices;

public static class MobileDeviceDetector
{
#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")]
    private static extern int IsMobileBrowser();
#endif

    public static bool IsMobile()
    {
#if UNITY_EDITOR
        return false;
#elif UNITY_WEBGL
        return IsMobileBrowser() == 1;
#else
        return Application.isMobilePlatform;
#endif
    }
}