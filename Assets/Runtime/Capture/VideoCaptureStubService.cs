using System.Threading.Tasks;
using UnityEngine;

namespace ARF.Capture
{
    /// <summary>
    /// 動画録画のスタブ。のちに iOS/Android ネイティブへ置換するための雛形。
    /// </summary>
    public class VideoCaptureStubService : MonoBehaviour, ICameraCaptureService
    {
        public bool IsRecording { get; private set; }

        public async Task<CaptureResult> TakePhotoAsync()
        {
            // 写真は UnityPhotoCaptureService を使ってください
            return CaptureResult.Fail("Use UnityPhotoCaptureService for photos.");
        }

        public async Task<bool> StartRecordingAsync(VideoCaptureSettings settings = null)
        {
            // TODO: ここをネイティブ実装に差し替え
            IsRecording = true;
            Debug.Log("[VideoCaptureStubService] StartRecordingAsync: stub started");
            return true;
        }

        public async Task<CaptureResult> StopRecordingAsync()
        {
            if (!IsRecording) return CaptureResult.Fail("Not recording.");
            IsRecording = false;
            // TODO: ファイルパスは実装時に返す
            return CaptureResult.Ok("PATH/TO/VIDEO.mp4");
        }
    }
}
