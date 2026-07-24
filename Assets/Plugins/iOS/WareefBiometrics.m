// WareefBiometrics.m
// Face ID / Touch ID bridge for the diary gate.
//
// evaluatePolicy is asynchronous, so we correlate results back to the C# caller by an integer
// request id and a function-pointer callback. Result codes match WareefsWorld.Platform.BiometricResult:
//   0 = Success, 1 = Failed, 2 = Unavailable.
//
// We prefer LAPolicyDeviceOwnerAuthentication (biometrics OR passcode) so a device without an
// enrolled face still has a deliberate gate rather than an open door.

#import <Foundation/Foundation.h>
#import <LocalAuthentication/LocalAuthentication.h>

typedef void (*WareefBioCallback)(int requestId, int result);

int WareefBiometrics_CanAuthenticate(void) {
    LAContext *context = [[LAContext alloc] init];
    NSError *error = nil;
    BOOL ok = [context canEvaluatePolicy:LAPolicyDeviceOwnerAuthentication error:&error];
    return ok ? 1 : 0;
}

void WareefBiometrics_Authenticate(const char *reasonC, int requestId, WareefBioCallback cb) {
    NSString *reason = reasonC ? [NSString stringWithUTF8String:reasonC] : @"Unlock your diary";
    LAContext *context = [[LAContext alloc] init];

    NSError *error = nil;
    if (![context canEvaluatePolicy:LAPolicyDeviceOwnerAuthentication error:&error]) {
        if (cb) { cb(requestId, 2 /* Unavailable */); }
        return;
    }

    [context evaluatePolicy:LAPolicyDeviceOwnerAuthentication
            localizedReason:reason
                      reply:^(BOOL success, NSError *_Nullable authError) {
        // evaluatePolicy replies on a private queue; hop to main so Unity marshals safely.
        dispatch_async(dispatch_get_main_queue(), ^{
            if (cb) { cb(requestId, success ? 0 /* Success */ : 1 /* Failed */); }
        });
    }];
}
