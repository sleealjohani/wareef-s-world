#nullable enable
using System.Diagnostics;
using UnityEngine;

namespace WareefsWorld.Core
{
    /// <summary>Severity for <see cref="Log"/>. Ordered so a single threshold gates output.</summary>
    public enum LogLevel
    {
        Verbose = 0,
        Info = 1,
        Warning = 2,
        Error = 3,
        Off = 4,
    }

    /// <summary>
    /// A leveled logging facade that compiles away in release builds.
    /// </summary>
    /// <remarks>
    /// Why not call <see cref="UnityEngine.Debug"/> directly: <c>Debug.Log</c> strings are
    /// built and marshalled even when nobody reads them, and they ship in the release IPA where
    /// they leak internal state and cost CPU. The <see cref="ConditionalAttribute"/> on the
    /// verbose/info/warn entry points means the compiler removes the call — arguments and all —
    /// unless <c>WAREEF_LOGGING</c> is defined, which our development builds set and the App Store
    /// build does not. Errors always compile in; a shipped app that swallows errors is worse than
    /// one that is briefly chatty. Keep this the only logging path so the strip guarantee holds.
    /// </remarks>
    public static class Log
    {
        /// <summary>Messages below this level are dropped even in development builds.</summary>
        public static LogLevel Minimum = LogLevel.Info;

        [Conditional("WAREEF_LOGGING")]
        public static void Verbose(string message)
        {
            if (LogLevel.Verbose >= Minimum) UnityEngine.Debug.Log(Format("VRB", message));
        }

        [Conditional("WAREEF_LOGGING")]
        public static void Info(string message)
        {
            if (LogLevel.Info >= Minimum) UnityEngine.Debug.Log(Format("INF", message));
        }

        [Conditional("WAREEF_LOGGING")]
        public static void Warn(string message)
        {
            if (LogLevel.Warning >= Minimum) UnityEngine.Debug.LogWarning(Format("WRN", message));
        }

        /// <summary>Always compiled in — a real error must survive into release logs.</summary>
        public static void Error(string message)
        {
            if (LogLevel.Error >= Minimum) UnityEngine.Debug.LogError(Format("ERR", message));
        }

        private static string Format(string tag, string message) => $"[WW/{tag}] {message}";
    }
}
