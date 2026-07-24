// WareefKeychain.m
// Keychain bridge for Wareef's World. Stores the 32-byte save/diary keys in the iOS Keychain.
//
// Why the Keychain and not NSUserDefaults/PlayerPrefs: defaults are a plist in the app sandbox,
// readable on a jailbroken device. The Keychain is hardware-backed and, for the diary item, gated
// by biometric access control so the OS itself refuses to hand the key back without a Face ID match.
//
// The diary key uses kSecAttrAccessibleWhenUnlockedThisDeviceOnly + a biometric access control flag,
// so it never syncs to iCloud and never leaves this device.

#import <Foundation/Foundation.h>
#import <Security/Security.h>
#import <LocalAuthentication/LocalAuthentication.h>

static NSString *WareefService(void) { return @"com.wareefstudio.wareefsworld"; }

// Returns a heap-allocated C string the caller (Mono marshaller) copies; freed here on next call
// is unsafe, so we strdup and accept the small, one-per-key leak over a use-after-free.
static char *CopyCString(NSString *value) {
    if (value == nil) { return NULL; }
    const char *utf8 = [value UTF8String];
    if (utf8 == NULL) { return NULL; }
    return strdup(utf8);
}

// Plain C functions (Objective-C has C linkage by default) so DllImport("__Internal")
// resolves the unmangled symbol names.

char *WareefKeychain_Read(const char *accountC, int biometric) {
    NSString *account = [NSString stringWithUTF8String:accountC];

    NSMutableDictionary *query = [NSMutableDictionary dictionary];
    query[(__bridge id)kSecClass] = (__bridge id)kSecClassGenericPassword;
    query[(__bridge id)kSecAttrService] = WareefService();
    query[(__bridge id)kSecAttrAccount] = account;
    query[(__bridge id)kSecReturnData] = @YES;
    query[(__bridge id)kSecMatchLimit] = (__bridge id)kSecMatchLimitOne;

    if (biometric) {
        LAContext *context = [[LAContext alloc] init];
        context.localizedReason = @"Unlock your diary";
        query[(__bridge id)kSecUseAuthenticationContext] = context;
    }

    CFTypeRef result = NULL;
    OSStatus status = SecItemCopyMatching((__bridge CFDictionaryRef)query, &result);
    if (status != errSecSuccess || result == NULL) {
        return NULL;
    }

    NSData *data = (__bridge_transfer NSData *)result;
    NSString *value = [[NSString alloc] initWithData:data encoding:NSUTF8StringEncoding];
    return CopyCString(value);
}

int WareefKeychain_Write(const char *accountC, const char *valueC, int biometric) {
    NSString *account = [NSString stringWithUTF8String:accountC];
    NSData *value = [[NSString stringWithUTF8String:valueC] dataUsingEncoding:NSUTF8StringEncoding];

    // Delete any existing item first so this is an upsert.
    NSMutableDictionary *deleteQuery = [NSMutableDictionary dictionary];
    deleteQuery[(__bridge id)kSecClass] = (__bridge id)kSecClassGenericPassword;
    deleteQuery[(__bridge id)kSecAttrService] = WareefService();
    deleteQuery[(__bridge id)kSecAttrAccount] = account;
    SecItemDelete((__bridge CFDictionaryRef)deleteQuery);

    NSMutableDictionary *add = [NSMutableDictionary dictionary];
    add[(__bridge id)kSecClass] = (__bridge id)kSecClassGenericPassword;
    add[(__bridge id)kSecAttrService] = WareefService();
    add[(__bridge id)kSecAttrAccount] = account;
    add[(__bridge id)kSecValueData] = value;

    if (biometric) {
        // Require biometric presence to read this item back; device-only, never synced.
        CFErrorRef acError = NULL;
        SecAccessControlRef access = SecAccessControlCreateWithFlags(
            kCFAllocatorDefault,
            kSecAttrAccessibleWhenUnlockedThisDeviceOnly,
            kSecAccessControlBiometryCurrentSet,
            &acError);
        if (access == NULL) {
            return -2;
        }
        add[(__bridge id)kSecAttrAccessControl] = (__bridge_transfer id)access;
    } else {
        add[(__bridge id)kSecAttrAccessible] = (__bridge id)kSecAttrAccessibleAfterFirstUnlockThisDeviceOnly;
    }

    OSStatus status = SecItemAdd((__bridge CFDictionaryRef)add, NULL);
    return (status == errSecSuccess) ? 0 : -1;
}
