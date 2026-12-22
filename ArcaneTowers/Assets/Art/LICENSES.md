# Ліцензії графіки, шрифту та звуку

## Графіка — власна

Усі 3D-моделі, матеріали, шейдери, іконки й інтерфейс створює код проєкту:

| Що | Де код | Де результат |
|---|---|---|
| Юніти, споруди, арена, ангар | `Assets/Editor/Modeling` | `Assets/Art/Models`, `Assets/Prefabs` |
| Портрети карт, скрині, значки, іконка гри | `Assets/Editor/Modeling/IconStudio.cs` (знімки власних моделей) | `Assets/Art/Icons` |
| Панелі, кнопки, смужки | `Assets/Scripts/UI/Kit`, `Assets/Editor/Ui` | малюються під час гри |

Сторонніх моделей, текстур і зображень немає.

## Музика та звуки — власні

Синтезовані кодом `Assets/Editor/Audio`: мелодії записано нотами (`Music.cs`), ефекти — формулами (`SoundDesign.cs`).
Готових записів і семплів немає. Файли — `Assets/Audio`.

## Шрифт — Rubik (SIL Open Font License 1.1)

Автори — The Rubik Project Authors (https://github.com/googlefonts/rubik), файл узято з
https://github.com/google/fonts/tree/main/ofl/rubik. Ліцензія OFL дозволяє використовувати шрифт у грі, змінювати
його й поширювати разом із грою; зарезервованої назви шрифт не має. Текст ліцензії — `Assets/Fonts/OFL.txt`.

| Файл | Що це |
|---|---|
| `ArtSource/fonts/Rubik-VariableFont_wght.ttf` | оригінальний змінний шрифт (усі товщини в одному файлі) |
| `Assets/Fonts/Resources/Rubik-Medium.ttf`, `Rubik-Bold.ttf` | статичні копії товщини 500 і 700, зроблені скриптом `ArtSource/make_fonts.py` (Unity показує змінний шрифт лише найтоншим) |

## Ресурси попередніх версій

У попередніх версіях гри були пакети CraftPix.net (ліцензія Freebie), графіка та звуки Kenney.nl (CC0) і музика
RandomMind з OpenGameArt.org (CC0). У грі їх більше немає. Ліцензія CraftPix забороняє поширювати самі файли графіки, а
вони лишилися в історії git, тому репозиторій не можна робити публічним.
