using System;

namespace ChanhDien
{
    /// <summary>Su kien chuan hoa tu TikTok Live (bridge gui JSON dung dang nay).</summary>
    [Serializable]
    public class TikTokEvent
    {
        public string type;      // gift | like | follow | share | comment
        public string user;
        public string giftName;
        public int count = 1;
        public int diamonds;
        public string text;
    }

    public static class TikTokEvents
    {
        public static event Action<TikTokEvent> OnEvent;
        public static void Raise(TikTokEvent e) => OnEvent?.Invoke(e);
    }
}
