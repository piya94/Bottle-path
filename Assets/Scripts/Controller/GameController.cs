using System.Collections;
using System.Collections.Generic;
using BottlePath.Data;
using BottlePath.Events;
using UnityEngine;

namespace BottlePath.Controller
{
    public class GameController : MonoBehaviour
    {
        [Header("Level Progress Database")]
        [SerializeField] private List<LevelData> levels = new List<LevelData>();
        [SerializeField] private int currentLevelIndex = 0;

        private GridController _gridController;

        public int CurrentLevelIndex => currentLevelIndex;
        private void Start()
        {
            LoadCurrentLevel();
        }
        private void OnEnable()
        {
            EventBus.Subscribe<LevelCompletedEvent>(OnLevelCompleted);
            EventBus.Subscribe<RequestNextLevelEvent>(OnRequestNextLevel);
        }
        private void OnDisable()
        {
            EventBus.Unsubscribe<LevelCompletedEvent>(OnLevelCompleted);
            EventBus.Unsubscribe<RequestNextLevelEvent>(OnRequestNextLevel);
        }
        private void OnLevelCompleted(LevelCompletedEvent evt)
        {
            Debug.Log("Level completed");
        }

        private void OnRequestNextLevel(RequestNextLevelEvent evt)
        {
            Debug.Log("Request next level");
            LoadNextLevel();
        }

        /// <summary>
        /// Hook this public method directly to the OnClick() event of your UI Next Button.
        /// </summary>
        public void LoadNextLevel()
        {
            if (levels.Count == 0) return;

            // Advance index step
            currentLevelIndex++;
            if (currentLevelIndex >= levels.Count)
            {
                currentLevelIndex = 0; // Loop back to level 1 if they complete the game
            }

            LoadCurrentLevel();
        }

        private void LoadCurrentLevel()
        {
            if (levels.Count == 0)
            {
                Debug.LogWarning("Assign LevelData ScriptableObjects to GameController!");
                return;
            }

            if (_gridController == null)
            {
                _gridController = FindFirstObjectByType<GridController>();
            }

            if (_gridController != null)
            {
                LevelData targetLevel = levels[currentLevelIndex];
                StartCoroutine(NextLevelCoroutine(targetLevel));
                
            }
        }

        IEnumerator NextLevelCoroutine(LevelData targetLevel)
        {
            _gridController.SetNextLevelData(targetLevel);
            yield return new WaitForEndOfFrame();
            // Completely erase the old models and cleanly populate the new matrix structural layouts
            _gridController.ClearAndRebuildLevel(targetLevel);
        }
    }
}
