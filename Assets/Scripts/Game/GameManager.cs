using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace OmniumLessons
{
    public class GameManager : MonoBehaviour
    {
        // все ссылки на наши данные и внешние классы
        [SerializeField] private CharacterFactory _characterFactory;
        [SerializeField] private GameData _gameData;
        
        // Контроллер спавна врагов с прогрессивной системой
        private CharacterSpawnController _spawnController;
        
        private bool _isGameActive = false;
        
        // static означает, что элемент принадлежит самому классу, а не его конкретным экземплярам
        // Класс (не экземпляр класса) GameManager на всю игру всего один,
        // поэтому и наше static свойство Instance будет одно на всю игру.
        // А зная, что он один, исключительный, мы можем получить его по имени класса, что вы увидите позднее по коду.
        public static GameManager Instance { get; private set; }
        
        
        public ScoreManager ScoreManager { get; private set; }
        
        public CharacterFactory CharacterFactory => _characterFactory;
        
        // Метод Awake() аналогичен методу Start(), но вызывается раньше в этом же кадре.
        // То есть, сначала будут вызваны все методы Awake() новых объектов на сцене, а затем все методы Start()
        private void Awake()
        {
            // Инстанс в игре может быть всего один, но по чьей-либо ошибке экземпляров класса GameManager на сцене может быть много.
            // Нам нужно проредить это множество, оставив один единственный экземпляр и сохранив себе его в статическое свойство.
            
            // Делается это следующим образом: каждый экземпляр класса GameManager обращается к единственному существующему static полю Instance.
            // Так как Instance один на все экземпляры класса, его наполненность данными скажет всем остальным экземплярам класса, что нужно уничтожиться.
            if (Instance == null)
            {
                Instance = this;
                // Особый метод движка, который сообщает следующее:
                // ни при каких условиях не уничтожать этот объект, пока я сам об этом не попрошу!
                // GameObject с таким компонентом всегда будет существовать в игре, независимо от того, что в ней происходит.
                DontDestroyOnLoad(this.gameObject);
                Initialize();
            }
            else
            {
                // Если мы уже нашли себе экземпляр класса GameManager, все прочие экземпляры следует уничтожить.
                Destroy(this.gameObject);
            }
        }

        private void Initialize()
        {
            // ScoreManager - еще один пример класса, не унаследованного от MonoBehaviour. Его не существует в сцене игры, поэтому нужно создать его напрямую.
            // Буквально: сделайте мне НОВЫЙ ScoreManager. Заметьте, у класса есть полноценный конструктор. Об этом мы говорили на уроке #2.
            ScoreManager = new ScoreManager();
            
            // Создаём контроллер спавна врагов
            _spawnController = new CharacterSpawnController(_gameData, _characterFactory);
        }

        // Метод Start() вызывается после Awake() и автоматически запускает игру
        private void Start()
        {
            // Автоматически запускаем игру при загрузке сцены
            StartGame();
        }


        public void StartGame()
        {
            // Если игра уже идет, мы не можем начать новую. Сначала надо завершить старую.
            if (_isGameActive)
            {
                Debug.Log("Game is already active");
                return;
            }
            
            // Создаем или респавним, как получится, нашего персонажа
            var player = CharacterFactory.CreateCharacter(CharacterType.DefaultPlayer);
            // ... ставим его в нулевые координаты
            player.transform.position = Vector3.zero;
            // ... включаем его игровой объект
            player.gameObject.SetActive(true);
            // ... и подписываемся на его смерть, чтобы корректно завершить игру.
            player.LiveComponent.OnCharacterDeath += OnCharacterDeathHandler;

            // Сбрасываем состояние контроллера спавна
            _spawnController.ResetState();
            // Перезапускаем счетчик очков в ScoreManager
            ScoreManager.StartGame();
        
            // После всех проделанных манипуляций, мы переводим наш статус игры в запущенный.
            _isGameActive = true;
        }

        private void Update()
        {
            // Если после if идет внутри фигурных скобок вызов только одной команды, то скобки можно опустить
            if (!_isGameActive)
                return;
            
            // Делегируем логику спавна контроллеру спавна
            _spawnController.OnUpdate();
        
            // Проверяем, не закончилось ли время игры
            if (_spawnController.GameTimeSec >= _gameData.GameTimeSecondsMax)
            {
                GameVictory();
            }
        }

        // Метод OnCharacterDeathHandler мы используем для подписки на событие смерти персонажа.
        // Как видите, в этот метод приходит погибший персонаж. 
        // Это обязательное требование к данному методу, т.к. event, на который мы подписались, выглядит так:
        // public event Action<Character> OnCharacterDeath;
        // Метод public, чтобы CharacterSpawnController мог подписываться на смерть врагов
        public void OnCharacterDeathHandler(Character deathCharacter)
        {
            Debug.LogError("character " + deathCharacter.gameObject.name + " is dead");
            // Методом перебора определяем, что надо сделать, в зависимости от того, какой персонаж погиб.
            switch (deathCharacter.CharacterType)
            {
                // Если погиб игрок, то незамедлительно заканчиваем игру
                case CharacterType.DefaultPlayer:
                    GameOver();
                    break;
                // Если погиб враг - плюс к очкам.
                case CharacterType.DefaultEnemy:
                    ScoreManager.AddScore(deathCharacter.CharacterData.ScoreCost);
                    Debug.LogError("Score = " + ScoreManager.GameScore);
                    break;
            }
        
            // возвращаем персонажа в пул объектов
            CharacterFactory.ReturnCharacterToPool(deathCharacter);
            // Отключаем его
            deathCharacter.gameObject.SetActive(false);
        
            // ОЧЕНЬ ВАЖНО. Не забываем отписаться от события смерти. Попробую объяснить на примере по шагам:
            // 1) Вы создали персонажа в первый раз, подписались на событие его смерти. В ивенте есть об этом пометка.
            // 2) Персонаж умирает, вы возвращаете его в пул, подсчитав очки за его гибель, но не отписавшись от события смерти тут.
            // 3) Вы берете этого же персонажа повторно в процессе игры. Подписываетесь на его смерть еще раз. У вас уже две пометки в event.
            // 4) Персонаж умирает, и т.к. в event две пометки о подписке, этот метод будет вызван ДВАЖДЫ!
            // Он вам дважды подсчитает очки, дважды его попробует вернуть в пул итд.
            // За такими процессами очень важно следить
            deathCharacter.LiveComponent.OnCharacterDeath -= OnCharacterDeathHandler;
        }
        

        // Игрок погиб, обрабатываем его гибель
        private void GameOver()
        {
            Debug.LogError("GameOver!");
            Debug.LogError("Score = " + ScoreManager.GameScore);
            Debug.LogError("ScoreMax = " + ScoreManager.ScoreMax);
            ScoreManager.CompleteMatch();
            _isGameActive = false;
        }

        // Мы пережили игровое время, успешно завершаем игру.
        private void GameVictory()
        {
            Debug.Log("Game Over! Time's up!");
            ScoreManager.CompleteMatch();
            _isGameActive = false;
        }
    }
}