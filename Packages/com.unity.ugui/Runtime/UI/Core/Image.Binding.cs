using CK.UIAssetProxy.Runtime;

namespace UnityEngine.UI
{
    public partial class Image
    {
        [SerializeField] private string m_TargetImage;
        [System.NonSerialized] private AssetBinding binding;

        public string TargetImage
        {
            get => m_TargetImage;
            set
            {
                m_TargetImage = value ?? string.Empty;
                if (isActiveAndEnabled) BindTarget();
            }
        }

        public string LoadingImage => binding?.Loading;
        public string CurrentImage => binding?.Current;
        public bool LoadFailed => binding?.Failed ?? false;

        private void BindTarget()
        {
#if UNITY_EDITOR
            if (!Application.IsPlaying(gameObject)) { QueueInspectorRefresh(); return; }
#endif
            if (string.IsNullOrEmpty(m_TargetImage) && binding == null) return;
            if (binding == null)
                binding = new AssetBinding(AssetKind.Sprite, value => sprite = (Sprite)value);
            binding.Set(m_TargetImage);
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
            sprite = AssetPreviewKey.Load<Sprite>(m_TargetImage);
        }
#endif
    }
}
