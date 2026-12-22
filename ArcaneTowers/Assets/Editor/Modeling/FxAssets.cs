using UnityEditor;
using UnityEngine;
using static ArcaneTowers.EditorTools.EditorAssetUtils;

namespace ArcaneTowers.EditorTools
{
    /// <summary>Готує матеріали, сітки й текстури для ефектів і створює об'єкт Fx у сцені.</summary>
    public static class FxAssets
    {
        private const string Folder = "Assets/Art/Models/Fx";

        public static Fx Create(Transform parent)
        {
            var go = new GameObject("Fx");
            go.transform.SetParent(parent, false);
            var fx = go.AddComponent<Fx>();

            SetField(fx, "smokeMaterial", Puffs("Smoke", 0f, 0.88f));
            SetField(fx, "fireMaterial", Puffs("Fire", 2.6f, 0.96f));
            SetField(fx, "shardMaterial", Palette.Special("Fx_Shard", "Arena/Shard", m => m.renderQueue = -1));
            SetField(fx, "glowMaterial", Palette.Glow("Flash", Soft(), 1.5f, 0.55f, 0.5f));
            SetField(fx, "sparkMaterial", Palette.Glow("Spark", Soft(), 5f, 0.6f));
            SetField(fx, "beamMaterial", Palette.Glow("Beam", Strip(), 4f, 0.9f));
            SetField(fx, "ringMaterial", Mark("Ring", 0, 2.6f, false));
            SetField(fx, "scorchMaterial", Mark("Scorch", 1, 5f, true));
            SetField(fx, "plusMaterial", Palette.Glow("Plus", Plus(), 2.2f, 0.45f));

            MeshLibrary library = MeshLibrary.Open(Folder + "/FxMeshes.asset");
            SetField(fx, "shardMesh", library.Store(White(new MeshKit().Use(Slot.Steel).Block(0f, -0.5f, 0f, 1f, 1.3f, 0.6f, 0.7f, 0.9f, 0f, 0.2f, -0.1f).ToMesh("Shard", false))));
            SetField(fx, "floorQuad", library.Store(FloorQuad()));
            SetField(fx, "beamMesh", library.Store(BeamMesh()));
            library.Close();
            return fx;
        }

        private static Material Puffs(string name, float emission, float density) => Palette.Special("Fx_" + name, "Arena/Puff", m =>
        {
            m.SetTexture("_MainTex", Clouds());
            m.SetFloat("_Emission", emission);
            m.SetFloat("_Density", density);
            m.renderQueue = -1;
        });

        public static Material Mark(string name, int shape, float intensity, bool dark) => Palette.Special("Mark_" + name, "Arena/Mark", m =>
        {
            m.SetFloat("_Shape", shape);
            m.SetFloat("_Intensity", intensity);
            string[] keywords = { "_SHAPE_RING", "_SHAPE_SCORCH", "_SHAPE_TARGET", "_SHAPE_FIELD" };
            foreach (string keyword in keywords) m.DisableKeyword(keyword);
            m.EnableKeyword(keywords[shape]);
            m.SetFloat("_Source", (float)UnityEngine.Rendering.BlendMode.One);
            m.SetFloat("_Destination", (float)(dark ? UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha : UnityEngine.Rendering.BlendMode.One));
        });

        /// <summary>М'яке кругле сяйво.</summary>
        public static Texture2D Soft() => Paint("Soft", 128, (x, y) =>
        {
            float r = Mathf.Clamp01(1f - Mathf.Sqrt(x * x + y * y));
            return Mathf.Pow(r, 2.2f) * 0.75f + Mathf.Pow(r, 7f) * 0.25f;
        });

        /// <summary>Смуга променя: яскрава посередині, з округлими кінцями.</summary>
        public static Texture2D Strip() => Paint("Strip", 128, (x, y) =>
        {
            float across = Mathf.Clamp01(1f - Mathf.Abs(y)), end = Mathf.Clamp01((1f - Mathf.Abs(x)) * 9f);
            return (Mathf.Pow(across, 2.6f) * 0.55f + Mathf.SmoothStep(0f, 1f, (across - 0.62f) * 4.5f) * 0.45f) * end;
        });

        /// <summary>Слід леза: x — від хвоста до леза, y — від руків'я до вістря. Яскравий тонкий край і прозорий шлейф.</summary>
        public static Texture2D Slash() => Paint("Slash", 128, (x, y) =>
        {
            float life = x * 0.5f + 0.5f, across = y * 0.5f + 0.5f;
            float edge = Mathf.SmoothStep(0f, 1f, (across - 0.80f) * 7f) * Mathf.SmoothStep(0f, 1f, (1f - across) * 16f);
            float streaks = 0.75f + 0.25f * Mathf.Sin(across * 46f + life * 3f);
            return (Mathf.Pow(across, 2.4f) * 0.34f * streaks + edge * 0.66f) * Mathf.SmoothStep(0f, 1f, life * 1.25f);
        });

        /// <summary>«Плюс» ремонту.</summary>
        private static Texture2D Plus() => Paint("Plus", 128, (x, y) =>
        {
            x = Mathf.Abs(x); y = Mathf.Abs(y);
            float distance = Mathf.Min(Mathf.Max(x - 0.62f, y - 0.21f), Mathf.Max(x - 0.21f, y - 0.62f));
            return Mathf.SmoothStep(1f, 0f, distance * 14f + 0.5f) * 0.85f + Mathf.Clamp01(1f - distance * 3.2f) * 0.15f;
        });

        /// <summary>Енергетична стінка: яскрава біля підлоги, вгорі тане; з вертикальними смугами.</summary>
        public static Texture2D Fence() => Paint("Fence", 128, (x, y) =>
        {
            float up = y * 0.5f + 0.5f;
            float stripes = 0.62f + 0.38f * Mathf.Pow(Mathf.Abs(Mathf.Sin((x + 1f) * Mathf.PI * 4f)), 3f);
            return Mathf.Pow(1f - up, 2.4f) * stripes + Mathf.SmoothStep(0f, 1f, 1f - up * 26f) * 0.5f;
        });

        /// <summary>Промінь лампи в запиленому повітрі: яскравий угорі, розсіюється донизу.</summary>
        public static Texture2D Shaft() => Paint("Shaft", 128, (x, y) =>
        {
            float up = y * 0.5f + 0.5f, across = Mathf.Clamp01(1f - Mathf.Abs(x));
            return Mathf.SmoothStep(0f, 1f, across * 1.25f) * (0.18f + 0.82f * up * up) * Mathf.Clamp01((1f - up) * 14f);
        });

        /// <summary>Промінь сканера: яскравий біля інструмента, а вдалині згасає до нуля, бо кінець висить у повітрі.</summary>
        public static Texture2D ScanBeam() => Paint("ScanBeam", 128, (x, y) =>
        {
            float up = y * 0.5f + 0.5f, across = Mathf.Clamp01(1f - Mathf.Abs(x));
            return Mathf.SmoothStep(0f, 1f, across * 1.25f) * Mathf.SmoothStep(0f, 1f, up) * Mathf.Clamp01((1f - up) * 14f);
        });

        /// <summary>Напис для світлодіодного табло: літери 5×7 крапок, один тексель — один діод.</summary>
        public static Texture2D LedText()
        {
            var font = new System.Collections.Generic.Dictionary<char, string>
            {
                ['F'] = "11111 10000 10000 11110 10000 10000 10000", ['U'] = "10001 10001 10001 10001 10001 10001 01110",
                ['T'] = "11111 00100 00100 00100 00100 00100 00100", ['R'] = "11110 10001 10001 11110 10100 10010 10001",
                ['E'] = "11111 10000 10000 11110 10000 10000 11111", ['A'] = "01110 10001 10001 11111 10001 10001 10001",
                ['N'] = "10001 11001 10101 10011 10001 10001 10001", ['>'] = "10000 01000 00100 00010 00100 01000 10000",
                ['*'] = "00100 01110 11111 11111 11111 01110 00100", [' '] = "00000 00000 00000 00000 00000 00000 00000"
            };
            const string message = "FUTURE ARENA  >>>  *  >>>  ";
            const int rows = 9;
            int width = message.Length * 6;
            string path = $"{Folder}/LedText.asset";
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            bool created = texture == null;
            if (created) texture = new Texture2D(width, rows, TextureFormat.RGBA32, false, true) { name = "LedText", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Point };
            for (int x = 0; x < width; x++)
                for (int y = 0; y < rows; y++)
                {
                    string[] glyph = font[message[x / 6]].Split(' ');
                    int column = x % 6, line = rows - 2 - y; // рядок 0 — верх літери; згори й знизу по порожньому рядку
                    bool on = column < 5 && line >= 0 && line < 7 && glyph[line][column] == '1';
                    texture.SetPixel(x, y, on ? Color.white : Color.black);
                }
            texture.Apply(false, false);
            if (created) AssetDatabase.CreateAsset(texture, path); else EditorUtility.SetDirty(texture);
            return texture;
        }

        /// <summary>Текстура-маска: shape(x, y) від −1 до 1 повертає яскравість.</summary>
        private static Texture2D Paint(string name, int size, System.Func<float, float, float> shape)
        {
            string path = $"{Folder}/{name}.asset";
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            bool created = texture == null;
            if (created) texture = new Texture2D(size, size, TextureFormat.RGBA32, true, true) { name = name, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[size * size];
            for (int i = 0; i < pixels.Length; i++)
            {
                float value = Mathf.Clamp01(shape((i % size + 0.5f) / size * 2f - 1f, (i / size + 0.5f) / size * 2f - 1f));
                pixels[i] = new Color(value, value, value, 1f);
            }
            texture.SetPixels(pixels);
            texture.Apply(true);
            EnsureFolder(Folder);
            if (created) AssetDatabase.CreateAsset(texture, path);
            else EditorUtility.SetDirty(texture);
            return texture;
        }

        /// <summary>
        /// Чотири різні хмаринки 2×2. Кожна — гроно куль, злитих в одну форму: з висоти поверхні рахуємо світло,
        /// товщину й м'який обрис. Краї зсуває шум, тому вони живі, а не ідеально круглі.
        /// </summary>
        private static Texture2D Clouds()
        {
            const int cell = 256, size = cell * 2;
            string path = Folder + "/Clouds.asset";
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (texture != null) return texture; // малюється довго — досить одного разу

            texture = new Texture2D(size, size, TextureFormat.RGBA32, true, true) { name = "Clouds", wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[size * size];
            var random = new System.Random(5);
            for (int frame = 0; frame < 4; frame++)
            {
                var balls = new Vector3[11]; // x, y, радіус
                balls[0] = new Vector3(0f, 0f, 0.50f);
                for (int i = 1; i < balls.Length; i++)
                {
                    float angle = i * 36f + (float)random.NextDouble() * 26f, reach = 0.26f + (float)random.NextDouble() * 0.20f;
                    Vector2 d = Field.Direction(angle) * reach;
                    balls[i] = new Vector3(d.x, d.y, 0.22f + (float)random.NextDouble() * 0.16f);
                }

                var height = new float[cell * cell];
                float seed = frame * 13.7f + 3f;
                for (int i = 0; i < height.Length; i++)
                {
                    var p = new Vector2((i % cell + 0.5f) / cell * 2f - 1f, (i / cell + 0.5f) / cell * 2f - 1f);
                    p += new Vector2(Mathf.PerlinNoise(p.x * 3.2f + seed, p.y * 3.2f) - 0.5f, Mathf.PerlinNoise(p.x * 3.2f, p.y * 3.2f + seed + 9f) - 0.5f) * 0.16f;
                    float sum = 0f; // м'який максимум: кулі плавно зливаються
                    foreach (Vector3 ball in balls)
                    {
                        float inside = ball.z * ball.z - (p - (Vector2)ball).sqrMagnitude;
                        if (inside > 0f) sum += Mathf.Exp(9f * Mathf.Sqrt(inside)) - 1f;
                    }
                    height[i] = Mathf.Log(1f + sum) / 9f;
                }

                for (int y = 0; y < cell; y++)
                    for (int x = 0; x < cell; x++)
                    {
                        float h = height[y * cell + x];
                        float dx = height[y * cell + Mathf.Min(cell - 1, x + 2)] - height[y * cell + Mathf.Max(0, x - 2)];
                        float dy = height[Mathf.Min(cell - 1, y + 2) * cell + x] - height[Mathf.Max(0, y - 2) * cell + x];
                        Vector3 normal = new Vector3(-dx * cell / 8f, -dy * cell / 8f, 0.85f).normalized;
                        float light = Vector3.Dot(normal, new Vector3(-0.48f, 0.70f, 0.52f)) * 0.5f + 0.5f;
                        float u = x / (float)cell, v = y / (float)cell;
                        float noise = Mathf.PerlinNoise(u * 5f + seed, v * 5f + seed) * 0.65f + Mathf.PerlinNoise(u * 13f, v * 13f + seed) * 0.35f;
                        pixels[(frame / 2 * cell + y) * size + frame % 2 * cell + x] = new Color(
                            Mathf.SmoothStep(0f, 1f, (light - 0.22f) / 0.72f), Mathf.Clamp01(h / 0.56f), Mathf.Clamp01(noise), Mathf.SmoothStep(0f, 1f, (h - 0.05f) / 0.24f));
                    }
            }
            texture.SetPixels(pixels);
            texture.Apply(true);
            EnsureFolder(Folder);
            AssetDatabase.CreateAsset(texture, path);
            return texture;
        }

        /// <summary>
        /// Колір вершин множиться на колір частинки, тому в сітках для частинок він має бути білим.
        /// Саме colors32 (байти): дробові кольори система частинок читає неправильно.
        /// </summary>
        public static Mesh White(Mesh mesh)
        {
            var colors = new Color32[mesh.vertexCount];
            for (int i = 0; i < colors.Length; i++) colors[i] = new Color32(255, 255, 255, 255);
            mesh.colors32 = colors;
            return mesh;
        }

        /// <summary>Квадрат 1×1, що лежить на полі (площина XY), лицем до камери.</summary>
        public static Mesh FloorQuad()
        {
            var mesh = new Mesh { name = "FloorQuad" };
            mesh.vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(-0.5f, 0.5f), new Vector3(0.5f, 0.5f) };
            mesh.uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one };
            mesh.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back };
            mesh.triangles = new[] { 0, 2, 1, 1, 2, 3 };
            return White(mesh);
        }

        /// <summary>Циліндрична стінка радіусом 1 і висотою 1 (вгору — −Z), без дна й кришки.</summary>
        public static Mesh FenceMesh()
        {
            const int sides = 64;
            var vertices = new Vector3[(sides + 1) * 2];
            var uv = new Vector2[vertices.Length];
            var triangles = new int[sides * 6];
            for (int i = 0; i <= sides; i++)
            {
                Vector2 d = Field.Direction(i * 360f / sides);
                vertices[i * 2] = new Vector3(d.x, d.y, 0f);
                vertices[i * 2 + 1] = new Vector3(d.x, d.y, -1f);
                uv[i * 2] = new Vector2(i * 6f / sides % 1f == 0f && i > 0 ? 1f : i * 6f / sides % 1f, 0f);
                uv[i * 2 + 1] = new Vector2(uv[i * 2].x, 1f);
                if (i == sides) continue;
                int v = i * 2, t = i * 6;
                triangles[t] = v; triangles[t + 1] = v + 1; triangles[t + 2] = v + 2;
                triangles[t + 3] = v + 2; triangles[t + 4] = v + 1; triangles[t + 5] = v + 3;
            }
            var mesh = new Mesh { name = "Fence", vertices = vertices, uv = uv, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return White(mesh);
        }

        /// <summary>Промінь довжиною 1 уздовж Z: три схрещені смуги — видно з будь-якого боку.</summary>
        public static Mesh BeamMesh()
        {
            var vertices = new Vector3[12];
            var uv = new Vector2[12];
            var triangles = new int[18];
            for (int i = 0; i < 3; i++)
            {
                Vector3 side = Quaternion.Euler(0f, 0f, i * 60f) * Vector3.right * 0.5f;
                int v = i * 4, t = i * 6;
                for (int j = 0; j < 4; j++)
                {
                    vertices[v + j] = side * (j % 2 == 0 ? -1f : 1f) + Vector3.forward * (j / 2);
                    uv[v + j] = new Vector2(j / 2, j % 2);
                }
                triangles[t] = v; triangles[t + 1] = v + 2; triangles[t + 2] = v + 1;
                triangles[t + 3] = v + 1; triangles[t + 4] = v + 2; triangles[t + 5] = v + 3;
            }
            var mesh = new Mesh { name = "Beam", vertices = vertices, uv = uv, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return White(mesh);
        }
    }
}
