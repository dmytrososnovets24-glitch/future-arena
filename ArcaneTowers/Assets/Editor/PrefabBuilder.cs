using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static ArcaneTowers.EditorTools.EditorAssetUtils;

namespace ArcaneTowers.EditorTools
{
    /// <summary>
    /// Збирає префаби гри з моделей, побудованих кодом (папка Modeling): юніти, башти, арену, снаряди, заклинання.
    /// Синя й червона команди — ті самі сітки з різними матеріалами.
    /// </summary>
    public static class PrefabBuilder
    {
        private const string Models = "Assets/Art/Models";
        private const string Folder = "Assets/Prefabs";

        // ---------- Юніти ----------

        /// <summary>Модель юніта разом з анімацією, обидві команди. Повертає {свій, ворожий}.</summary>
        public static UnitView[] UnitViews(string name)
        {
            GameObject model = UnitModel(name).Finish($"{Models}/Units/{name}.asset", Palette.BlueMaterial);
            AddUnitView(model, name);
            return SaveBothTeams<UnitView>(model, $"{Folder}/Units/{name}");
        }

        internal static ModelBuilder UnitModel(string name)
        {
            switch (name)
            {
                case "Mech": return MechModel.Build(name);
                case "Trooper": return SoldierModel.Trooper(name);
                case "Ninja": return SoldierModel.Ninja(name);
                case "Drone": return DroneModel.Build(name);
                default: throw new System.ArgumentException("Невідома модель " + name);
            }
        }

        internal static UnitView AddUnitView(GameObject model, string name)
        {
            switch (name)
            {
                case "Mech":
                {
                    var view = model.AddComponent<MechView>();
                    SetField(view, "height", 3.1f);
                    return view;
                }
                case "Drone":
                {
                    var view = model.AddComponent<DroneView>();
                    SetField(view, "height", 2.15f);
                    return view;
                }
                case "Trooper": return AddSoldier(model, SoldierStyle.Rifle);
                default: return AddSoldier(model, SoldierStyle.Blade);
            }
        }

        /// <summary>Піхотинець: у ніндзя ще слід від леза й два кінці шарфа, що розвіваються.</summary>
        private static SoldierView AddSoldier(GameObject model, SoldierStyle style)
        {
            var view = model.AddComponent<SoldierView>();
            SetField(view, "style", style);
            SetField(view, "height", 1.95f);
            SetField(view, "turnSpeed", style == SoldierStyle.Blade ? 900f : 620f);
            if (style != SoldierStyle.Blade) return view;

            var trail = model.AddComponent<BladeTrail>();
            SetField(trail, "bladeBase", Find(model, "BladeBase"));
            SetField(trail, "bladeTip", Find(model, "BladeTip"));
            SetField(trail, "material", Palette.Glow("Trail", FxAssets.Slash(), 4.2f, 0.45f));
            SetField(view, "trail", trail);

            var scarves = new Scarf[2];
            for (int i = 0; i < 2; i++)
            {
                scarves[i] = Find(model, i == 0 ? "ScarfL" : "ScarfR").gameObject.AddComponent<Scarf>();
                SetField(scarves[i], "material", Palette.BlueMaterial);
                SetField(scarves[i], "length", i == 0 ? 1.0f : 0.80f);
                SetField(scarves[i], "width", i == 0 ? 0.17f : 0.14f);
                SetField(scarves[i], "phase", i * 2.1f);
            }
            SetList(view, "scarves", scarves);
            return view;
        }

        private static Transform Find(GameObject root, string name)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            throw new System.ArgumentException("Немає кістки " + name);
        }

        /// <summary>Об'єкт правил юніта: здоров'я, рух, бій і смужка HP. Модель додається під час гри.</summary>
        public static Unit Unit()
        {
            var root = new GameObject("Unit");
            Health health = root.AddComponent<Health>();
            root.AddComponent<UnitMovement>();
            root.AddComponent<UnitCombat>();
            Unit unit = root.AddComponent<Unit>();
            HealthBar bar = AddHealthBar(root.transform, health, 2.5f, new Vector2(1.35f, 0.24f), 200f, false);
            SetField(unit, "healthBar", bar);
            return Save<Unit>(root, $"{Folder}/Units/Unit.prefab");
        }

        // ---------- Башти ----------

        public static TowerView[] TowerViews(TowerType type)
        {
            bool fortress = type == TowerType.Fortress;
            string name = fortress ? "Fortress" : "SideTower";
            ModelBuilder builder = fortress ? TowerModel.Fortress(name, Palette.TeamCrystal(Team.Player)) : TowerModel.Side(name);
            GameObject model = builder.Finish($"{Models}/Towers/{name}.asset", Palette.BlueMaterial);
            var view = model.AddComponent<TowerView>();
            SetField(view, "height", fortress ? 4.2f : 3f);
            SetField(view, "size", fortress ? 1.7f : 1f);
            SetField(view, "power", fortress ? 0.8f : 0.75f);
            if (!fortress) AddShield(model.transform);
            return SaveBothTeams<TowerView>(model, $"{Folder}/Towers/{name}");
        }

        /// <summary>Купол силового щита: півсфера одиничного радіуса, розтягнута під розмір башти.</summary>
        private static void AddShield(Transform tower)
        {
            var kit = new MeshKit();
            kit.Use(Slot.Glow).Ball(1f, 56, 18, 0f, 90f);
            MeshLibrary library = MeshLibrary.Open($"{Models}/Towers/Shield.asset");
            Transform dome = MeshObject("Shield", tower, library.Store(kit.ToMesh("Shield")), Shield(Team.Player)).transform;
            library.Close();
            dome.localScale = new Vector3(1.85f, 2.75f, 1.85f);
        }

        private static Material Shield(Team team) => Palette.Special("Shield_" + team, "Arena/Shield", m =>
            m.SetColor("_Color", team == Team.Player ? new Color(0.25f, 0.95f, 1.7f) : new Color(1.8f, 0.42f, 0.30f)));

        // ---------- Смужка HP ----------

        public static HealthBar AddHealthBar(Transform parent, Health health, float height, Vector2 size, float hpPerSegment, bool tower)
        {
            var root = new GameObject("HealthBar");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = Field.Up * height;
            MeshRenderer quad = Quad("Bar", root.transform, Palette.Special("Bar", "Arena/Bar", m => { }));

            HealthBar bar = root.AddComponent<HealthBar>();
            SetField(bar, "health", health);
            SetField(bar, "bar", quad);
            SetField(bar, "size", size);
            SetField(bar, "hpPerSegment", hpPerSegment);
            SetField(bar, "alwaysVisible", tower);
            if (!tower) return bar;

            TextMesh label = WorldText.Create(root.transform, "HpLabel", new Vector3(0f, size.y * 0.5f + 0.36f, 0f), 0.62f, Color.white, 12, true);
            label.text = Mathf.CeilToInt(health.Max).ToString();
            SetField(bar, "label", label);
            SetList(bar, "labelOutline", WorldText.AddOutline(label, new Color(0.03f, 0.05f, 0.10f), 0.045f));
            return bar;
        }

        // ---------- Снаряди ----------

        /// <summary>Енергетичний заряд: світний промінь і м'яке сяйво довкола.</summary>
        public static Projectile Bolt(string name, Color color, float size, float length)
        {
            var root = new GameObject(name);
            Material core = Palette.Glow("Bolt_" + name, FxAssets.Strip(), 4.5f, 0.85f);
            core.SetColor("_Color", color);
            Material halo = Palette.Glow("Halo_" + name, FxAssets.Soft(), 0.9f, 0f);
            halo.SetColor("_Color", color);

            Transform streak = MeshObject("Streak", root.transform, FxMesh("Beam"), core).transform;
            Transform glow = MeshObject("Halo", streak, FxMesh("Beam"), halo).transform;
            glow.localScale = new Vector3(3.4f, 3.4f, 1.5f);
            glow.localPosition = Vector3.back * 0.25f;

            Projectile projectile = root.AddComponent<Projectile>();
            SetField(projectile, "color", color);
            SetField(projectile, "size", size);
            SetField(projectile, "streak", streak);
            SetField(projectile, "streakLength", length);
            return Save<Projectile>(root, $"{Folder}/Projectiles/{name}.prefab");
        }

        // ---------- Заклинання ----------

        public static FireballEffect OrbitalStrike()
        {
            var root = new GameObject("OrbitalStrike");
            MeshRenderer mark = Quad("Mark", root.transform, FxAssets.Mark("Target", 2, 2.4f, false));
            mark.transform.localPosition = Field.Up * 0.06f;
            MeshRenderer beam = MeshObject("Beam", root.transform, FxMesh("Beam"), Palette.Glow("StrikeBeam", FxAssets.Strip(), 2.2f, 0.7f));
            beam.transform.localRotation = Quaternion.LookRotation(Field.Up, Vector3.up);

            FireballEffect effect = root.AddComponent<FireballEffect>();
            SetField(effect, "mark", mark);
            SetField(effect, "beam", beam);
            return Save<FireballEffect>(root, $"{Folder}/Spells/OrbitalStrike.prefab");
        }

        public static HealZoneEffect RepairField()
        {
            var root = new GameObject("RepairField");
            MeshRenderer floor = Quad("Floor", root.transform, FxAssets.Mark("Repair", 3, 1.25f, false));
            floor.transform.localPosition = Field.Up * 0.06f;
            MeshRenderer wall = MeshObject("Wall", root.transform, FxMesh("Fence"), Palette.Glow("Fence", FxAssets.Fence(), 1.1f, 0.15f));

            HealZoneEffect effect = root.AddComponent<HealZoneEffect>();
            SetField(effect, "field", floor);
            SetField(effect, "wall", wall);
            return Save<HealZoneEffect>(root, $"{Folder}/Spells/RepairField.prefab");
        }

        // ---------- Підказка під курсором ----------

        public static PlacementGuide PlacementGuide(Transform parent)
        {
            var root = new GameObject("PlacementGuide");
            root.transform.SetParent(parent, false);
            float half = ArenaLayout.Width * 0.5f, bottom = -ArenaLayout.Height * 0.5f, top = -ArenaLayout.RiverHalfHeight;
            MeshRenderer zone = Quad("Zone", root.transform, Palette.Special("Zone", "Arena/Zone", m => m.SetVector("_Rect", new Vector4(-half, bottom, half, top))));
            zone.transform.localPosition = new Vector3(0f, (bottom + top) * 0.5f, -0.03f);
            zone.transform.localScale = new Vector3(half * 2f, top - bottom, 1f);
            MeshRenderer cursor = Quad("Cursor", root.transform, FxAssets.Mark("Target", 2, 2.4f, false));

            PlacementGuide guide = root.AddComponent<PlacementGuide>();
            SetField(guide, "zone", zone);
            SetField(guide, "cursor", cursor);
            SetField(guide, "hologram", Palette.Special("Hologram", "Arena/Hologram", m => { }));
            return guide;
        }

        // ---------- Допоміжне ----------

        /// <summary>Сітка ефекту: квадрат на підлозі, промінь або стінка.</summary>
        private static Mesh FxMesh(string name)
        {
            string path = $"{Models}/Fx/{name}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh != null) return mesh;
            mesh = name == "Beam" ? FxAssets.BeamMesh() : name == "Fence" ? FxAssets.FenceMesh() : FxAssets.White(FxAssets.FloorQuad());
            EnsureFolder($"{Models}/Fx");
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        private static MeshRenderer Quad(string name, Transform parent, Material material) =>
            MeshObject(name, parent, FxMesh("Quad"), material);

        private static MeshRenderer MeshObject(string name, Transform parent, Mesh mesh, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return renderer;
        }

        /// <summary>Зберігає синій префаб, перефарбовує модель у червоне й зберігає ворожий.</summary>
        private static T[] SaveBothTeams<T>(GameObject model, string path) where T : Component
        {
            GameObject enemy = Object.Instantiate(model);
            var map = new Dictionary<Material, Material>
            {
                { Palette.BlueMaterial, Palette.RedMaterial },
                { Palette.TeamCrystal(Team.Player), Palette.TeamCrystal(Team.Enemy) },
                { Shield(Team.Player), Shield(Team.Enemy) }
            };
            foreach (Renderer r in enemy.GetComponentsInChildren<Renderer>(true))
                if (map.TryGetValue(r.sharedMaterial, out Material red)) r.sharedMaterial = red;
            foreach (Scarf scarf in enemy.GetComponentsInChildren<Scarf>()) SetField(scarf, "material", Palette.RedMaterial);
            return new[] { Save<T>(model, path + "_Player.prefab"), Save<T>(enemy, path + "_Enemy.prefab") };
        }

        private static T Save<T>(GameObject root, string path) where T : Component =>
            ModelBuilder.SavePrefab(root, path).GetComponent<T>();
    }
}
