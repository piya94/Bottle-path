using UnityEngine;

namespace BottlePath.Data
{
    [CreateAssetMenu(fileName = "BottleData", menuName = "Bottle Path/Bottle Data")]
    public sealed class BottleData : ScriptableObject
    {
        [Header("Identity")]
        [Tooltip("Color id — use GameColorId (Red=0, Green=1, Blue=2, Yellow=3). Must match PathPieceData.colorId.")]
        [SerializeField] private int bottleTypeId;
        [SerializeField] private string displayName;
        [SerializeField] private Color color = Color.white;
        [SerializeField] private GameObject prefab;

        /// <summary>Also used as ColorId — must match PathPieceData.colorId for path validation.</summary>
        public int BottleTypeId => bottleTypeId;
        public string DisplayName => displayName;
        public Color Color => color;
        public GameObject Prefab => prefab;

        [Header("Movement")]
        [SerializeField] private float moveSpeed = 6f;
        [SerializeField] private AnimationCurve moveCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

       

        public float MoveSpeed => moveSpeed;
        public AnimationCurve MoveCurve => moveCurve;
       
    }
}