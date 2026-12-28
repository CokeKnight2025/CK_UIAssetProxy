using System;
using UnityEngine;

namespace CK.UIAssetProxy.Atlas
{
    // No Unity object references. Pixel border order is left, bottom, right, top.
    [Serializable]
    public sealed class SpriteMetadata
    {
        [Serializable] public struct Item
        {
            public string key;
            public Vector4 border;
            public Vector2 pivot;
            public float pixelsPerUnit;
        }

        public Item[] items;
    }
}
