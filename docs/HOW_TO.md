# Future Arena — як щось змінити

Короткі відповіді на типові завдання захисту. Спершу відкрий проєкт `ArcaneTowers` в Unity 6000.3.28f1 і сцену
`Assets/Scenes/Main.unity`.

## Змінити параметр юніта (HP, шкода, швидкість…)

1. У вікні Project відкрий `Assets/Data/Units` і вибери ассет:

   | Файл | У грі |
   |---|---|
   | `Warrior` | Тінь |
   | `Archer` | Спектр |
   | `Treant` | Мех-01 |
   | `Sorceress` | Оса |

2. Зміни число в Inspector, наприклад `Max Hp` або `Damage`, і натисни Play.

Код чіпати не треба: `UnitCombat` і `Health` беруть числа з `UnitData`. Команда Build Scene ці числа не перезаписує.
Вартість карти — у `Assets/Data/Cards`, HP і шкода споруд — у `Assets/Data/Towers`.

## Додати нову карту

1. Юніт: у `Assets/Data/Units` натисни Create → Arcane Towers → Unit Data (або Ctrl+D на наявному) і задай числа.
   Поля `View` та `Enemy View` — 3D-моделі з `Assets/Prefabs/Units`.
2. Карта: у `Assets/Data/Cards` — Create → Arcane Towers → Unit Card. Вкажи `Unit`, `Cost`, `Display Name`, `Icon`.
   Поле `Count` = 3 викличе одразу трьох юнітів.
3. Колода: у `Assets/Data/Decks/PlayerDeck` заміни одну з шести карт на нову.

Нове **заклинання** — клас, що успадковує `SpellCardData` (приклад: `HealCardData` + `HealZoneEffect`), де треба
написати метод `Play(position, team)`.

## Змінити, кого може бити юніт

Поле `Targets` у його `UnitData`: `Ground`, `Air`, `Buildings` у будь-якому поєднанні. Наприклад, щоб «Тінь» діставала
дрони, додай `Air`. Перевірка — `TargetMask.Allows` у `UnitLayer.cs`.

## Змінити правило вибору цілі

Зараз юніт бере **найближчу** допустиму ціль: `TargetRegistry.FindClosest`, викликається з `UnitCombat.FindTarget`.
Щоб бив найслабшого в радіусі, у циклі `FindClosest` порівнюй не відстань, а HP:

```csharp
// було:  if (distance <= maxDistance && distance < bestDistance)
// стане: if (distance <= maxDistance && (best == null || candidate.Current < best.Current))
```

Цим методом користуються і юніти, і башти, тож правило зміниться для всіх. Щоб лише для юнітів — зроби поруч метод
`FindWeakest` і виклич його з `UnitCombat.FindTarget`.

## Змінити правила матчу

| Що | Де |
|---|---|
| Тривалість матчу, остання хвилина | об'єкт `Systems` у сцені → `MatchTimer` |
| Старт, максимум і швидкість енергії | компоненти `EnergySystem` у сцені |
| Хто перемагає, коли вийшов час | `MatchRules.ResolveByTime` |
| Куди можна ставити війська | `UnitCardData.CanPlaceAt` → `Arena.IsOnTeamHalf` |
| Як часто думає комп'ютер, що він любить | `AIController`, `ScoredAIStrategy` (числа `score`) |

## Змінити вигляд або звук

- Колір команди — `Editor/Modeling/Palette.cs`, форма юніта — `MechModel`, `SoldierModel`, `DroneModel`;
  потім Tools → Arcane Towers → Build Scene.
- Звук — метод у `Editor/Audio/SoundDesign.cs`, мелодія — `Editor/Audio/Music.cs`;
  потім Tools → Arcane Towers → Render Sounds.

## Перевірити, що нічого не зламалося

Window → General → Test Runner → вкладки EditMode і PlayMode → Run All.

## Питання, які можуть поставити

**Чому комп'ютер не махлює?** Він викликає той самий `CardPlayer.TryPlay`, що й гравець: така сама енергія, колода й
зони.

**Навіщо події `GameEvents`?** Щоб бій не залежав від звуку й інтерфейсу. Можна вимкнути `AudioManager` — гра працюватиме.

**Як юніт обходить башту й не застрягає?** Поки пряма до цілі вільна, він просто йде. Коли її щось перекрило, `PathFinder`
шукає шлях алгоритмом A\* по сітці: щоразу бере клітинку, через яку весь шлях обіцяє бути найкоротшим.

**Чому числа в ScriptableObject, а не в коді?** Баланс змінюється без програмування, а одна карта — один файл.

**Чому ноги не ковзають?** `Gait` фіксує ступню в точці на підлозі, а `Limb` підганяє під неї коліно.

**Звідки моделі та звуки?** Їх створює код редактора: сітки — `MeshKit`, звук — формули в `Wave` та `SoundDesign`.
Сторонній ресурс один — шрифт Rubik (ліцензія OFL).
