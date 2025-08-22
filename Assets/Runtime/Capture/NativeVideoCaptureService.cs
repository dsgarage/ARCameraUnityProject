using System;
using System.Collections;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace ARF.Capture
{
    /// <summary>
    /// ネイティブ側で動画エンコード（iOS: AVAssetWriter / Android: MediaCodec）。
    /// Unity側では RenderTexture から AsyncGPUReadback で RGBA32 を取得し、
    /// ネイティブに逐次フレームを渡して書き出します。
    /// </summary>
    public class NativeVideoCaptureService : MonoBehaviour, ICameraCaptureService
    {
        [Header("Source")]
        [Tooltip("録画対象のRenderTexture（例：ARカメラの出力）")]
        public RenderTexture source;

        [Header("Settings")]
        public int width = 1920;
        public int height = 1080;
        public int frameRate = 30;
        public int bitrateKbps = 12000;

        bool recording;
        string outputPath;
        float frameInterval;
        float nextFrameTime;
        Texture2D readTex;

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern bool VideoRecorder_InitIOS(int width, int height, int fps, int bitrateKbps, string path);
        [DllImport("__Internal")] private static extern bool VideoRecorder_AppendFrameIOS(IntPtr rgba32, int length);
        [DllImport("__Internal")] private static extern bool VideoRecorder_FinishIOS();
#endif

        public bool IsRecording => recording;

        public Task<CaptureResult> TakePhotoAsync()
        {
            return Task.FromResult(CaptureResult.Fail("Use UnityPhotoCaptureService for photos."));
        }

        public async Task<bool> StartRecordingAsync(VideoCaptureSettings settings = null)
        {
            if (recording) return false;
            if (!source)
            {
                Debug.LogError("[NativeVideoCapture] Source RenderTexture not set.");
                return false;
            }

            var s = settings ?? new VideoCaptureSettings { Width = width, Height = height, FrameRate = frameRate, BitrateKbps = bitrateKbps };
            width = s.Width; height = s.Height; frameRate = s.FrameRate; bitrateKbps = s.BitrateKbps;
            outputPath = Path.Combine(Application.persistentDataPath, string.IsNullOrEmpty(s.FileName) ? $"ARVideo_{DateTime.Now:yyyyMMdd_HHmmss}.mp4" : s.FileName);
            frameInterval = 1f / Mathf.Max(1, frameRate);
            nextFrameTime = Time.unscaledTime;

            // 開始
#if UNITY_ANDROID && !UNITY_EDITOR
            using (var jc = new AndroidJavaClass("com.company.arfvideo.VideoRecorder"))
            {
                var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
                bool ok = jc.CallStatic<bool>("start", activity, width, height, frameRate, bitrateKbps, outputPath);
                if (!ok) return false;
            }
#elif UNITY_IOS && !UNITY_EDITOR
            bool ok = VideoRecorder_InitIOS(width, height, frameRate, bitrateKbps, outputPath);
            if (!ok) return false;
#else
            Debug.Log("[NativeVideoCapture] Editor stub start.");
#endif
            // 読み出し用
            if (readTex == null || readTex.width != width || readTex.height != height)
            {
                if (readTex) Destroy(readTex);
                readTex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            }

            recording = true;
            StartCoroutine(CaptureLoop());
            return true;
        }

        IEnumerator CaptureLoop()
        {
            var tmp = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32);
            while (recording)
            {
                if (Time.unscaledTime >= nextFrameTime)
                {
                    nextFrameTime += frameInterval;

                    // source -> tmp にリサイズブリット
                    Graphics.Blit(source, tmp);

                    // 非同期GPUリードバック
                    var req = AsyncGPUReadback.Request(tmp, 0, TextureFormat.RGBA32);
                    yield return new WaitUntil(() => req.done);
                    if (req.hasError)
                    {
                        Debug.LogWarning("[NativeVideoCapture] GPU readback error.");
                        continue;
                    }

                    var data = req.GetData<byte>();
                    // iOS/Android に RGBA32 を渡す
#if UNITY_ANDROID && !UNITY_EDITOR
                    using (var jc = new AndroidJavaClass("com.company.arfvideo.VideoRecorder"))
                    {
                        bool ok = jc.CallStatic<bool>("appendFrameBytes", data.ToArray());
                        if (!ok) Debug.LogWarning("[NativeVideoCapture] appendFrame failed.");
                    }
#elif UNITY_IOS && !UNITY_EDITOR
                    unsafe
                    {
                        fixed (byte* p = data.ToArray())
                        {
                            var ok = VideoRecorder_AppendFrameIOS((IntPtr)p, data.Length);
                            if (!ok) Debug.LogWarning("[NativeVideoCapture] appendFrame failed.");
                        }
                    }
#else
                    // Editor: 何もしない
#endif
                }
                yield return null;
            }
            RenderTexture.ReleaseTemporary(tmp);
        }

        public async Task<CaptureResult> StopRecordingAsync()
        {
            if (!recording) return CaptureResult.Fail("Not recording.");
            recording = false;

#if UNITY_ANDROID && !UNITY_EDITOR
            using (var jc = new AndroidJavaClass("com.company.arfvideo.VideoRecorder"))
            {
                bool ok = jc.CallStatic<bool>("stop");
                if (!ok) return CaptureResult.Fail("Stop failed.");
            }
#elif UNITY_IOS && !UNITY_EDITOR
            bool ok = VideoRecorder_FinishIOS();
            if (!ok) return CaptureResult.Fail("Finish failed.");
#else
            Debug.Log("[NativeVideoCapture] Editor stub stop.");
#endif
            return CaptureResult.Ok(outputPath);
        }
    }
}
