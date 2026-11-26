# Ліцензії графіки та звуку

## Основна графіка — CraftPix.net (безкоштовні пакети)

Ліцензія Freebie (https://craftpix.net/file-licenses/): дозволено використовувати й змінювати в особистих
і комерційних проєктах та поширювати готову гру. **Заборонено поширювати самі файли графіки** (PNG/AI/EPS),
тому репозиторій із цими файлами не можна робити публічним. Зазначення автора не обов'язкове.

| Пакет | Звідки | Що використано | Папка в проєкті |
|---|---|---|---|
| Free 2D Fantasy Elf Warrior Character Sprites | https://craftpix.net/freebies/free-2d-fantasy-elf-warrior-character-sprites/ | юніти: Воїн (ельф-мечник), Лучник, Древень, Чарівниця — анімації й надгробки | `Assets/Art/CraftPix/Elves` |
| Free Castle 2D Game Assets | https://craftpix.net/freebies/free-castle-2d-game-assets/ | вежі та фортеця (3 стани руйнування), стіни | `Assets/Art/CraftPix/Castle` |
| Free Stone Tower Game Assets | https://craftpix.net/freebies/free-stone-tower-game-assets/ | снаряд башт (камінь), палаюча брила й вибух Вогняної кулі | `Assets/Art/CraftPix/StoneTower` |
| Free Tower Defense 2D Vector TileSet | https://craftpix.net/freebies/free-tower-defense-2d-vector-tileset/ | вулканічна арена: ґрунт, дороги, лавова річка, мости, скелі, декор | `Assets/Art/CraftPix/Volcano` |

## Ефекти, інтерфейс і звуки — Kenney.nl (CC0)

Ліцензія **Creative Commons Zero (CC0 1.0)**: вільне використання без обмежень.
https://creativecommons.org/publicdomain/zero/1.0/

| Пакет | Звідки | Що використано | Папка в проєкті |
|---|---|---|---|
| Particle Pack | https://kenney.nl/assets/particle-pack | магічні снаряди, іскри, кільця, лікування | `Assets/Art/Kenney/Particles` |
| Smoke Particles | https://kenney.nl/assets/smoke-particles | хмари пилу | `Assets/Art/Kenney/Smoke` |
| UI Pack | https://kenney.nl/assets/ui-pack | кнопки меню, паузи й результату | `Assets/Art/Kenney/UI` |
| Impact Sounds | https://kenney.nl/assets/impact-sounds | удари, влучання, руйнування | `Assets/Audio/Kenney/Impact` |
| Interface Sounds | https://kenney.nl/assets/interface-sounds | кліки, вибір карти, помилка | `Assets/Audio/Kenney/Interface` |
| Music Jingles | https://kenney.nl/assets/music-jingles | мелодії перемоги та поразки | `Assets/Audio/Kenney/Jingles` |

## Музика

Автор **RandomMind**, OpenGameArt.org, ліцензія **CC0** (вільне використання, авторство бажане, але не обов'язкове).

| Трек | Звідки | Де звучить | Файл у проєкті |
|---|---|---|---|
| Medieval: Market Day (loop) | https://opengameart.org/content/medieval-market-day | основна частина бою | `Assets/Audio/Music/BattleLoop_MarketDay.mp3` |
| Medieval: Minstrel Dance | https://opengameart.org/content/medieval-minstrel-dance | остання хвилина (енергія ×2) | `Assets/Audio/Music/FinalMinute_MinstrelDance.mp3` |

## Власні зміни
- Червоні (ворожі) версії ельфів, надгробків і прапорів на вежах (`Assets/Art/CraftPix/Generated`) створюються
  автоматично з оригінальних зелених перефарбуванням відтінку (див. `CraftPixLibrary.RecolorGreenToRed`).
- Стрілу лучника та службові фігури (`Assets/Art/Placeholder`) намальовано кодом проєкту.
