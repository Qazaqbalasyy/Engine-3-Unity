# Unity Engine Lesson Project

## Описание
Этот проект представляет собой учебную реализацию архитектуры игры на Unity. Основной упор сделан на правильное разделение ответственности между классами, использование паттернов (Singleton, Factory, Object Pool) и масштабируемость кода.

---

## 🏗 Архитектура проекта

Ниже представлена схема основных связей между классами, показывающая, как организована логика игры.

```mermaid
classDiagram
    class GameManager {
        +static Instance
        -CharacterSpawnController _spawnController
        -CharacterFactory _characterFactory
        -GameData _gameData
        +StartGame()
        +OnCharacterDeathHandler()
    }

    class CharacterFactory {
        -Dictionary _disabledCharactersPool
        -List _activeCharactersPool
        +CreateCharacter()
        +ReturnCharacterToPool()
    }

    class CharacterSpawnController {
        -GameData _gameData
        -CharacterFactory _characterFactory
        +OnUpdate()
        -SpawnEnemy()
        -GetMaxEnemiesForCurrentTime()
    }

    class GameData {
        +InitialMaxEnemies
        +EnemiesIncreasePerMinute
        +TimeBetweenEnemySpawn
    }

    class Character {
        +CharacterType Type
        +LiveComponent
        +Initialize()
    }

    GameManager --> CharacterFactory : Использует
    GameManager --> CharacterSpawnController : Обновляет (Update)
    GameManager --> ScoreManager : Управляет очками
    CharacterSpawnController --> CharacterFactory : Запрашивает врагов
    CharacterSpawnController --> GameData : Читает настройки
    CharacterFactory ..> Character : Создает/Переиспользует
```

### Основные компоненты (Пункт 3)

В данном разделе выделены ключевые архитектурные решения:

1.  **GameManager**:
    *   Является центральным узлом (**Singleton**), управляющим состоянием игры.
    *   Инициализирует другие подсистемы (`ScoreManager`, `CharacterSpawnController`).
    *   Обрабатывает глобальные события, такие как смерть персонажей.

2.  **CharacterSpawnController**:
    *   Отвечает **только** за логику появления врагов (где и когда).
    *   Реализует прогрессивную сложность: со временем врагов становится больше.
    *   Не создает объекты сам, а делегирует это `CharacterFactory`.

3.  **CharacterFactory**:
    *   Реализует паттерн **Object Pool** (Пул объектов).
    *   Вместо постоянного создания и удаления объектов (`Instantiate`/`Destroy`), мы переиспользуем выключенных персонажей.
    *   Это значительно оптимизирует производительность (память и процессор).

### Как это работает вместе
*   `GameManager` в каждом кадре вызывает `OnUpdate` у `CharacterSpawnController`.
*   `CharacterSpawnController` решает, что пора создать врага, и просит `CharacterFactory` выдать ему экземпляр.
*   `CharacterFactory` проверяет свой "склад" (пул). Если там есть свободный враг — отдает его. Если нет — создает нового.
*   Когда враг умирает, `GameManager` возвращает его обратно в "склад" фабрики через метод `ReturnCharacterToPool`.
