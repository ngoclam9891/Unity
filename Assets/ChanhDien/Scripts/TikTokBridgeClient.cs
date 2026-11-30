using System;
using System.IO;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace ChanhDien
{
    /// <summary>
    /// Ket noi toi Tools/tiktok-bridge (Node) qua WebSocket, nhan su kien TikTok Live.
    /// Tu dong ket noi lai neu bridge chua chay.
    /// </summary>
    public class TikTokBridgeClient : MonoBehaviour
    {
        public string url = "ws://127.0.0.1:8787";
        public static string Status { get; private set; } = "bridge offline";

        CancellationTokenSource cts;
        ClientWebSocket ws;

        async void Start()
        {
            cts = new CancellationTokenSource();
            var token = cts.Token;
            while (!token.IsCancellationRequested)
            {
                try
                {
                    ws = new ClientWebSocket();
                    Status = "dang ket noi bridge...";
                    await ws.ConnectAsync(new Uri(url), token);
                    Status = "da ket noi TikTok bridge";
                    await ReceiveLoop(ws, token);
                }
                catch (Exception)
                {
                    // bridge chua chay -> thu lai
                }
                finally
                {
                    ws?.Dispose();
                    ws = null;
                }
                if (token.IsCancellationRequested) break;
                Status = "bridge offline (dung phim 1-6 de thu)";
                try { await Task.Delay(3000, token); } catch (TaskCanceledException) { break; }
            }
        }

        async Task ReceiveLoop(ClientWebSocket socket, CancellationToken token)
        {
            var buf = new byte[8192];
            var ms = new MemoryStream();
            while (socket.State == WebSocketState.Open && !token.IsCancellationRequested)
            {
                var res = await socket.ReceiveAsync(new ArraySegment<byte>(buf), token);
                if (res.MessageType == WebSocketMessageType.Close) break;
                ms.Write(buf, 0, res.Count);
                if (!res.EndOfMessage) continue;
                string json = Encoding.UTF8.GetString(ms.ToArray());
                ms.SetLength(0);
                // async void Start chay tren SynchronizationContext cua Unity -> dang o main thread
                try
                {
                    var e = JsonUtility.FromJson<TikTokEvent>(json);
                    if (e != null && !string.IsNullOrEmpty(e.type)) TikTokEvents.Raise(e);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning("[ChanhDien] JSON loi: " + ex.Message + "\n" + json);
                }
            }
        }

        void OnDestroy()
        {
            cts?.Cancel();
            try { ws?.Abort(); } catch { }
        }
    }
}
