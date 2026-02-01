using UnityEngine;

namespace OmniumLessons
{
    // Этот скрипт автоматически запускает игру при старте сцены
    public class GameStarter : MonoBehaviour
    {
        private void Start()
        {
            // Ждем один кадр, чтобы GameManager успел инициализироваться
            Invoke(nameof(StartGameDelayed), 0.1f);
        }

        private void StartGameDelayed()
        {
            // Проверяем, что GameManager существует
            if (GameManager.Instance != null)
            {
                Debug.Log("Starting game automatically...");
                GameManager.Instance.StartGame();
            }
            else
            {
                Debug.LogError("GameManager.Instance is null! Make sure GameManager is on the scene.");
            }
        }
    }
}
