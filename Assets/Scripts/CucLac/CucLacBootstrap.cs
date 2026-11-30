// Tự khởi động game khi bấm Play, trong bất kỳ cảnh nào (ví dụ SampleScene).
// Không cần kéo thả gì vào cảnh.
using UnityEngine;

namespace CucLac
{
    public static class CucLacBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Object.FindAnyObjectByType<CucLacGame>() != null) return;
            var go = new GameObject("CucLacGame");
            go.AddComponent<CucLacGame>();
        }
    }
}
