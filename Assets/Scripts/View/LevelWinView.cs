using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using BottlePath.Events;

namespace BottlePath.View
{
    public class LevelWinView : MonoBehaviour
    {

        [Header("UI Elements")]
        [SerializeField] private CanvasGroup winPanelGroup;    // The CanvasGroup component on your Win UI container
        [SerializeField] private RectTransform popupRect;
        [SerializeField] private RectTransform levelClearText; // The "LEVEL CLEAR" Text or Image RectTransform
        [SerializeField] private Button nextLevelButton;       // The "Next" button
        
        [Header("Fx References")]
        [SerializeField] private ParticleSystem confettiFx;    // Your adjusted UI Confetti Prefab

        [Header("Animation Speeds")]
        [SerializeField] private float textPopDuration = 0.4f;
        [SerializeField] private float elementDelay = 0.2f;

        private Vector3 originalTextScale;
        
        private void Awake()
        {
            originalTextScale = levelClearText.localScale;
            
            // Keep UI completely hidden at startup
            winPanelGroup.alpha = 0f;
            winPanelGroup.gameObject.SetActive(false);
            levelClearText.localScale = Vector3.zero;
            nextLevelButton.transform.localScale = Vector3.zero;
            nextLevelButton.onClick.AddListener(OnNextButtonClicked);
        }
        private void OnNextButtonClicked()
        {
            // Play a button click UI juice effect here if desired, then broadcast!
            EventBus.Publish(new RequestNextLevelEvent());
            
            winPanelGroup.alpha = 0f;
            // Hide the win panel overlay out of view
            gameObject.SetActive(false);
        }
        public void PlayWinSequence(float delay = 0.5f)
        {
        // 1. Activate the canvas layer
        winPanelGroup.gameObject.SetActive(true);
        popupRect.localScale = Vector3.zero;
        // 2. Kill any active tweens on these elements to prevent glitch overlaps
        winPanelGroup.DOKill();
        levelClearText.DOKill();
        nextLevelButton.transform.DOKill();

        Sequence winSequence = DOTween.Sequence();

        winSequence.AppendInterval(delay);
        // PHASE 1: Fade in the background blur/dim overlay smoothly
        winSequence.Append(winPanelGroup.DOFade(1f, 0.25f));

        // PHASE 2: Explosive pop for the "LEVEL CLEAR" banner (Matches hyper-casual visual style)
        // We overshoot the scale multiplier slightly (e.g. 1.2x) using Ease.OutBack to make it "punch"
        Vector3 overshootScale = originalTextScale * 1.25f;
        winSequence.AppendInterval(elementDelay);
        winSequence.Append(popupRect.DOScale(1f, 0.25f).SetEase(Ease.OutBack));
        winSequence.AppendInterval(0.26f);
        winSequence.Append(levelClearText.DOScale(overshootScale, textPopDuration * 0.7f).SetEase(Ease.OutQuad));
        winSequence.Append(levelClearText.DOScale(originalTextScale, textPopDuration * 0.3f).SetEase(Ease.InQuad));


        // PHASE 3: Drop/Pop the Next Level action button shortly after the text impact
        winSequence.AppendInterval(0.1f);
        winSequence.Append(nextLevelButton.transform.DOScale(Vector3.one, 0.3f).SetEase(Ease.OutBack));

        // PHASE 4: Idle Juice Loop (Continuous floating animation while waiting for player click)
        winSequence.OnComplete(() =>
        {
            // Makes the banner gently bob up and down forever
            levelClearText.DOAnchorPosY(levelClearText.anchoredPosition.y + 15f, 1.2f)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo);
        });
    }

    
    }
}
