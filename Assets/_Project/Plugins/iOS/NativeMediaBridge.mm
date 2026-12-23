#import <Foundation/Foundation.h>
#import <UIKit/UIKit.h>
#import <AVFoundation/AVFoundation.h>

extern UIViewController *UnityGetGLViewController(void);

typedef void (*HCMediaPickerCallback)(const char *filePath, const char *errorCode);

static void HCInvokeCallback(HCMediaPickerCallback callback, NSString *filePath, NSString *errorCode)
{
    if (callback == NULL) return;
    const char *pathCStr = (filePath != nil && filePath.length > 0) ? filePath.UTF8String : "";
    const char *errCStr = (errorCode != nil && errorCode.length > 0) ? errorCode.UTF8String : "";
    callback(pathCStr, errCStr);
}

static UIImage *HCNormalizeAndResizeImage(UIImage *image, int maxDim)
{
    if (image == nil) return nil;

    CGFloat srcW = image.size.width;
    CGFloat srcH = image.size.height;
    if (srcW <= 0.0 || srcH <= 0.0) return nil;

    CGFloat limit = (CGFloat)(maxDim > 0 ? maxDim : 512);
    CGFloat scale = 1.0;
    if (srcW > limit || srcH > limit)
    {
        scale = MIN(limit / srcW, limit / srcH);
    }

    CGSize targetSize = CGSizeMake(MAX(1.0, round(srcW * scale)), MAX(1.0, round(srcH * scale)));

    UIGraphicsImageRendererFormat *format = [UIGraphicsImageRendererFormat defaultFormat];
    format.scale = 1.0;
    format.opaque = NO;
    UIGraphicsImageRenderer *renderer = [[UIGraphicsImageRenderer alloc] initWithSize:targetSize format:format];

    // Drawing UIImage automatically bakes all UIImageOrientation cases into upright pixels.
    return [renderer imageWithActions:^(UIGraphicsImageRendererContext * _Nonnull rendererContext) {
        (void)rendererContext;
        [image drawInRect:CGRectMake(0.0, 0.0, targetSize.width, targetSize.height)];
    }];
}

@interface HCImagePickerController : UIImagePickerController
@end

@implementation HCImagePickerController

- (UIInterfaceOrientationMask)supportedInterfaceOrientations
{
    return UIInterfaceOrientationMaskLandscape;
}

- (BOOL)shouldAutorotate
{
    return YES;
}

@end

@interface HCMediaPickerDelegate : NSObject <UIImagePickerControllerDelegate, UINavigationControllerDelegate>
@property (nonatomic, assign) HCMediaPickerCallback callback;
@property (nonatomic, assign) int maxDimension;
@end

static HCMediaPickerDelegate *s_activeDelegate = nil;

@implementation HCMediaPickerDelegate

- (void)finishWithPath:(NSString *)path error:(NSString *)error
{
    HCMediaPickerCallback cb = self.callback;
    self.callback = NULL;
    s_activeDelegate = nil;
    HCInvokeCallback(cb, path, error);
}

- (void)imagePickerController:(UIImagePickerController *)picker didFinishPickingMediaWithInfo:(NSDictionary<UIImagePickerControllerInfoKey, id> *)info
{
    UIImage *original = info[UIImagePickerControllerOriginalImage];
    int maxDim = self.maxDimension;

    [picker dismissViewControllerAnimated:YES completion:^{
        if (original == nil)
        {
            [self finishWithPath:@"" error:@"LOAD_FAILED"];
            return;
        }

        UIImage *upright = HCNormalizeAndResizeImage(original, maxDim);
        if (upright == nil)
        {
            [self finishWithPath:@"" error:@"LOAD_FAILED"];
            return;
        }

        NSData *pngData = UIImagePNGRepresentation(upright);
        if (pngData == nil || pngData.length == 0)
        {
            [self finishWithPath:@"" error:@"LOAD_FAILED"];
            return;
        }

        long long ms = (long long)([[NSDate date] timeIntervalSince1970] * 1000.0);
        NSString *fileName = [NSString stringWithFormat:@"hc_media_%lld.png", ms];
        NSString *fullPath = [NSTemporaryDirectory() stringByAppendingPathComponent:fileName];

        if ([pngData writeToFile:fullPath atomically:YES])
        {
            [self finishWithPath:fullPath error:@""];
        }
        else
        {
            [self finishWithPath:@"" error:@"LOAD_FAILED"];
        }
    }];
}

- (void)imagePickerControllerDidCancel:(UIImagePickerController *)picker
{
    [picker dismissViewControllerAnimated:YES completion:^{
        [self finishWithPath:@"" error:@"CANCELLED"];
    }];
}

@end

static void HCPresentPicker(UIImagePickerControllerSourceType sourceType, int maxDimension, HCMediaPickerCallback callback, NSString *presentErrorCode)
{
    UIViewController *root = UnityGetGLViewController();
    if (root == nil)
    {
        HCInvokeCallback(callback, @"", presentErrorCode);
        return;
    }

    if (s_activeDelegate != nil)
    {
        HCInvokeCallback(callback, @"", @"BUSY");
        return;
    }

    HCMediaPickerDelegate *delegate = [[HCMediaPickerDelegate alloc] init];
    delegate.callback = callback;
    delegate.maxDimension = maxDimension > 0 ? maxDimension : 512;
    s_activeDelegate = delegate;

    HCImagePickerController *picker = [[HCImagePickerController alloc] init];
    picker.delegate = delegate;
    picker.sourceType = sourceType;
    picker.allowsEditing = NO;
    picker.modalPresentationStyle = UIModalPresentationFullScreen;

    if (picker.popoverPresentationController != nil)
    {
        picker.popoverPresentationController.sourceView = root.view;
        picker.popoverPresentationController.sourceRect = CGRectMake(
            CGRectGetMidX(root.view.bounds),
            CGRectGetMidY(root.view.bounds),
            1.0,
            1.0);
    }

    @try
    {
        [root presentViewController:picker animated:YES completion:nil];
    }
    @catch (NSException *exception)
    {
        (void)exception;
        s_activeDelegate = nil;
        HCInvokeCallback(callback, @"", presentErrorCode);
    }
}

extern "C" void _HablaConmigo_MediaPickFromGallery(int maxDimension, HCMediaPickerCallback callback)
{
    dispatch_async(dispatch_get_main_queue(), ^{
        if (![UIImagePickerController isSourceTypeAvailable:UIImagePickerControllerSourceTypePhotoLibrary])
        {
            HCInvokeCallback(callback, @"", @"LOAD_FAILED");
            return;
        }
        HCPresentPicker(UIImagePickerControllerSourceTypePhotoLibrary, maxDimension, callback, @"LOAD_FAILED");
    });
}

extern "C" void _HablaConmigo_MediaCaptureFromCamera(int maxDimension, HCMediaPickerCallback callback)
{
    dispatch_async(dispatch_get_main_queue(), ^{
        if (![UIImagePickerController isSourceTypeAvailable:UIImagePickerControllerSourceTypeCamera])
        {
            HCInvokeCallback(callback, @"", @"NO_CAMERA");
            return;
        }

        AVAuthorizationStatus status = [AVCaptureDevice authorizationStatusForMediaType:AVMediaTypeVideo];
        if (status == AVAuthorizationStatusAuthorized)
        {
            HCPresentPicker(UIImagePickerControllerSourceTypeCamera, maxDimension, callback, @"FALLBACK_WEBCAM");
        }
        else if (status == AVAuthorizationStatusNotDetermined)
        {
            [AVCaptureDevice requestAccessForMediaType:AVMediaTypeVideo completionHandler:^(BOOL granted) {
                dispatch_async(dispatch_get_main_queue(), ^{
                    if (granted)
                    {
                        HCPresentPicker(UIImagePickerControllerSourceTypeCamera, maxDimension, callback, @"FALLBACK_WEBCAM");
                    }
                    else
                    {
                        HCInvokeCallback(callback, @"", @"PERMISSION_DENIED");
                    }
                });
            }];
        }
        else
        {
            HCInvokeCallback(callback, @"", @"PERMISSION_DENIED");
        }
    });
}
