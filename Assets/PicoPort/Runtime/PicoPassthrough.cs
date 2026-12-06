using Unity.XR.PXR;
using UnityEngine;

namespace FPVSim
{
    /// <summary>
    /// PICO video seethrough for the mixed-reality room (XRRig.SetPassthrough calls this; on the Quest the same
    /// call drives Meta's passthrough). Taken over from MrSaber: the guardian blocks seethrough on PICO, so it is
    /// switched off while seethrough is on, and PXR_Manager's flag is set too, because PICO resets seethrough
    /// on pause and re-applies only that flag on resume.
    /// </summary>
    public static class PicoPassthrough
    {
        public static bool On { get; private set; }

        public static void Set(bool on)
        {
            On = on;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                if (on && PXR_Boundary.GetEnabled()) PXR_Plugin.Boundary.UPxr_SetGuardianSystemDisable(true);
                PXR_Manager.EnableVideoSeeThrough = on;
                PXR_MixedReality.EnableVideoSeeThrough(on);
            }
            catch (System.Exception e) { Debug.LogWarning("[FPV] PICO-Passthrough: " + e.Message); }
#endif
        }

        /// <summary>After standby / the system menu: PICO switches seethrough off by itself.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var go = new GameObject("[PICO] Passthrough");
            Object.DontDestroyOnLoad(go);
            go.AddComponent<Keeper>();
        }

        sealed class Keeper : MonoBehaviour
        {
            void OnApplicationFocus(bool focus) { if (focus && On) Set(true); }
            void OnApplicationPause(bool paused) { if (!paused && On) Set(true); }
        }
    }
}
