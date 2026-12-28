using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CK.UIAssetProxy.Atlas
{
    /// Displays allocated *content* only. The GPU can retain stale pixels after release.
    [AddComponentMenu("CK/UI/Atlas Map")]
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class AtlasMap : MaskableGraphic, IPointerClickHandler
    {
        public AtlasMap() { useLegacyMeshGeneration = false; }

        public AtlasProvider Source;
        public string Selected { get; set; }
        public readonly List<AtlasProvider.Region> Regions = new List<AtlasProvider.Region>();
        public override Texture mainTexture => Source && Source.Manager ? Source.Manager.runtimeAtlas : null;
        int revision = -1;
        Texture displayedAtlas;
        float nextRefresh;
        string highlighted;

        protected override void OnEnable()
        {
            base.OnEnable();
            revision = -1;
            nextRefresh = 0;
        }

        void LateUpdate()
        {
            if (!Source || !Source.Manager) return;
            // A repack invalidates both the texture and the UVs in the same frame.
            if (displayedAtlas == mainTexture && highlighted == Selected &&
                (Time.unscaledTime < nextRefresh || revision == Source.Revision)) return;
            displayedAtlas = mainTexture;
            nextRefresh = Time.unscaledTime + .10f;
            revision = Source.Revision;
            highlighted = Selected;
            Source.ReadRegions(Regions);
            SetVerticesDirty();
            SetMaterialDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Texture tex = mainTexture;
            if (!tex) return;
            var bounds = GetPixelAdjustedRect();
            foreach (var region in Regions)
            {
                Rect r = region.Pixels;
                float l = r.xMin / tex.width, b = r.yMin / tex.height;
                float u = r.xMax / tex.width, t = r.yMax / tex.height;
                int first = vh.currentVertCount;
                Color32 tint = region.Key == Selected ? new Color(1f,.46f,.24f) : color;
                void Corner(float x, float y)
                {
                    var uv = new Vector2(x, y);
                    vh.AddVert(Rect.NormalizedToPoint(bounds, uv), tint, uv);
                }
                Corner(l,b); Corner(l,t); Corner(u,t); Corner(u,b);
                vh.AddTriangle(first,first+1,first+2);
                vh.AddTriangle(first,first+2,first+3);
            }
        }

        public void OnPointerClick(PointerEventData e)
        {
            var tex = mainTexture;
            if (!tex || !RectTransformUtility.ScreenPointToLocalPointInRectangle(
                rectTransform, e.position, e.pressEventCamera, out var point)) return;
            var uv = Rect.PointToNormalized(rectTransform.rect, point);
            var pixel = new Vector2(uv.x * tex.width, uv.y * tex.height);
            foreach (var region in Regions)
                if (region.Pixels.Contains(pixel)) { Selected = region.Key; return; }
        }
    }
}
