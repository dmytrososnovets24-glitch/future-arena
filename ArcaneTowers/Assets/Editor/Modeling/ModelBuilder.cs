using System;
using System.Collections.Generic;
using System.IO;
using Unity.Collections;
using Unity.Jobs;
using UnityEditor;
using UnityEngine;

namespace ArcaneTowers.EditorTools
{
    /// <summary>
    /// Збирає модель з «кісток»: у кожної кістки (таз, корпус, стегно…) своя точка обертання і своя сітка з MeshKit.
    /// Bone() додає кістку, Finish() запікає м'які тіні в щілинах і зберігає сітки та префаб.
    /// Модель будується «ногами на землі», Y — угору, Z — вперед.
    /// </summary>
    public class ModelBuilder
    {
        private class Part
        {
            public Transform transform;
            public MeshKit kit;
            public Material material;
        }

        private readonly List<Part> parts = new List<Part>();
        private readonly Dictionary<string, Part> byName = new Dictionary<string, Part>();

        public GameObject Root { get; }

        public ModelBuilder(string name)
        {
            Root = new GameObject(name);
        }

        public Transform this[string name] => byName[name].transform;

        /// <summary>Конструктор сітки вже створеної кістки.</summary>
        public MeshKit Kit(string name) => byName[name].kit;

        /// <summary>Нова кістка: parent — до якої кріпиться (порожньо — до кореня), position — де її суглоб.</summary>
        public MeshKit Bone(string name, string parent, float x, float y, float z, float rx = 0f, float ry = 0f, float rz = 0f,
            Material material = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(string.IsNullOrEmpty(parent) ? Root.transform : byName[parent].transform, false);
            go.transform.localPosition = new Vector3(x, y, z);
            go.transform.localRotation = Quaternion.Euler(rx, ry, rz);
            var part = new Part { transform = go.transform, kit = new MeshKit(), material = material };
            parts.Add(part);
            byName.Add(name, part);
            return part.kit;
        }

        /// <summary>Порожня точка на кістці (дуло, кріплення ефекту).</summary>
        public Transform Point(string name, string parent, float x, float y, float z, float rx = 0f, float ry = 0f, float rz = 0f)
        {
            Bone(name, parent, x, y, z, rx, ry, rz);
            return byName[name].transform;
        }

        /// <summary>
        /// Створює сітки й рендерери. meshPath — ассет, де лежать усі сітки моделі; occlusion — на яку відстань
        /// шукати сусідні деталі для тіней у щілинах (0 — не запікати).
        /// </summary>
        public GameObject Finish(string meshPath, Material material, float occlusion = 0.5f, bool ground = true, float strength = 1f)
        {
            if (occlusion > 0f) BakeOcclusion(occlusion, ground, strength);

            MeshLibrary library = MeshLibrary.Open(meshPath);
            foreach (Part part in parts)
            {
                if (part.kit.IsEmpty) continue;
                Mesh mesh = library.Store(part.kit.ToMesh(part.transform.name));
                part.transform.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
                part.transform.gameObject.AddComponent<MeshRenderer>().sharedMaterial = part.material != null ? part.material : material;
            }
            library.Close();
            return Root;
        }

        public static GameObject SavePrefab(GameObject root, string path)
        {
            EditorAssetUtils.EnsureFolder(Path.GetDirectoryName(path)?.Replace('\\', '/'));
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        // ---------- М'які тіні в щілинах (ambient occlusion) ----------

        /// <summary>
        /// З кожної вершини пускаємо промені на всі боки: що більше їх упирається в сусідні деталі, то темніша
        /// вершина. Так щілини, стики й місця під бронею самі стають темнішими.
        /// </summary>
        private void BakeOcclusion(float distance, bool ground, float strength)
        {
            // Запікання повільне, тому готові тіні лежать у Library: якщо геометрія не змінилася, беремо їх звідти.
            string cache = $"Library/Occlusion/{GeometryHash(distance, ground, strength)}.bin";
            if (LoadOcclusion(cache)) return;

            const int Layer = 31;
            const int Rays = 40;
            var colliders = new List<GameObject>();
            var owners = new List<Mesh>();
            foreach (Part part in parts)
            {
                if (part.kit.IsEmpty) continue;
                Mesh mesh = part.kit.ToMesh("ao");
                owners.Add(mesh);
                var go = new GameObject("ao") { layer = Layer };
                go.transform.SetPositionAndRotation(part.transform.position, part.transform.rotation);
                go.transform.localScale = part.transform.lossyScale;
                go.AddComponent<MeshCollider>().sharedMesh = mesh;
                colliders.Add(go);
            }
            if (ground)
            {
                var plane = new GameObject("ao") { layer = Layer };
                plane.transform.position = new Vector3(0f, -0.5f, 0f);
                plane.AddComponent<BoxCollider>().size = new Vector3(60f, 1f, 60f);
                colliders.Add(plane);
            }
            Physics.SyncTransforms();
            bool backfaces = Physics.queriesHitBackfaces;
            Physics.queriesHitBackfaces = true;

            Vector3[] sphere = SphereDirections(Rays * 2);
            foreach (Part part in parts)
            {
                if (part.kit.IsEmpty) continue;
                int count = part.kit.VertexCount;
                var commands = new NativeArray<RaycastCommand>(count * Rays, Allocator.TempJob);
                var hits = new NativeArray<RaycastHit>(count * Rays, Allocator.TempJob);
                var query = new QueryParameters(1 << Layer, false, QueryTriggerInteraction.Ignore, true);
                for (int i = 0; i < count; i++)
                {
                    Vector3 position = part.transform.TransformPoint(part.kit.Vertices[i]);
                    Vector3 normal = part.transform.TransformDirection(part.kit.Normals[i]);
                    for (int r = 0; r < Rays; r++)
                    {
                        Vector3 direction = (normal + sphere[(i * 7 + r * 2) % sphere.Length] * 0.95f).normalized;
                        commands[i * Rays + r] = new RaycastCommand(position + normal * 0.004f + direction * 0.004f, direction, query, distance);
                    }
                }
                RaycastCommand.ScheduleBatch(commands, hits, 64).Complete();

                for (int i = 0; i < count; i++)
                {
                    float blocked = 0f;
                    for (int r = 0; r < Rays; r++)
                    {
                        RaycastHit hit = hits[i * Rays + r];
                        if (hit.colliderEntityId != default) blocked += 1f - 0.65f * hit.distance / distance;
                    }
                    float open = 1f - Mathf.Clamp01(blocked / Rays * 1.25f * strength);
                    Color c = part.kit.Colors[i];
                    part.kit.Colors[i] = new Color(Mathf.Lerp(0.16f, 1f, open), c.g, c.b, c.a);
                }
                commands.Dispose();
                hits.Dispose();
            }

            Physics.queriesHitBackfaces = backfaces;
            foreach (GameObject go in colliders) UnityEngine.Object.DestroyImmediate(go);
            foreach (Mesh mesh in owners) UnityEngine.Object.DestroyImmediate(mesh);
            SaveOcclusion(cache);
        }

        private Hash128 GeometryHash(float distance, bool ground, float strength)
        {
            var hash = new Hash128();
            hash.Append(distance);
            hash.Append(strength);
            hash.Append(ground ? 1 : 0);
            foreach (Part part in parts)
            {
                Matrix4x4 place = part.transform.localToWorldMatrix;
                hash.Append(ref place);
                hash.Append(part.kit.Vertices);
                hash.Append(part.kit.Normals);
            }
            return hash;
        }

        /// <summary>Тінь кожної вершини — один байт, усі кістки підряд.</summary>
        private void SaveOcclusion(string path)
        {
            var bytes = new List<byte>();
            foreach (Part part in parts)
                foreach (Color c in part.kit.Colors) bytes.Add((byte)Mathf.RoundToInt(c.r * 255f));
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, bytes.ToArray());
        }

        private bool LoadOcclusion(string path)
        {
            if (!File.Exists(path)) return false;
            byte[] bytes = File.ReadAllBytes(path);
            int total = 0, at = 0;
            foreach (Part part in parts) total += part.kit.Colors.Count;
            if (bytes.Length != total) return false;
            foreach (Part part in parts)
                for (int i = 0; i < part.kit.Colors.Count; i++)
                {
                    Color c = part.kit.Colors[i];
                    part.kit.Colors[i] = new Color(bytes[at++] / 255f, c.g, c.b, c.a);
                }
            return true;
        }

        /// <summary>Рівномірно розкидані напрямки по сфері (спіраль Фібоначчі).</summary>
        private static Vector3[] SphereDirections(int count)
        {
            var result = new Vector3[count];
            for (int i = 0; i < count; i++)
            {
                float y = 1f - (i + 0.5f) / count * 2f;
                float radius = Mathf.Sqrt(1f - y * y);
                float angle = i * 2.39996323f;
                result[i] = new Vector3(Mathf.Cos(angle) * radius, y, Mathf.Sin(angle) * radius);
            }
            return result;
        }
    }

    /// <summary>
    /// Один файл, у якому лежать сітки моделі. При повторній збірці сітка з тією ж назвою оновлюється на місці —
    /// посилання з префабів не губляться.
    /// </summary>
    public class MeshLibrary
    {
        private readonly Dictionary<string, Mesh> existing = new Dictionary<string, Mesh>();
        private readonly HashSet<string> used = new HashSet<string>();
        private MeshBox box;

        public static MeshLibrary Open(string assetPath)
        {
            var library = new MeshLibrary { box = AssetDatabase.LoadMainAssetAtPath(assetPath) as MeshBox };
            if (library.box == null)
            {
                EditorAssetUtils.EnsureFolder(Path.GetDirectoryName(assetPath)?.Replace('\\', '/'));
                AssetDatabase.DeleteAsset(assetPath); // файл старого зразка
                library.box = ScriptableObject.CreateInstance<MeshBox>();
                AssetDatabase.CreateAsset(library.box, assetPath);
            }
            foreach (UnityEngine.Object asset in AssetDatabase.LoadAllAssetsAtPath(assetPath))
                if (asset is Mesh mesh) library.existing[mesh.name] = mesh;
            return library;
        }

        public Mesh Store(Mesh mesh)
        {
            used.Add(mesh.name);
            if (existing.TryGetValue(mesh.name, out Mesh old))
            {
                Copy(mesh, old);
                UnityEngine.Object.DestroyImmediate(mesh);
                EditorUtility.SetDirty(old);
                return old;
            }
            AssetDatabase.AddObjectToAsset(mesh, box);
            existing[mesh.name] = mesh;
            return mesh;
        }

        /// <summary>Переносить геометрію через методи сітки: так відеокарта одразу отримує нову форму.</summary>
        private static void Copy(Mesh from, Mesh to)
        {
            using Mesh.MeshDataArray data = Mesh.AcquireReadOnlyMeshData(from);
            NativeArray<byte> bytes = data[0].GetVertexData<byte>();
            to.Clear();
            to.indexFormat = from.indexFormat;
            to.SetVertexBufferParams(from.vertexCount, from.GetVertexAttributes());
            to.SetVertexBufferData(bytes, 0, 0, bytes.Length);
            to.triangles = from.triangles;
            to.RecalculateBounds();
        }

        /// <summary>Прибирає сітки, яких у новій версії моделі вже немає, і записує файл.</summary>
        public void Close()
        {
            foreach (var pair in existing)
                if (!used.Contains(pair.Key)) UnityEngine.Object.DestroyImmediate(pair.Value, true);
            EditorUtility.SetDirty(box);
            AssetDatabase.SaveAssetIfDirty(box);
        }
    }
}
