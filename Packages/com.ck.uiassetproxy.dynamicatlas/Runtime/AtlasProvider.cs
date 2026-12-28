using System;
using System.Collections.Generic;
using CK.DynamicAtlas.Runtime;
using CK.UIAssetProxy.Runtime;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CK.UIAssetProxy.Atlas
{
    // One provider per manager. Only this component owns its handler and regions.
    [DefaultExecutionOrder(-500)]
    [DisallowMultipleComponent, RequireComponent(typeof(AtlasManager))]
    public sealed class AtlasProvider : MonoBehaviour, IAssetProvider, IDynamicAtlasHandler
    {
        sealed class Entry
        {
            public string Atlas, Name;
            public Object Asset;
            public readonly HashSet<AssetTicket> Users = new HashSet<AssetTicket>();
            public bool Started;
        }

        public readonly struct Region
        {
            public readonly string Key;
            public readonly Rect Pixels;
            public readonly int References;
            public Region(string key, Rect pixels, int references)
            {
                Key = key;
                Pixels = pixels;
                References = references;
            }
        }

        readonly Dictionary<string, Entry> icons = new Dictionary<string, Entry>();
        readonly Dictionary<string, Entry> textures = new Dictionary<string, Entry>();
        readonly Dictionary<string, SpriteMetadata.Item> metadata = new Dictionary<string, SpriteMetadata.Item>();
        [Tooltip("Optional Resources path to the sprite metadata JSON, without extension.")]
        public string metadataResource = "CKSpriteMetadata";
        readonly Queue<(string key, Entry entry)> deferred = new Queue<(string, Entry)>();
        public AtlasManager Manager { get; private set; }
        public int IconReferences { get; private set; }
        public int UniqueIcons => icons.Count;
        public int TextureCount => textures.Count;
        public int Revision { get; private set; }
        public int RepackedRegions { get; private set; }
        public int Failures { get; private set; }
        public DynamicAtlasConfig config;
        float ppu;

        void Awake()
        {
            Manager = GetComponent<AtlasManager>();
            if (Manager.Handler != null || UIAssets.Provider != null)
                throw new InvalidOperationException("An asset provider is already installed.");
            var settings = Instantiate(config ? config : DynamicAtlasConfig.Default);
            settings.enableDebugCanvas = false;
            ppu = settings.defaultPixelsPerUnit;
            if (!string.IsNullOrEmpty(metadataResource))
            {
                var file = Resources.Load<TextAsset>(metadataResource);
                if (file)
                {
                    var catalog = JsonUtility.FromJson<SpriteMetadata>(file.text);
                    foreach (var item in catalog.items) metadata.Add(item.key, item);
                }
            }
            Manager.Init(settings);
            Destroy(settings);
        }

        void OnEnable()
        {
            if (UIAssets.Provider != null && !ReferenceEquals(UIAssets.Provider, this))
                throw new InvalidOperationException("Another UI provider is active.");
            Manager.Handler = this;
            UIAssets.Provider = this;
        }

        void OnDisable()
        {
            if (ReferenceEquals(UIAssets.Provider, this)) UIAssets.Provider = null;
            if (Manager && ReferenceEquals(Manager.Handler, this)) Manager.Handler = null;
            deferred.Clear();
        }

        public void Acquire(AssetTicket ticket)
        {
            bool raw = ticket.Kind == AssetKind.Texture;
            string key = ticket.Key;
            var store = raw ? textures : icons;
            if (!store.TryGetValue(key, out var entry))
            {
                int split = key.IndexOf('/');
                if (!raw && (split <= 0 || split == key.Length - 1))
                {
                    Failures++;
                    ticket.Publish(null);
                    return;
                }
                entry = new Entry();
                if (!raw) { entry.Atlas = key.Substring(0, split); entry.Name = key.Substring(split + 1); }
                store.Add(key, entry);
            }
            entry.Users.Add(ticket);
            if (!raw) IconReferences++;
            Revision++;
            ticket.OnRelease(() => Release(ticket, entry));
            if (entry.Asset) { ticket.Publish(entry.Asset); return; }
            if (entry.Started || entry.Users.Count > 1) return;
            if (raw)
            {
                entry.Started = true;
                var request = Resources.LoadAsync<Texture2D>(key);
                request.completed += op =>
                {
                    if (!textures.TryGetValue(key, out var live) || live != entry) return;
                    entry.Asset = request.asset;
                    if (entry.Users.Count == 0)
                    {
                        textures.Remove(key);
                        if (entry.Asset) Resources.UnloadAsset(entry.Asset);
                    }
                    else if (entry.Asset) Notify(entry);
                    else Fail(textures, key, entry);
                };
            }
            else if (Manager.IsRepacking) deferred.Enqueue((key, entry));
            else StartRegion(key, entry);
        }

        void Update()
        {
            while (deferred.Count > 0 && !Manager.IsRepacking)
            {
                var pending = deferred.Dequeue();
                if (icons.TryGetValue(pending.key, out var active) && active == pending.entry)
                    StartRegion(pending.key, active);
            }
        }

        void StartRegion(string key, Entry entry)
        {
            entry.Started = true;
            Manager.EnsureRegionLoaded(entry.Atlas, entry.Name, ok =>
            {
                if (!icons.TryGetValue(key, out var live) || entry != live) return;
                if (!ok || !entry.Asset) Fail(icons, key, entry);
            });
        }

        void Fail(Dictionary<string, Entry> store, string key, Entry entry)
        {
            Failures++;
            // A failed binding releases its own ticket. Snapshot for reentrant removal.
            Notify(entry);
            if (store.TryGetValue(key, out var existing) && existing == entry && entry.Users.Count == 0)
                store.Remove(key);
        }

        static void Notify(Entry entry)
        {
            var snapshot = new AssetTicket[entry.Users.Count];
            entry.Users.CopyTo(snapshot);
            foreach (var user in snapshot)
            {
                try { user.Publish(entry.Asset); }
                catch (Exception error) { Debug.LogException(error); }
            }
        }

        void Release(AssetTicket ticket, Entry entry)
        {
            if (!entry.Users.Remove(ticket)) return;
            Revision++;
            if (ticket.Kind == AssetKind.Texture)
            {
                // Keep in-flight requests coalesced until the completion owns cleanup.
                if (entry.Users.Count == 0 && entry.Asset)
                {
                    textures.Remove(ticket.Key);
                    Resources.UnloadAsset(entry.Asset);
                }
                return;
            }
            IconReferences--;
            if (entry.Users.Count != 0) return;
            icons.Remove(ticket.Key);
            if (entry.Asset) Destroy(entry.Asset);
            if (entry.Started && Manager) Manager.UnloadRegion(entry.Atlas, entry.Name);
        }

        public void OnDataLoaded(string atlas, string name, Texture2D texture, Rect rect)
        {
            string key = atlas + "/" + name;
            if (!icons.TryGetValue(key, out var entry)) return;
            var old = entry.Asset;
            bool custom = metadata.TryGetValue(key, out var meta);
            var sprite = Sprite.Create(texture, rect, custom ? meta.pivot : new Vector2(.5f,.5f),
                custom ? meta.pixelsPerUnit : ppu, 0, SpriteMeshType.FullRect, meta.border);
            sprite.name = name;
            entry.Asset = sprite;
            Revision++;
            Notify(entry);
            if (old) Destroy(old);
        }

        public void OnDataRepacked(string atlas, string name, Texture2D texture, Rect rect)
        {
            RepackedRegions++;
            OnDataLoaded(atlas, name, texture, rect);
        }

        public void OnDataReleased(string atlas, string name) { }

        public void ReadRegions(List<Region> destination)
        {
            destination.Clear();
            foreach (var pair in icons)
                if (pair.Value.Asset is Sprite sprite && sprite && sprite.texture == Manager.runtimeAtlas)
                    destination.Add(new Region(pair.Key, sprite.rect, pair.Value.Users.Count));
        }
    }
}
