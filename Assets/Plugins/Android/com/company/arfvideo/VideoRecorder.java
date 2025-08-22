package com.company.arfvideo;

import android.app.Activity;
import android.media.MediaCodec;
import android.media.MediaCodecInfo;
import android.media.MediaFormat;
import android.media.MediaMuxer;
import android.util.Log;

import java.io.IOException;
import java.nio.ByteBuffer;

public class VideoRecorder {
    private static final String TAG = "ARFVideoRecorder";
    private static MediaCodec codec;
    private static MediaMuxer muxer;
    private static int trackIndex = -1;
    private static boolean muxerStarted = false;
    private static int width, height, fps, bitrate;
    private static long ptsUs = 0;
    private static long frameDurationUs = 0;

    public static boolean start(Activity activity, int w, int h, int fr, int brKbps, String path) {
        width = w; height = h; fps = fr; bitrate = brKbps * 1000;
        frameDurationUs = 1_000_000L / Math.max(1, fps);
        ptsUs = 0;
        try {
            MediaFormat format = MediaFormat.createVideoFormat("video/avc", width, height);
            format.setInteger(MediaFormat.KEY_COLOR_FORMAT, MediaCodecInfo.CodecCapabilities.COLOR_FormatYUV420Flexible);
            format.setInteger(MediaFormat.KEY_BIT_RATE, bitrate);
            format.setInteger(MediaFormat.KEY_FRAME_RATE, fps);
            format.setInteger(MediaFormat.KEY_I_FRAME_INTERVAL, 1);

            codec = MediaCodec.createEncoderByType("video/avc");
            codec.configure(format, null, null, MediaCodec.CONFIGURE_FLAG_ENCODE);
            codec.start();

            muxer = new MediaMuxer(path, MediaMuxer.OutputFormat.MUXER_OUTPUT_MPEG_4);
            trackIndex = -1;
            muxerStarted = false;
            Log.i(TAG, "start ok: " + path);
            return true;
        } catch (IOException e) {
            Log.e(TAG, "start failed", e);
            return false;
        }
    }

    // RGBA8888 -> I420 (YUV420 planar) 簡易変換（CPU）。パフォーマンスは高くありません。
    private static void rgbaToI420(byte[] rgba, byte[] y, byte[] u, byte[] v, int w, int h) {
        int index = 0;
        int yIndex = 0;
        int uIndex = 0;
        int vIndex = 0;
        for (int j = 0; j < h; j++) {
            for (int i = 0; i < w; i++) {
                int r = rgba[index] & 0xFF;
                int g = rgba[index + 1] & 0xFF;
                int b = rgba[index + 2] & 0xFF;
                index += 4;

                int yy = (int)( 0.257*r + 0.504*g + 0.098*b + 16);
                int uu = (int)(-0.148*r - 0.291*g + 0.439*b + 128);
                int vv = (int)( 0.439*r - 0.368*g - 0.071*b + 128);

                y[yIndex++] = (byte)(yy < 0 ? 0 : (yy > 255 ? 255 : yy));
                if ((j % 2 == 0) && (i % 2 == 0)) {
                    u[uIndex++] = (byte)(uu < 0 ? 0 : (uu > 255 ? 255 : uu));
                    v[vIndex++] = (byte)(vv < 0 ? 0 : (vv > 255 ? 255 : vv));
                }
            }
        }
    }

    public static boolean appendFrameBytes(byte[] rgba) {
        if (codec == null) return false;

        int ySize = width * height;
        int uvW = width / 2;
        int uvH = height / 2;
        int uSize = uvW * uvH;
        int vSize = uSize;
        byte[] y = new byte[ySize];
        byte[] u = new byte[uSize];
        byte[] v = new byte[vSize];
        rgbaToI420(rgba, y, u, v, width, height);

        int inputIndex = codec.dequeueInputBuffer(10000);
        if (inputIndex >= 0) {
            ByteBuffer in = codec.getInputBuffer(inputIndex);
            if (in == null) return false;
            in.clear();
            // I420を一時的にNV12へまとめて渡す（一部実装ではI420直接不可のため）
            // ここでは Y + UV(交互) に簡易変換
            in.put(y);
            for (int i = 0; i < u.length; i++) {
                in.put(u[i]);
                in.put(v[i]);
            }
            codec.queueInputBuffer(inputIndex, 0, in.position(), ptsUs, 0);
            ptsUs += frameDurationUs;
        }

        MediaCodec.BufferInfo info = new MediaCodec.BufferInfo();
        while (true) {
            int outIndex = codec.dequeueOutputBuffer(info, 0);
            if (outIndex == MediaCodec.INFO_OUTPUT_FORMAT_CHANGED) {
                if (muxerStarted) return false;
                MediaFormat newFormat = codec.getOutputFormat();
                trackIndex = muxer.addTrack(newFormat);
                muxer.start();
                muxerStarted = true;
            } else if (outIndex >= 0) {
                ByteBuffer out = codec.getOutputBuffer(outIndex);
                if ((info.flags & MediaCodec.BUFFER_FLAG_CODEC_CONFIG) != 0) {
                    info.size = 0;
                }
                if (info.size != 0 && muxerStarted) {
                    out.position(info.offset);
                    out.limit(info.offset + info.size);
                    muxer.writeSampleData(trackIndex, out, info);
                }
                codec.releaseOutputBuffer(outIndex, false);
                if ((info.flags & MediaCodec.BUFFER_FLAG_END_OF_STREAM) != 0) break;
            } else {
                break;
            }
        }
        return true;
    }

    public static boolean stop() {
        try {
            if (codec != null) {
                codec.signalEndOfInputStream(); // for surface mode, here no-op
                MediaCodec.BufferInfo info = new MediaCodec.BufferInfo();
                int outIndex;
                do {
                    outIndex = codec.dequeueOutputBuffer(info, 10000);
                    if (outIndex >= 0) {
                        ByteBuffer out = codec.getOutputBuffer(outIndex);
                        if (info.size != 0 && muxerStarted) {
                            out.position(info.offset);
                            out.limit(info.offset + info.size);
                            muxer.writeSampleData(trackIndex, out, info);
                        }
                        codec.releaseOutputBuffer(outIndex, false);
                    }
                } while (outIndex >= 0);

                codec.stop();
                codec.release();
                codec = null;
            }
            if (muxer != null) {
                if (muxerStarted) muxer.stop();
                muxer.release();
                muxer = null;
            }
            muxerStarted = false;
            return true;
        } catch (Exception e) {
            Log.e(TAG, "stop failed", e);
            return false;
        }
    }
}
