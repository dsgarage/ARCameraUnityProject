using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;

namespace ARF.Capture
{
    /// <summary>
    /// UIから呼び出す制御例。写真ボタン/動画開始・停止ボタンを想定。
    /// </summary>
    public class CaptureController : MonoBehaviour
    {
        [Header("References")]
        public ARCameraManager arCameraManager;
        public Text statusText;

        [Header("Services (assign one)")]
        public UnityPhotoCaptureService photoService;
        public VideoCaptureStubService videoService;

        ICameraCaptureService activePhotoSvc => (ICameraCaptureService)photoService;
        ICameraCaptureService activeVideoSvc => (ICameraCaptureService)videoService;

        void Reset()
        {
            arCameraManager = FindAnyObjectByType<ARCameraManager>();
            photoService = FindAnyObjectByType<UnityPhotoCaptureService>();
            videoService = FindAnyObjectByType<VideoCaptureStubService>();
        }

        public async void TakePhoto()
        {
            if (activePhotoSvc == null) { SetStatus("Photo service not set."); return; }
            SetStatus("Taking photo..."); 
            var res = await activePhotoSvc.TakePhotoAsync();
            SetStatus(res.Success ? $"Saved: {res.FilePath}" : $"Error: {res.Error}");
        }

        public async void StartVideo()
        {
            if (activeVideoSvc == null) { SetStatus("Video service not set."); return; }
            var ok = await activeVideoSvc.StartRecordingAsync(new VideoCaptureSettings());
            SetStatus(ok ? "Recording..." : "Failed to start recording.");
        }

        public async void StopVideo()
        {
            if (activeVideoSvc == null) { SetStatus("Video service not set."); return; }
            var res = await activeVideoSvc.StopRecordingAsync();
            SetStatus(res.Success ? $"Saved: {res.FilePath}" : $"Error: {res.Error}");
        }

        void SetStatus(string msg)
        {
            if (statusText) statusText.text = msg;
            Debug.Log($"[CaptureController] {msg}");
        }
    }
}
