using System;
using System.Threading.Tasks;
using UnityEngine;

namespace ARF.Capture
{
    public interface ICameraCaptureService
    {
        // --- Photo ---
        Task<CaptureResult> TakePhotoAsync();

        // --- Video ---
        bool IsRecording { get; }
        Task<bool> StartRecordingAsync(VideoCaptureSettings settings = null);
        Task<CaptureResult> StopRecordingAsync();
    }

    [Serializable]
    public class CaptureResult
    {
        public bool Success;
        public string FilePath;   // 保存先フルパス
        public string Error;

        public static CaptureResult Ok(string path) => new CaptureResult { Success = true, FilePath = path };
        public static CaptureResult Fail(string error) => new CaptureResult { Success = false, Error = error };
    }

    [Serializable]
    public class VideoCaptureSettings
    {
        public int Width = 1920;
        public int Height = 1080;
        public int FrameRate = 30;
        public int BitrateKbps = 12000;
        public string FileName = null; // null なら自動
    }
}
