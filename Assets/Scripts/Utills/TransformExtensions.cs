using UnityEngine;

namespace BottlePath.Utils
{
    public static class TransformExtensions
    {
        public static void ClearAllChildren(this Transform parent)
        {
            if (parent == null) return;
            
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                Object.Destroy(parent.GetChild(i).gameObject);
            }
        }
    }
}