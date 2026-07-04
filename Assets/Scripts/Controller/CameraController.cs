
using BottlePath.Events;
using DG.Tweening;
using UnityEngine;

namespace BottleGame.Controller
{
    public class CameraController : MonoBehaviour
    {
        [Header("Camera Settings")]
        [SerializeField] private Camera targetCamera; // Drag your Main Camera here
        [SerializeField] private float introDuration = 0.6f;
        
        [Header("Zoom Intensity")]
        [Tooltip("How much wider/farther the camera starts before zooming into position")]
        [SerializeField] private float startingSizeOffset = 4f; 

        private float targetZoomValue;
        private bool isOrthographic;

        private void Awake()
        {
            // If no camera is assigned, default to the Main Camera
            if (targetCamera == null)
            {
                targetCamera = Camera.main;
            }

            // Detect if your game uses Orthographic or Perspective settings
            isOrthographic = targetCamera.orthographic;
            
            // Cache the perfect gameplay zoom value you designed in the Inspector
            targetZoomValue = isOrthographic ? targetCamera.orthographicSize : targetCamera.fieldOfView;
        }

        private void OnEnable()
        {
            EventBus.Subscribe<LevelLoadedEvent>(OnLevelLoaded);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<LevelLoadedEvent>(OnLevelLoaded);
        }
        private void OnLevelLoaded(LevelLoadedEvent evt)
        {
            PlayLevelStartZoom();
        }
        public void PlayLevelStartZoom()
        {
            // Kill any previous camera tweens to prevent conflicts on rapid restarts
            targetCamera.DOKill();

            if (isOrthographic)
            {
                // --- ORTHOGRAPHIC (2D / Flat 3D) ---
                // Set the camera to a wide, zoomed-out view instantly
                targetCamera.orthographicSize = targetZoomValue + startingSizeOffset;
                
                // Zoom smoothly into the standard gameplay size
                DOTween.To(() => targetCamera.orthographicSize, 
                        x => targetCamera.orthographicSize = x, 
                        targetZoomValue, 
                        introDuration)
                    .SetEase(Ease.OutCubic).OnComplete(NotifyCameraFinished);
            }
            else
            {
                // --- PERSPECTIVE (True 3D) ---
                // Set a wide Field of View instantly
                targetCamera.fieldOfView = targetZoomValue + (startingSizeOffset * 3f); // FOV requires a larger number shift
                
                // Zoom the FOV tightly down to your gameplay focus point
                DOTween.To(() => targetCamera.fieldOfView, 
                        x => targetCamera.fieldOfView = x, 
                        targetZoomValue, 
                        introDuration)
                    .SetEase(Ease.OutCubic).OnComplete(NotifyCameraFinished);
            }
        }
        private void NotifyCameraFinished()
        {
            // Publish event to signal that the game board is ready
            EventBus.Publish(new LevelStartEvent());
        }

   
    }
}
