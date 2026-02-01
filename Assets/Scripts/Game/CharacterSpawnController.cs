using UnityEngine;

namespace OmniumLessons
{
    // Класс для управления спавном врагов с прогрессивным увеличением сложности
    public class CharacterSpawnController
    {
        private GameData _gameData;
        private CharacterFactory _characterFactory;
        
        // Счётчик времени игры в секундах
        private float _gameTimeSec = 0;
        // Таймер между спавнами врагов
        private float _timeBetweenEnemySpawn = 0;
        
        // Текущее максимальное количество врагов на основе времени игры
        private int _currentMaxEnemies = 0;
        
        // Конструктор класса - инициализация с необходимыми зависимостями
        public CharacterSpawnController(GameData gameData, CharacterFactory characterFactory)
        {
            _gameData = gameData;
            _characterFactory = characterFactory;
        }
        
        // Метод для сброса состояния при старте новой игры
        public void ResetState()
        {
            _gameTimeSec = 0f;
            _timeBetweenEnemySpawn = _gameData.TimeBetweenEnemySpawn;
            _currentMaxEnemies = GetMaxEnemiesForCurrentTime();
            
            Debug.Log($"[SpawnController] Game started. Initial max enemies: {_currentMaxEnemies}");
        }
        
        // Метод, вызываемый каждый кадр из GameManager
        public void OnUpdate()
        {
            // Увеличиваем счётчик времени игры
            _gameTimeSec += Time.deltaTime;
            _timeBetweenEnemySpawn += Time.deltaTime;
            
            // Обновляем максимальное количество врагов на основе текущего времени
            int newMaxEnemies = GetMaxEnemiesForCurrentTime();
            if (newMaxEnemies != _currentMaxEnemies)
            {
                _currentMaxEnemies = newMaxEnemies;
                Debug.Log($"[SpawnController] Time: {Mathf.FloorToInt(_gameTimeSec / 60)}min. New max enemies: {_currentMaxEnemies}");
            }
            
            // Проверяем, пора ли спавнить нового врага
            if (_timeBetweenEnemySpawn >= _gameData.TimeBetweenEnemySpawn)
            {
                // Проверяем, не превышен ли лимит активных врагов
                int currentEnemyCount = GetCurrentEnemyCount();
                
                if (currentEnemyCount < _currentMaxEnemies)
                {
                    SpawnEnemy();
                    _timeBetweenEnemySpawn = 0;
                }
                else
                {
                    // Если лимит достигнут, сбрасываем таймер, чтобы проверить снова через время
                    _timeBetweenEnemySpawn = 0;
                }
            }
        }
        
        // Расчёт максимального количества врагов на основе времени игры
        // Формула: начальное количество + (количество прошедших минут * прирост в минуту)
        private int GetMaxEnemiesForCurrentTime()
        {
            // Вычисляем количество полных минут, прошедших с начала игры
            int minutesPassed = Mathf.FloorToInt(_gameTimeSec / 60f);
            
            // Применяем формулу прогрессии
            int maxEnemies = _gameData.InitialMaxEnemies + (minutesPassed * _gameData.EnemiesIncreasePerMinute);
            
            return maxEnemies;
        }
        
        // Подсчёт текущего количества активных врагов
        private int GetCurrentEnemyCount()
        {
            int enemyCount = 0;
            
            // Проходим по всем активным персонажам
            foreach (var character in _characterFactory.ActiveCharacters)
            {
                // Считаем только живых врагов
                if (character.CharacterType == CharacterType.DefaultEnemy && character.LiveComponent.IsAlive)
                {
                    enemyCount++;
                }
            }
            
            return enemyCount;
        }
        
        // Метод для создания нового врага
        private void SpawnEnemy()
        {
            // Создаем\переиспользуем экземпляр противника
            var character = _characterFactory.CreateCharacter(CharacterType.DefaultEnemy);

            // Говорим ему расположиться в пределах нашего игрока. Это выглядит как "возьми позицию игрока со сдвигом"
            float posX = _characterFactory.Player.transform.position.x + GetOffset();
            float posZ = _characterFactory.Player.transform.position.z + GetOffset();
            Vector3 spawnPoint = new Vector3(posX, 0, posZ);
            character.transform.position = spawnPoint;
            
            // Подписываемся на его смерть, чтобы считать очки за его убийство и возвращать его в пул объектов
            character.LiveComponent.OnCharacterDeath += GameManager.Instance.OnCharacterDeathHandler;
            // "Включаем" нашего противника. Теперь он в игре
            character.gameObject.SetActive(true);
            
            // Локальный метод для получения случайного смещения позиции спавна
            float GetOffset()
            {
                // Класс Random предоставляет методы для получения псевдо-случайных чисел
                bool isPlus = Random.Range(0, 2) > 0;
                float randomOffset = Random.Range(_gameData.MinEnemySpawnOffset, _gameData.MaxEnemySpawnOffset);
                
                return isPlus ? randomOffset : -randomOffset;
            }
        }
        
        // Свойство для получения текущего времени игры (для использования в GameManager)
        public float GameTimeSec => _gameTimeSec;
    }
}
