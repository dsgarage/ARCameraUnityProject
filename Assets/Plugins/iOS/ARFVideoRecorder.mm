#import "ARFVideoRecorder.h"
#import <CoreVideo/CoreVideo.h>

@interface ARFVideoRecorder()
@property(nonatomic,strong) AVAssetWriter *writer;
@property(nonatomic,strong) AVAssetWriterInput *input;
@property(nonatomic,strong) AVAssetWriterInputPixelBufferAdaptor *adaptor;
@property(nonatomic,assign) int width;
@property(nonatomic,assign) int height;
@property(nonatomic,assign) int fps;
@property(nonatomic,assign) CMTime frameDuration;
@property(nonatomic,assign) int64_t frameCount;
@end

@implementation ARFVideoRecorder

- (BOOL)startWithWidth:(int)width height:(int)height fps:(int)fps bitrateKbps:(int)bitrate path:(NSString*)path
{
    self.width = width; self.height = height; self.fps = fps;
    self.frameDuration = CMTimeMake(1, fps);
    self.frameCount = 0;

    NSError *error = nil;
    NSURL *url = [NSURL fileURLWithPath:path];
    [[NSFileManager defaultManager] removeItemAtURL:url error:nil];

    self.writer = [AVAssetWriter assetWriterWithURL:url fileType:AVFileTypeMPEG4 error:&error];
    if (error) return NO;

    NSDictionary *compress = @{
        AVVideoAverageBitRateKey: @(bitrate * 1000),
        AVVideoProfileLevelKey: AVVideoProfileLevelH264HighAutoLevel
    };
    NSDictionary *settings = @{
        AVVideoCodecKey: AVVideoCodecTypeH264,
        AVVideoWidthKey: @(width),
        AVVideoHeightKey: @(height),
        AVVideoCompressionPropertiesKey: compress
    };
    self.input = [AVAssetWriterInput assetWriterInputWithMediaType:AVMediaTypeVideo outputSettings:settings];
    self.input.expectsMediaDataInRealTime = YES;

    NSDictionary *attrs = @{
        (NSString*)kCVPixelBufferPixelFormatTypeKey: @(kCVPixelFormatType_32BGRA),
        (NSString*)kCVPixelBufferWidthKey: @(width),
        (NSString*)kCVPixelBufferHeightKey: @(height),
        (NSString*)kCVPixelFormatOpenGLESCompatibility: @YES
    };
    self.adaptor = [AVAssetWriterInputPixelBufferAdaptor assetWriterInputPixelBufferAdaptorWithAssetWriterInput:self.input sourcePixelBufferAttributes:attrs];

    if ([self.writer canAddInput:self.input]) [self.writer addInput:self.input];
    else return NO;

    [self.writer startWriting];
    [self.writer startSessionAtSourceTime:kCMTimeZero];
    return YES;
}

- (BOOL)appendRGBAFrame:(const uint8_t*)data length:(int)length
{
    if (!self.input || !self.input.readyForMoreMediaData) return NO;

    CVPixelBufferRef pb;
    NSDictionary *attrs = @{
        (NSString*)kCVPixelBufferPixelFormatTypeKey: @(kCVPixelFormatType_32BGRA),
        (NSString*)kCVPixelBufferWidthKey: @(self.width),
        (NSString*)kCVPixelBufferHeightKey: @(self.height),
    };
    CVReturn rc = CVPixelBufferCreate(kCFAllocatorDefault, self.width, self.height, kCVPixelFormatType_32BGRA, (__bridge CFDictionaryRef)attrs, &pb);
    if (rc != kCVReturnSuccess) return NO;

    CVPixelBufferLockBaseAddress(pb, 0);
    void *dst = CVPixelBufferGetBaseAddress(pb);
    size_t bytesPerRow = CVPixelBufferGetBytesPerRow(pb);
    size_t rowBytes = self.width * 4;
    // コピー（行ごと）
    for (int y = 0; y < self.height; ++y) {
        memcpy((uint8_t*)dst + y * bytesPerRow, data + y * rowBytes, rowBytes);
    }
    CVPixelBufferUnlockBaseAddress(pb, 0);

    CMTime pts = CMTimeMultiply(self.frameDuration, (int32_t)self.frameCount++);
    BOOL ok = [self.adaptor appendPixelBuffer:pb withPresentationTime:pts];
    CVPixelBufferRelease(pb);
    return ok;
}

- (BOOL)finish
{
    [self.input markAsFinished];
    __block BOOL done = NO;
    [self.writer finishWritingWithCompletionHandler:^{
        done = YES;
    }];
    // Wait simple (not ideal)
    while(!done) { [NSThread sleepForTimeInterval:0.01]; }
    return self.writer.status == AVAssetWriterStatusCompleted;
}

@end

static ARFVideoRecorder* g_rec = nil;

bool VideoRecorder_InitIOS(int width, int height, int fps, int bitrateKbps, const char* path)
{
    @autoreleasepool {
        g_rec = [ARFVideoRecorder new];
        NSString *p = [NSString stringWithUTF8String:path];
        return [g_rec startWithWidth:width height:height fps:fps bitrateKbps:bitrateKbps path:p];
    }
}

bool VideoRecorder_AppendFrameIOS(const void* rgba32, int length)
{
    @autoreleasepool {
        if (!g_rec) return false;
        return [g_rec appendRGBAFrame:(const uint8_t*)rgba32 length:length];
    }
}

bool VideoRecorder_FinishIOS(void)
{
    @autoreleasepool {
        if (!g_rec) return false;
        bool ok = [g_rec finish];
        g_rec = nil;
        return ok;
    }
}
