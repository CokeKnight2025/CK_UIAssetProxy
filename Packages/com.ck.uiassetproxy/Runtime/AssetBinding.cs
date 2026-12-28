using System;
using System.Collections.Generic;

namespace CK.UIAssetProxy.Runtime
{
    public enum AssetKind { Sprite, Texture }

    /// Main-thread contract. Attach the release action before publishing.
    /// A ticket can receive new values after a repack. Null signals load failure.
    public interface IAssetProvider
    {
        void Acquire(AssetTicket ticket);
    }

    public sealed class AssetTicket : IDisposable
    {
        readonly AssetBinding owner;
        Action release;
        public readonly string Key;
        public readonly AssetKind Kind;
        public bool IsDisposed { get; private set; }

        internal AssetTicket(AssetBinding owner, string key, AssetKind kind)
        {
            this.owner = owner;
            Key = key;
            Kind = kind;
        }

        public void OnRelease(Action callback)
        {
            if (IsDisposed) callback();
            else release += callback;
        }

        public void Publish(object asset)
        {
            if (!IsDisposed) owner.Receive(this, asset);
        }

        public void Dispose()
        {
            if (IsDisposed) return;
            IsDisposed = true;
            var action = release;
            release = null;
            action?.Invoke();
        }
    }

    public static class UIAssets
    {
        static IAssetProvider provider;
        // Pooled views churn on every burst. Avoid rebuilding a multicast delegate
        // for each enable/disable. Only a provider replacement needs a snapshot.
        internal static readonly HashSet<AssetBinding> Active = new HashSet<AssetBinding>();
        public static IAssetProvider Provider
        {
            get => provider;
            set
            {
                if (ReferenceEquals(provider, value)) return;
                provider = value;
                var bindings = new AssetBinding[Active.Count];
                Active.CopyTo(bindings);
                foreach (var binding in bindings) binding.Rebind();
            }
        }
    }

    // A view owns at most two independent tickets. Their identity, not the key,
    // disambiguates delayed A -> B -> A completions and pooled objects.
    public sealed class AssetBinding : IDisposable
    {
        readonly Action<object> display;
        readonly AssetKind kind;
        AssetTicket current, loading;
        string target;
        bool watching;
        public string Current => current?.Key;
        public string Loading => loading?.Key;
        public bool Failed { get; private set; }

        public AssetBinding(AssetKind kind, Action<object> display)
        {
            this.kind = kind;
            this.display = display ?? throw new ArgumentNullException(nameof(display));
        }

        public void Set(string key)
        {
            if (string.IsNullOrEmpty(key)) { Dispose(); return; }
            if (!watching) { UIAssets.Active.Add(this); watching = true; }
            target = key;
            if (Loading == key) return;
            CancelLoading();
            Failed = false;
            if (Current == key || UIAssets.Provider == null) return;
            var ticket = new AssetTicket(this, key, kind);
            loading = ticket;
            try { UIAssets.Provider.Acquire(ticket); }
            catch
            {
                if (ticket == loading) Receive(ticket, null);
                throw;
            }
        }

        internal void Receive(AssetTicket ticket, object value)
        {
            if (ticket == current)
            {
                if (value != null) display(value);
                return;
            }
            if (ticket != loading) return;
            loading = null;
            Failed = value == null;
            if (Failed) { ticket.Dispose(); return; }
            var previous = current;
            current = ticket;
            try { display(value); }
            finally { previous?.Dispose(); }
        }

        void CancelLoading()
        {
            var previous = loading;
            loading = null;
            previous?.Dispose();
        }

        internal void Rebind()
        {
            if (!watching) return;
            Clear();
            if (watching) Set(target);
        }

        void Clear()
        {
            CancelLoading();
            var previous = current;
            current = null;
            Failed = false;
            try { display(null); }
            finally { previous?.Dispose(); }
        }

        public void Dispose()
        {
            if (watching) UIAssets.Active.Remove(this);
            watching = false;
            target = null;
            Clear();
        }
    }
}
