#import <Foundation/Foundation.h>
#import <AVFoundation/AVFoundation.h>

@interface ARFVideoRecorder : NSObject
- (BOOL)startWithWidth:(int)width height:(int)height fps:(int)fps bitrateKbps:(int)bitrate path:(NSString*)path;
- (BOOL)appendRGBAFrame:(const uint8_t*)data length:(int)length;
- (BOOL)finish;
@end

#ifdef __cplusplus
extern "C" {
#endif
    bool VideoRecorder_InitIOS(int width, int height, int fps, int bitrateKbps, const char* path);
    bool VideoRecorder_AppendFrameIOS(const void* rgba32, int length);
    bool VideoRecorder_FinishIOS(void);
#ifdef __cplusplus
}
#endif
