// WareefPrivacyShield.m
// App-switcher privacy shield for the diary.
//
// iOS takes a snapshot of the app when it resigns active, and that snapshot is what shows in the
// multitasking switcher. If the diary is on screen, that snapshot would leak its contents. This
// plugin installs an opaque cover over the key window the instant the app resigns active, and
// removes it when the app becomes active again — but only while the shield is armed, so the room
// itself is not needlessly hidden.
//
// It self-installs on load via notification observers, so no Unity scene object has to stay alive
// for the guarantee to hold. C# arms/disarms it through WareefPrivacyShield_SetEnabled.

#import <Foundation/Foundation.h>
#import <UIKit/UIKit.h>

static BOOL sShieldArmed = NO;
static UIView *sCoverView = nil;

static UIWindow *WareefKeyWindow(void) {
    UIWindow *keyWindow = nil;
    for (UIScene *scene in UIApplication.sharedApplication.connectedScenes) {
        if ([scene isKindOfClass:[UIWindowScene class]]) {
            UIWindowScene *windowScene = (UIWindowScene *)scene;
            for (UIWindow *w in windowScene.windows) {
                if (w.isKeyWindow) { keyWindow = w; break; }
            }
        }
    }
    return keyWindow;
}

static void WareefAddCover(void) {
    if (!sShieldArmed || sCoverView != nil) { return; }
    UIWindow *window = WareefKeyWindow();
    if (window == nil) { return; }

    UIBlurEffect *blur = [UIBlurEffect effectWithStyle:UIBlurEffectStyleSystemMaterial];
    UIVisualEffectView *cover = [[UIVisualEffectView alloc] initWithEffect:blur];
    cover.frame = window.bounds;
    cover.autoresizingMask = UIViewAutoresizingFlexibleWidth | UIViewAutoresizingFlexibleHeight;
    [window addSubview:cover];
    sCoverView = cover;
}

static void WareefRemoveCover(void) {
    [sCoverView removeFromSuperview];
    sCoverView = nil;
}

@interface WareefPrivacyShieldInstaller : NSObject
@end

@implementation WareefPrivacyShieldInstaller

+ (void)load {
    NSNotificationCenter *nc = [NSNotificationCenter defaultCenter];
    [nc addObserverForName:UIApplicationWillResignActiveNotification
                    object:nil queue:[NSOperationQueue mainQueue]
                usingBlock:^(NSNotification *_) { WareefAddCover(); }];
    [nc addObserverForName:UIApplicationDidBecomeActiveNotification
                    object:nil queue:[NSOperationQueue mainQueue]
                usingBlock:^(NSNotification *_) { WareefRemoveCover(); }];
}

@end

void WareefPrivacyShield_SetEnabled(int enabled) {
    sShieldArmed = (enabled != 0);
    // If disarming while already covered (e.g. diary closed in background), drop it on return.
    if (!sShieldArmed) {
        dispatch_async(dispatch_get_main_queue(), ^{ WareefRemoveCover(); });
    }
}
