using System;
using System.IO;
using System.Threading.Tasks;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace ARF.Capture
{
    /// <summary>
    /// ARCameraManager から XRCpuImage を取得し、PNG として保存する実装。
    /// 画面解像度ではなく、CPUイメージの生解像度で保存可能。
    /// </summary>
    public class UnityPhotoCaptureService : MonoBehaviour, ICameraCaptureService
    {
        [SerializeField] ARCameraManager cameraManager;

        public bool IsRecording => false;

        string OutputDir =>
#if UNITY_EDITOR
            Application.dataPath; // エディタ検証用（任意の場所に変更可）
#else
            Application.persistentDataPath;
#endif

        void Awake()
        {
            if (!cameraManager) cameraManager = FindAnyObjectByType<ARCameraManager>();
        }

        public async Task<CaptureResult> TakePhotoAsync()
        {
            if (cameraManager == null)
                return CaptureResult.Fail("ARCameraManager not set.");

            if (!cameraManager.TryAcquireLatestCpuImage(out var cpuImage))
                return CaptureResult.Fail("Failed to acquire CPU image.");

            try
            {
                // RGBA32 で変換（回転/ミラーは自動補正）
                var conversionParams = new XRCpuImage.ConversionParams
                {
                    inputRect = new RectInt(0, 0, cpuImage.width, cpuImage.height),
                    outputDimensions = new Vector2Int(cpuImage.width, cpuImage.height),
                    outputFormat = TextureFormat.RGBA32,
                    transformation = XRCpuImage.Transformation.MirrorY // 一般的に必要。端末により調整
                };

                // バッファ確保
                int size = cpuImage.GetConvertedDataSize(conversionParams);
                var buffer = new NativeArray<byte>(size, Allocator.Temp);
                cpuImage.Convert(conversionParams, new IntPtr(buffer.GetUnsafePtr()), buffer.Length);

                // Texture2D に反映して PNG 化
                var tex = new Texture2D(conversionParams.outputDimensions.x, conversionParams.outputDimensions.y, TextureFormat.RGBA32, false);
                tex.LoadRawTextureData(buffer);
                tex.Apply();

                var bytes = tex.EncodeToPNG();
                UnityEngine.Object.Destroy(tex);
                buffer.Dispose();

                // 保存
                var fileName = $"ARPhoto_{DateTime.Now:yyyyMMdd_HHmmss}.png";
                var path = Path.Combine(OutputDir, fileName);
                File.WriteAllBytes(path, bytes);

                return CaptureResult.Ok(path);
            }
            catch (Exception ex)
            {
                return CaptureResult.Fail(ex.Message);
            }
            finally
            {
                cpuImage.Dispose();
            }
        }

        public Task<bool> StartRecordingAsync(VideoCaptureSettings settings = null)
        {
            // 動画は未実装（スタブサービスをご利用ください）
            return Task.FromResult(false);
        }

        public Task<CaptureResult> StopRecordingAsync()
        {
            return Task.FromResult(CaptureResult.Fail("Video not implemented in UnityPhotoCaptureService."));
        }
    }
}
