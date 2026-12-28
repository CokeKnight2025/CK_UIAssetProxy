using CK.UIAssetProxy.Runtime;

namespace UnityEngine.UI
{
    public partial class RawImage
    {
        [SerializeField] private string m_TargetTexture;
        [System.NonSerialized] private AssetBinding binding;

        public string TargetTexture
        {
            get => m_TargetTexture;
            set
            {
                m_TargetTexture = value ?? string.Empty;
                if (isActiveAndEnabled) BindTarget();
            }
        }

        public string LoadingTexture => binding?.Loading;
        public string CurrentTexture => binding?.Current;
        public bool LoadFailed => binding?.Failed ?? false;

        protected override void OnEnable() { base.OnEnable(); BindTarget(); }
        protected override void OnDisable() { UnbindTarget(); base.OnDisable(); }
#if UNITY_EDITOR
        protected override void OnValidate() { base.OnValidate(); QueueInspectorRefresh(); }
#endif

        private void BindTarget()
        {
#if UNITY_EDITOR
            if (!Application.IsPlaying(gameObject)) { QueueInspectorRefresh(); return; }
#endif
            if (string.IsNullOrEmpty(m_TargetTexture) && binding == null) return;
            if (binding == null)
                binding = new AssetBinding(AssetKind.Texture, value => texture = (Texture)value);
            binding.Set(m_TargetTexture);
        }

        private void UnbindTarget()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.delayCall -= RefreshTarget;
#endif
            binding?.Dispose();
        }

        protected override void OnDestroy()
        {
            UnbindTarget();
            base.OnDestroy();
        }

#if UNITY_EDITOR
        private void QueueInspectorRefresh()
        {
            UnityEditor.EditorApplication.delayCall -= RefreshTarget;
            UnityEditor.EditorApplication.delayCall += RefreshTarget;
        }

        private void RefreshTarget()
        {
            if (!this || !isActiveAndEnabled) return;
            if (Application.IsPlaying(gameObject)) { BindTarget(); return; }
            texture = AssetPreviewKey.Load<Texture>(m_TargetTexture);
        }
#endif
    }
}
