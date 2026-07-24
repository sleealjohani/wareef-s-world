#nullable enable
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using AOT;
using WareefsWorld.Core;

namespace WareefsWorld.Platform
{
    /// <summary>
    /// iOS <see cref="IBiometricService"/> over <c>LAContext</c>. In the editor it resolves
    /// immediately as success so the diary flow is exercisable without a device.
    /// </summary>
    /// <remarks>
    /// The native prompt is asynchronous, so results are correlated back to their caller by request id
    /// through a static callback — IL2CPP requires the callback be a static method tagged
    /// <see cref="MonoPInvokeCallbackAttribute"/>, which is why the pending continuations live in a
    /// static map rather than on the instance. The editor branch returning success is a development
    /// convenience only; on device the real gate always runs.
    /// </remarks>
    public sealed class BiometricService : IBiometricService
    {
        private static readonly Dictionary<int, Action<BiometricResult>> Pending = new();
        private static int _nextId = 1;

        public bool CanAuthenticate
        {
            get
            {
#if UNITY_IOS && !UNITY_EDITOR
                return WareefBiometrics_CanAuthenticate() != 0;
#else
                return true;
#endif
            }
        }

        public void Authenticate(string reason, Action<BiometricResult> onComplete)
        {
            if (onComplete == null) throw new ArgumentNullException(nameof(onComplete));

#if UNITY_IOS && !UNITY_EDITOR
            int id = _nextId++;
            Pending[id] = onComplete;
            WareefBiometrics_Authenticate(reason, id, OnNativeResult);
#else
            Log.Verbose("Biometric prompt auto-succeeds in editor.");
            onComplete(BiometricResult.Success);
#endif
        }

#if UNITY_IOS && !UNITY_EDITOR
        private delegate void BioCallback(int requestId, int result);

        [DllImport("__Internal")] private static extern int WareefBiometrics_CanAuthenticate();
        [DllImport("__Internal")] private static extern void WareefBiometrics_Authenticate(string reason, int requestId, BioCallback cb);

        [MonoPInvokeCallback(typeof(BioCallback))]
        private static void OnNativeResult(int requestId, int result)
        {
            if (!Pending.TryGetValue(requestId, out var cb)) return;
            Pending.Remove(requestId);
            cb((BiometricResult)result);
        }
#endif
    }

    /// <summary>Deterministic fake for tests: replies with whatever result it was configured to give.</summary>
    public sealed class FakeBiometricService : IBiometricService
    {
        private readonly BiometricResult _result;
        public FakeBiometricService(BiometricResult result) => _result = result;
        public bool CanAuthenticate => _result != BiometricResult.Unavailable;
        public void Authenticate(string reason, Action<BiometricResult> onComplete) => onComplete(_result);
    }
}
