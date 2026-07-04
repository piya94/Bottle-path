using System;
using System.Collections;
using BottlePath.Events;
using BottlePath.View;
using DG.Tweening;
using TMPro;
using UnityEngine;

namespace BottlePath.Controller
{
    public class UIController : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI timerText;
        [SerializeField] private LevelWinView levelWinView;
        [SerializeField] private GameObject losePanel;

        [SerializeField] private GameObject winConfetti;

        [Header("Settings")]
        [SerializeField] private float levelDurationInSeconds = 60f;
        [SerializeField] private Color warningColor = Color.red;

        private float _currentTime;
        private Coroutine _timerRoutine;
        private Color _originalColor;
        private Vector3 _originalScale;
        
        void Awake()
        {
            if (timerText != null)
            {
                _originalColor = timerText.color;
                _originalScale = timerText.transform.localScale;
            }
        }
        private void OnEnable()
        {
            EventBus.Subscribe<LevelLoadedEvent>(OnLevelLoaded);
            EventBus.Subscribe<LevelCompletedEvent>(OnLevelCompleted);
            EventBus.Subscribe<LevelStartEvent>(OnLevelStart);
        }
       
        private void OnDisable()
        {
            EventBus.Unsubscribe<LevelLoadedEvent>(OnLevelLoaded);
            EventBus.Unsubscribe<LevelCompletedEvent>(OnLevelCompleted);
            EventBus.Unsubscribe<LevelStartEvent>(OnLevelStart);
            StopTimerRoutine();
        }
         private void OnLevelLoaded(LevelLoadedEvent evt)
        {
            winConfetti.SetActive(false);
            ResetTimer();
        }
         private void OnLevelStart(LevelStartEvent evt)
        {
            StartTimerRoutine();
        }
        private void OnLevelCompleted(LevelCompletedEvent evt)
        {
            Debug.Log("Level completed");
            StopTimerOnWin();
            StartCoroutine(LevelWinCoroutine());
        }
        IEnumerator LevelWinCoroutine()
        {
            yield return new WaitForSeconds(0.4f);
             winConfetti.SetActive(true);
            levelWinView.gameObject.SetActive(true);
            levelWinView.PlayWinSequence(0.6f);
        }
        private void ResetTimer()
        {
            StopTimerRoutine();
            _currentTime = levelDurationInSeconds;
            UpdateTimerDisplay(_currentTime);
            
            if (timerText != null)
            {
                timerText.color = _originalColor;
                timerText.transform.DOKill();
                timerText.transform.localScale = _originalScale;
            }
        }
        private void StartTimerRoutine()
        {
            StopTimerRoutine();
            _timerRoutine = StartCoroutine(TimerCountdownLoop());
        }

        private void StopTimerRoutine()
        {
            if (_timerRoutine != null)
            {
                StopCoroutine(_timerRoutine);
                _timerRoutine = null;
            }
        }
        private IEnumerator TimerCountdownLoop()
        {
            while (_currentTime > 0f)
            {
                // Subtract delta time precisely every single frame step
                _currentTime -= Time.deltaTime;

                if (_currentTime <= 0f)
                {
                    _currentTime = 0f;
                    UpdateTimerDisplay(_currentTime);
                    OnTimeRanOut();
                    yield break;
                }

                UpdateTimerDisplay(_currentTime);
                HandleLowTimeWarning(_currentTime);

                yield return null; // Wait for the next frame
            }
        }

        private void UpdateTimerDisplay(float timeRemaining)
        {
            if (timerText == null) return;

            int minutes = Mathf.FloorToInt(timeRemaining / 60f);
            int seconds = Mathf.FloorToInt(timeRemaining % 60f);
            timerText.text = string.Format("{0:00}:{1:00}", minutes, seconds);
        }

        private void HandleLowTimeWarning(float timeRemaining)
        {
            if (timeRemaining <= 10f && timeRemaining > 0f)
            {
                if (timerText.color != warningColor)
                {
                    timerText.color = warningColor;
                    
                    // Juice heartbeat effect
                    timerText.transform.DOScale(_originalScale * 1.15f, 0.5f)
                        .SetEase(Ease.InOutSine)
                        .SetLoops(-1, LoopType.Yoyo);
                }
            }
        }
        public void StopTimerOnWin()
        {
            StopTimerRoutine(); // Instantly breaks the frame ticking loop cleanly
            
            if (timerText != null)
            {
                timerText.transform.DOKill();
                timerText.transform.DOPunchScale(Vector3.one * 0.25f, 0.4f, 10, 1f);
            }
        }

        private void OnTimeRanOut()
        {
            if (timerText != null)
                timerText.transform.DOKill();
                
            Debug.Log("Game Over! Time Expired.");
            _timerRoutine = null;
             EventBus.Publish(new LevelFailedEvent());
             losePanel.SetActive(true);
        }
       
    }
}


