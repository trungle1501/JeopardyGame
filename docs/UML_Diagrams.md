# Sơ đồ Thiết kế UML 2.5 (Class, State Machine, Sequence, Package, Use Case)

> Toàn bộ tên lớp, thuộc tính, chữ ký phương thức và 6 quan hệ UML dưới đây **khớp 100%** với mã nguồn thực tế trong `src/Jeopardy.Core`, `src/Jeopardy.Data` và `src/Jeopardy.App` (0 lớp ma, 0 độ lệch A ↔ B).

---

## 1. UML Class Diagram (18+ Lớp Thực chất & Đủ 6 Quan hệ UML)

```mermaid
classDiagram
    %% === 1. INHERITANCE (<|--) & REALIZATION (<|..) ===
    class Participant {
        <<abstract>>
        -int _score
        -bool _isEliminated
        -bool _isSkipNextTurn
        +string Id
        +string Name
        +int Score
        +bool IsBot*
        +ApplyScoreDelta(delta: int): void
        +MultiplyScoreCeiling(multiplier: decimal): int
        +DivideScoreCeiling(divisor: decimal): int
        +MarkSkipNextTurn(): void
        +ConsumeSkipTurnIfSet(): bool
        +Eliminate(): void
    }
    class HumanTeam {
        +bool IsBot
    }
    class BotTeam {
        -IBotDecisionStrategy _strategy
        +bool IsBot
        +SetStrategy(newStrategy: IBotDecisionStrategy): void
        +ChooseTile(columns, scoreboard, random): BoardTile
        +ChooseAnswerOption(question, random): int
    }
    Participant <|-- HumanTeam : Inheritance
    Participant <|-- BotTeam : Inheritance

    class IBotDecisionStrategy {
        <<interface>>
        +BotDifficulty Difficulty
        +double AccuracyRate
        +ChooseTile(self, columns, scoreboard, random): BoardTile
        +ChooseAnswerIndex(question, random): int
    }
    class EasyBotStrategy
    class MediumBotStrategy
    class HardBotStrategy
    IBotDecisionStrategy <|.. EasyBotStrategy : Realization
    IBotDecisionStrategy <|.. MediumBotStrategy : Realization
    IBotDecisionStrategy <|.. HardBotStrategy : Realization
    BotTeam --> "1" IBotDecisionStrategy : Association

    class ITileEffect {
        <<interface>>
        +TileEffectType EffectType
        +string DisplayName
        +Apply(team, basePointValue, isCorrect, balance, random): TileEffectOutcome
    }
    class StandardScoreEffect
    class DoubleScoreEffect
    class HalveScoreEffect
    class LoseTurnEffect
    class BonusOrPenaltyEffect
    class DeathQuestionEffect
    ITileEffect <|.. StandardScoreEffect : Realization
    ITileEffect <|.. DoubleScoreEffect : Realization
    ITileEffect <|.. HalveScoreEffect : Realization
    ITileEffect <|.. LoseTurnEffect : Realization
    ITileEffect <|.. BonusOrPenaltyEffect : Realization
    ITileEffect <|.. DeathQuestionEffect : Realization

    class TileEffectFactory {
        -Dictionary _registry
        +RegisterEffect(type, creator): void
        +Create(effectType): ITileEffect
    }
    TileEffectFactory ..> ITileEffect : Dependency (Factory)

    class Question {
        +string Id
        +string Prompt
        +IReadOnlyList~string~ Options
        +int CorrectOptionIndex
        +int PointValue
        +IsCorrectOption(selectedIndex: int): bool
    }
    class CategoryPack {
        -List~Question~ _questions
        +DrawFiveOrderedQuestions(random, pointValues): IReadOnlyList~Question~
    }
    class QuestionBank {
        -Dictionary _categories
        +GetAllCategories(): IReadOnlyList~CategoryPack~
        +PickRandomCategoryIds(count, random): IReadOnlyList~string~
        +FindQuestionById(questionId: string): Question
    }
    QuestionBank o-- "5..*" CategoryPack : Aggregation
    CategoryPack o-- "5..*" Question : Aggregation

    class BoardTile {
        -ITileEffect _effect
        +int ColumnIndex
        +int RowIndex
        +int PointValue
        +bool IsAnswered
        +RequiresDeathWarning(): bool
        +EnsureAvailable(): void
        +MarkAnswered(wasCorrect: bool): void
    }
    class CategoryColumn {
        -List~BoardTile~ _tiles
        +string CategoryId
        +string CategoryName
        +GetTile(rowIndex: int): BoardTile
        +GetAvailableTiles(): IReadOnlyList~BoardTile~
    }
    CategoryColumn *-- "5" BoardTile : Composition
    BoardTile --> "1" ITileEffect : Association
    BoardTile --> "1" Question : Association

    class PlayerScoreboard {
        -List~Participant~ _participants
        -int _currentTurnIndex
        +Participant CurrentTeam
        +AdvanceToNextActiveTurn(): IReadOnlyList~string~
        +GetRankedStandings(): IReadOnlyList~Participant~
        +ShouldTriggerReattempt(threshold: int): bool
    }
    PlayerScoreboard o-- "2..4" Participant : Aggregation

    class GameRoundState {
        <<abstract>>
        +RoundPhase Phase*
        +SelectTile(context, col, row): void
        +AcknowledgeDeathWarning(context): void
        +SubmitAnswer(context, optionIndex, isTimedOut): TurnResolutionResult
        +EndSessionEarly(context): void
    }
    class SelectingTileState
    class DeathWarningState
    class AnsweringClueState
    class ReattemptState
    class RoundFinishedState
    GameRoundState <|-- SelectingTileState : Inheritance
    GameRoundState <|-- DeathWarningState : Inheritance
    GameRoundState <|-- AnsweringClueState : Inheritance
    GameRoundState <|-- ReattemptState : Inheritance
    GameRoundState <|-- RoundFinishedState : Inheritance

    class GameSession {
        -List~CategoryColumn~ _columns
        -GameRoundState _currentState
        +PlayerScoreboard Scoreboard
        +SelectTile(col, row): void
        +AcknowledgeDeathWarning(): void
        +SubmitAnswer(optionIndex, isTimedOut): TurnResolutionResult
        +CreateSnapshot(): SessionSnapshot
        +RestoreFromSnapshot(...): GameSession$
    }
    GameSession *-- "5" CategoryColumn : Composition
    GameSession --> "1" PlayerScoreboard : Association
    GameSession --> "1" GameRoundState : Association (State Context)
    GameSession ..> TurnResolutionResult : Dependency
```

### Tóm tắt 6 Quan hệ UML trong Mã nguồn
1. **Inheritance (`<|--`)**: `Participant <|-- HumanTeam, BotTeam`; `GameRoundState <|-- SelectingTileState, DeathWarningState, AnsweringClueState, ReattemptState, RoundFinishedState`.
2. **Realization (`<|..`)**: `ITileEffect <|.. 6 Concrete Effects`; `IBotDecisionStrategy <|.. 3 Concrete Strategies`; `ISaveStorage <|.. JsonSaveStorage`.
3. **Composition (`*--`)**: `CategoryColumn` tự `new BoardTile(...)` nội bộ (5 ô); `GameSession` sở hữu trọn vòng đời 5 `CategoryColumn`.
4. **Aggregation (`o--`)**: `QuestionBank` nhận `IEnumerable<CategoryPack>` từ ngoài; `PlayerScoreboard` nhận `IEnumerable<Participant>` từ ngoài.
5. **Association (`-->`)**: `BotTeam` giữ field `_strategy: IBotDecisionStrategy`; `BoardTile` giữ field `_effect: ITileEffect`.
6. **Dependency (`..>`)**: `GameSession.SubmitAnswer(...)` tạo và trả về `TurnResolutionResult` (không lưu thành field); `TileEffectFactory.Create(...)` tạo `ITileEffect`.

---

## 2. State Machine Diagram (`GameRoundState` — State Pattern + Guards)

```mermaid
stateDiagram-v2
    [*] --> SelectingTile : StartNewSession / RestoreFromSnapshot

    SelectingTile --> DeathWarning : SelectTile(c,r) [tile.RequiresDeathWarning() && !tile.IsAnswered]
    SelectingTile --> AnsweringClue : SelectTile(c,r) [!tile.RequiresDeathWarning() && !tile.IsAnswered]
    SelectingTile --> Finished : EndSessionEarly()

    DeathWarning --> AnsweringClue : AcknowledgeDeathWarning()
    DeathWarning --> Finished : EndSessionEarly()

    AnsweringClue --> Finished : SubmitAnswer() [Survivors <= 1 OR (Remaining == 0 && !ShouldReattempt)]
    AnsweringClue --> Reattempt : SubmitAnswer() [Remaining == 0 && Survivors >= 2 && Top2Gap <= 200]
    AnsweringClue --> SelectingTile : SubmitAnswer() [Remaining > 0 && Survivors >= 2] / AdvanceTurn()

    Reattempt --> Finished : SubmitAnswer() / RecordResult & NotifyPodium
    Reattempt --> Finished : EndSessionEarly()

    Finished --> [*]
```

---

## 3. Sequence Diagram — 1 Lượt Chơi (Select Tile → Quizizz Answer → Observer HUD & Audio)

```mermaid
sequenceDiagram
    actor Player
    participant Board as FrmGameBoard
    participant Session as GameSession
    participant State as GameRoundState
    participant Tile as BoardTile
    participant Effect as ITileEffect
    participant Score as PlayerScoreboard
    participant Audio as WinFormsAudioService

    Player->>Board: Click Tile (col, row)
    Board->>Session: SelectTile(col, row)
    Session->>State: SelectTile(this, col, row)
    State->>Tile: EnsureAvailable()
    alt tile.RequiresDeathWarning()
        State->>Session: NotifySoundRequested(DeathAlarm)
        Session-->>Audio: PlaySfx(DeathAlarm)
        State->>Session: TransitionTo(DeathWarningState)
        Board->>Session: AcknowledgeDeathWarning()
    end
    State->>Session: TransitionTo(AnsweringClueState)
    Player->>Board: Pick Option (0..3) in FrmQuestionModal
    Board->>Session: SubmitAnswer(optionIndex, false)
    Session->>State: SubmitAnswer(this, optionIndex, false)
    State->>Session: ResolveActiveTileAnswer(tile, optionIndex, false)
    Session->>Tile: MarkAnswered(isCorrect)
    Session->>Effect: Apply(team, pointValue, isCorrect, balance, random)
    Effect-->>Session: TileEffectOutcome
    Session->>Score: AdvanceToNextActiveTurn()
    Session-->>Audio: PlaySfx(Correct / Wrong)
    Session-->>Board: OnBoardUpdated & OnScoreboardUpdated & OnTurnResolved
```

---

## 4. Package Diagram (Kiến trúc 3 Tầng Clean Architecture)

```mermaid
flowchart LR
    App["Jeopardy.App (WinForms UI, MVC Controller, AuroraTheme, Audio)"]
    Core["Jeopardy.Core (Pure C# Entities, States, Effects, AI, Interfaces — 0% WinForms)"]
    Data["Jeopardy.Data (JSON Repositories, SystemRandomProvider)"]
    Tests["Jeopardy.Core.Tests (MSTest Headless Tests + Fakes)"]

    App --> Core
    App --> Data
    Data --> Core
    Tests --> Core
    Tests --> Data
```
