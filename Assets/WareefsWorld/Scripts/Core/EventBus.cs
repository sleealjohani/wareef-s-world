#nullable enable
using System;
using System.Collections.Generic;

namespace WareefsWorld.Core
{
    /// <summary>
    /// A tiny, allocation-conscious publish/subscribe bus keyed on the payload type.
    /// </summary>
    /// <remarks>
    /// Why a typed struct bus rather than a string-keyed <c>SendMessage</c> or UnityEvents:
    /// gameplay events (arrival, task completion, station focus) fire on the hot path many
    /// times a second. Struct payloads keep publishing garbage-free, and dispatching by
    /// concrete type gives us compile-time safety — a subscriber can never mishandle a
    /// payload it did not ask for. The bus is deliberately synchronous: on a single-room,
    /// single-threaded game the ordering guarantee is worth more than the throughput a
    /// queued bus would buy, and it keeps "why did this happen" answerable in a stack trace.
    /// </remarks>
    public sealed class EventBus
    {
        // One delegate list per payload type. object is always Action<T> for the key T.
        private readonly Dictionary<Type, Delegate> _handlers = new();

        /// <summary>Subscribe to every <typeparamref name="T"/> published after this call.</summary>
        /// <returns>
        /// A disposable subscription. Dispose it to unsubscribe — this is safer than requiring
        /// callers to hold the exact delegate reference for a later <see cref="Unsubscribe{T}"/>,
        /// which is the classic source of leaked listeners on destroyed objects.
        /// </returns>
        public IDisposable Subscribe<T>(Action<T> handler) where T : struct
        {
            if (handler == null) throw new ArgumentNullException(nameof(handler));

            var key = typeof(T);
            _handlers[key] = _handlers.TryGetValue(key, out var existing)
                ? Delegate.Combine(existing, handler)
                : handler;

            return new Subscription(() => Unsubscribe(handler));
        }

        /// <summary>Remove a previously registered handler. Safe to call with an unknown handler.</summary>
        public void Unsubscribe<T>(Action<T> handler) where T : struct
        {
            var key = typeof(T);
            if (!_handlers.TryGetValue(key, out var existing)) return;

            var remaining = Delegate.Remove(existing, handler);
            if (remaining == null) _handlers.Remove(key);
            else _handlers[key] = remaining;
        }

        /// <summary>
        /// Deliver <paramref name="payload"/> to every current subscriber, synchronously and
        /// in subscription order. Handler exceptions are isolated so one bad listener cannot
        /// starve the rest.
        /// </summary>
        public void Publish<T>(in T payload) where T : struct
        {
            if (!_handlers.TryGetValue(typeof(T), out var d)) return;

            // Snapshot: a handler is allowed to unsubscribe itself during dispatch.
            var action = (Action<T>)d;
            foreach (var invocation in action.GetInvocationList())
            {
                try
                {
                    ((Action<T>)invocation)(payload);
                }
                catch (Exception e)
                {
                    Log.Error($"EventBus handler for {typeof(T).Name} threw: {e}");
                }
            }
        }

        /// <summary>Drop every subscription. Called on teardown so a reloaded session starts clean.</summary>
        public void Clear() => _handlers.Clear();

        private sealed class Subscription : IDisposable
        {
            private Action? _dispose;
            public Subscription(Action dispose) => _dispose = dispose;

            public void Dispose()
            {
                _dispose?.Invoke();
                _dispose = null;
            }
        }
    }
}
