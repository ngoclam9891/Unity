using UnityEngine;
using UnityEngine.InputSystem;

namespace ChanhDien
{
    /// <summary>
    /// Gia lap su kien TikTok bang ban phim de xem thu khong can live:
    /// 1 = qua nho (dang huong) | 2 = qua lon (dai le) | 3 = tha tim
    /// 4 = follow (chuong) | 5 = share (mua hoa) | 6 = comment "Nam mo A Di Da Phat"
    /// </summary>
    public class KeyboardSimulator : MonoBehaviour
    {
        static readonly string[] Names = { "Minh An", "Thu Hiền", "Bảo Ngọc", "Quang Huy", "Lan Anh", "Đức Tâm" };
        string N => Names[Random.Range(0, Names.Length)];

        void Update()
        {
            var k = Keyboard.current;
            if (k == null) return;
            if (k.digit1Key.wasPressedThisFrame || k.numpad1Key.wasPressedThisFrame)
                TikTokEvents.Raise(new TikTokEvent { type = "gift", user = N, giftName = "Rose", count = Random.Range(1, 4), diamonds = 1 });
            if (k.digit2Key.wasPressedThisFrame || k.numpad2Key.wasPressedThisFrame)
                TikTokEvents.Raise(new TikTokEvent { type = "gift", user = N, giftName = "Lotus", count = 1, diamonds = 199 });
            if (k.digit3Key.wasPressedThisFrame || k.numpad3Key.wasPressedThisFrame)
                TikTokEvents.Raise(new TikTokEvent { type = "like", user = N, count = Random.Range(3, 15) });
            if (k.digit4Key.wasPressedThisFrame || k.numpad4Key.wasPressedThisFrame)
                TikTokEvents.Raise(new TikTokEvent { type = "follow", user = N });
            if (k.digit5Key.wasPressedThisFrame || k.numpad5Key.wasPressedThisFrame)
                TikTokEvents.Raise(new TikTokEvent { type = "share", user = N });
            if (k.digit6Key.wasPressedThisFrame || k.numpad6Key.wasPressedThisFrame)
                TikTokEvents.Raise(new TikTokEvent { type = "comment", user = N, text = "Nam mô A Di Đà Phật" });
        }
    }
}
