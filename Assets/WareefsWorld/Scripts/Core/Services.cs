#nullable enable
using System;
using System.Collections.Generic;

namespace WareefsWorld.Core
{
    /// <summary>
    /// A minimal service locator: the one place gameplay code reaches for cross-cutting
    /// singletons (the bus, save, notifications, haptics, localization).
    /// </summary>
    /// <remarks>
    /// Why a locator and not a full DI container: this is a single-scene game with a handful of
    /// services wired once at boot. A container's lifetime graph would be ceremony without payoff.
    /// The locator is deliberately interface-first — every registration is keyed by an interface —
    /// so tests substitute a fake (a mock haptics device, an in-memory save) without touching the
    /// call sites. The rule that keeps this from rotting into a global-variable soup: only
    /// <see cref="GameBootstrap"/> registers, everything else only resolves.
    /// </remarks>
    public static class Services
    {
        private static readonly Dictionary<Type, object> _services = new();

        /// <summary>Register (or replace) the implementation for <typeparamref name="T"/>.</summary>
        public static void Register<T>(T instance) where T : class
        {
            if (instance == null) throw new ArgumentNullException(nameof(instance));
            _services[typeof(T)] = instance;
        }

        /// <summary>Resolve a required service. Throws if the boot sequence forgot to register it.</summary>
        public static T Get<T>() where T : class
        {
            if (_services.TryGetValue(typeof(T), out var s)) return (T)s;
            throw new InvalidOperationException(
                $"Service {typeof(T).Name} was requested before registration. " +
                "Check GameBootstrap ordering.");
        }

        /// <summary>Resolve an optional service, or null if absent. Use for platform-gated services.</summary>
        public static T? TryGet<T>() where T : class
            => _services.TryGetValue(typeof(T), out var s) ? (T)s : null;

        public static bool IsRegistered<T>() where T : class => _services.ContainsKey(typeof(T));

        /// <summary>Wipe every registration. Called on teardown and between tests for isolation.</summary>
        public static void Reset() => _services.Clear();
    }
}
