using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static ArcaneTowers.EditorTools.EditorAssetUtils;

namespace ArcaneTowers.EditorTools
{
    /// <summary>
    /// Створює ассети даних: башти, юніти, карти, колоди, звуки. Баланс (HP, шкода, вартість) задається лише при
    /// першому створенні ассета й далі НЕ перезаписується — його можна міняти вручну в Inspector.
    /// Вигляд (моделі, назви, портрети) оновлюється при кожному збиранні.
    /// </summary>
    public static class GameDataBuilder
    {
        private const string Folder = "Assets/Data";

        public class GameData
        {
            public TowerData Fortress, SideTower;
            public DeckData PlayerDeck, EnemyDeck;
            public SoundBank Sounds;
        }

        public static GameData Create()
        {
            var data = new GameData();

            // --- Споруди ---
            data.Fortress = LoadOrCreate<TowerData>($"{Folder}/Towers/Fortress.asset", d =>
            {
                d.maxHp = 3000f; d.bodyRadius = 2.3f;
                d.attackRange = 7.5f; d.damage = 80f; d.attackInterval = 1f; d.projectileSpeed = 14f;
            });
            data.SideTower = LoadOrCreate<TowerData>($"{Folder}/Towers/SideTower.asset", d =>
            {
                d.maxHp = 1500f; d.bodyRadius = 1.5f;
                d.attackRange = 7f; d.damage = 55f; d.attackInterval = 0.8f; d.projectileSpeed = 14f;
            });
            Projectile boltPlayer = PrefabBuilder.Bolt("TowerBolt_Player", TeamColors.Player, 0.42f, 1.7f);
            Projectile boltEnemy = PrefabBuilder.Bolt("TowerBolt_Enemy", TeamColors.Enemy, 0.42f, 1.7f);
            foreach (TowerData tower in new[] { data.Fortress, data.SideTower })
            {
                tower.projectilePrefab = boltPlayer;
                tower.enemyProjectilePrefab = boltEnemy;
                EditorUtility.SetDirty(tower);
            }

            // --- Юніти: баланс (розділ 6 завдання). Імена файлів — ролі з завдання, назви в грі — нижче ---
            var warrior = LoadOrCreate<UnitData>($"{Folder}/Units/Warrior.asset", d =>
            {
                d.maxHp = 750f; d.bodyRadius = 0.5f;
                d.damage = 95f; d.attackInterval = 1.1f; d.attackRange = 0.9f; d.detectRange = 5.5f;
                d.moveSpeed = 1.3f;
                d.layer = UnitLayer.Ground;
                d.targets = TargetMask.Ground | TargetMask.Buildings; // повітряних не б'є
            });
            var archer = LoadOrCreate<UnitData>($"{Folder}/Units/Archer.asset", d =>
            {
                d.maxHp = 320f; d.bodyRadius = 0.5f;
                d.damage = 60f; d.attackInterval = 1f; d.attackRange = 5f; d.detectRange = 6f;
                d.moveSpeed = 1.2f;
                d.layer = UnitLayer.Ground;
                d.targets = TargetMask.All; // і наземні, і повітряні
                d.projectileSpeed = 12f;
            });
            var treant = LoadOrCreate<UnitData>($"{Folder}/Units/Treant.asset", d =>
            {
                d.maxHp = 2600f; d.bodyRadius = 1.4f;
                d.damage = 160f; d.attackInterval = 1.6f; d.attackRange = 2f; d.detectRange = 7f;
                d.moveSpeed = 0.7f;
                d.layer = UnitLayer.Ground;
                d.targets = TargetMask.Buildings; // лише будівлі
            });
            var sorceress = LoadOrCreate<UnitData>($"{Folder}/Units/Sorceress.asset", d =>
            {
                d.maxHp = 380f; d.bodyRadius = 0.75f;
                d.damage = 75f; d.attackInterval = 0.9f; d.attackRange = 2.5f; d.detectRange = 5.5f;
                d.moveSpeed = 1.8f;
                d.layer = UnitLayer.Air; // літає: піхота з мечем і Мех її не дістають
                d.targets = TargetMask.Ground | TargetMask.Buildings;
                d.projectileSpeed = 12f;
            });

            // --- Юніти: моделі, розмір і тривалість замаху ---
            SetLook(warrior, "Тінь", "Ninja", 1.28f, 0.22f);
            SetLook(archer, "Спектр", "Trooper", 1.28f, 0.16f,
                PrefabBuilder.Bolt("PlasmaBolt_Player", TeamColors.Player, 0.24f, 1.1f), PrefabBuilder.Bolt("PlasmaBolt_Enemy", TeamColors.Enemy, 0.24f, 1.1f));
            SetLook(treant, "Мех-01", "Mech", 1.15f, 0.50f);
            SetLook(sorceress, "Оса", "Drone", 0.95f, 0.14f,
                PrefabBuilder.Bolt("DroneBolt_Player", new Color(0.55f, 0.70f, 1f), 0.22f, 0.8f), PrefabBuilder.Bolt("DroneBolt_Enemy", new Color(1f, 0.52f, 0.28f), 0.22f, 0.8f));

            // --- Карти ---
            var warriorCard = UnitCard("Warrior", "CardNinja", warrior, 3, "Кібер-ніндзя: ближній бій енергокатаною. Б'є наземні цілі й споруди.");
            var archerCard = UnitCard("Archer", "CardTrooper", archer, 3, "Штурмовик із плазмовим карабіном: б'є здалеку по наземних і повітряних цілях.");
            var treantCard = UnitCard("Treant", "CardMech", treant, 5, "Важкий бойовий мех: дуже міцний, з гармат б'є лише споруди.");
            var sorceressCard = UnitCard("Sorceress", "CardDrone", sorceress, 4, "Бойовий дрон: літає над полем, мало HP. Піхота з мечем і мех його не дістають.");

            var fireball = LoadOrCreate<FireballCardData>($"{Folder}/Cards/Fireball.asset", c =>
            {
                c.cost = 4;
                c.radius = 2.5f; c.damage = 420f; c.buildingDamageFactor = 0.35f; c.travelTime = 0.6f;
            });
            fireball.effectPrefab = PrefabBuilder.OrbitalStrike();
            Describe(fireball, "CardStrike", "Орбітальний удар", "Промінь з орбіти б'є всіх ворогів у колі. Споруди пошкоджує слабше.");

            var heal = LoadOrCreate<HealCardData>($"{Folder}/Cards/Heal.asset", c =>
            {
                c.cost = 3;
                c.radius = 3f; c.totalHeal = 450f; c.duration = 3f; c.tickInterval = 0.5f;
            });
            heal.effectPrefab = PrefabBuilder.RepairField();
            Describe(heal, "CardRepair", "Ремонтне поле", "Нанороботи відновлюють HP своїм військам у зоні протягом 3 с.");

            data.Sounds = LoadOrCreate<SoundBank>($"{Folder}/Audio/SoundBank.asset", b => { });
            AudioStudio.Fill(data.Sounds);

            // --- Колоди (6 карт: 4 війська + 2 заклинання) ---
            var allCards = new List<CardData> { warriorCard, archerCard, treantCard, sorceressCard, fireball, heal };
            data.PlayerDeck = LoadOrCreate<DeckData>($"{Folder}/Decks/PlayerDeck.asset", d => d.cards = new List<CardData>(allCards));
            data.EnemyDeck = LoadOrCreate<DeckData>($"{Folder}/Decks/EnemyDeck.asset", d => d.cards = new List<CardData>(allCards));
            return data;
        }

        private static void SetLook(UnitData unit, string displayName, string model, float scale, float windup,
            Projectile projectile = null, Projectile enemyProjectile = null)
        {
            UnitView[] views = PrefabBuilder.UnitViews(model);
            unit.displayName = displayName;
            unit.view = views[0];
            unit.enemyView = views[1];
            unit.visualScale = scale;
            unit.attackWindup = windup;
            unit.projectilePrefab = projectile;
            unit.enemyProjectilePrefab = enemyProjectile;
            EditorUtility.SetDirty(unit);
        }

        private static UnitCardData UnitCard(string fileName, string icon, UnitData unit, int cost, string description)
        {
            var card = LoadOrCreate<UnitCardData>($"{Folder}/Cards/{fileName}.asset", c =>
            {
                c.unit = unit;
                c.cost = cost;
            });
            Describe(card, icon, unit.displayName, description);
            return card;
        }

        private static void Describe(CardData card, string icon, string displayName, string description)
        {
            card.icon = IconStudio.Load(icon);
            card.displayName = displayName;
            card.description = description;
            EditorUtility.SetDirty(card);
        }
    }
}
