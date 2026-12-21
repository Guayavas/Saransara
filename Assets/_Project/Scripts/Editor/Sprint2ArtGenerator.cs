using System.IO;
using HablaConmigo.Characters;
using UnityEditor;
using UnityEngine;

namespace HablaConmigo.Editor
{
    public struct Sprint2ArtBundle
    {
        public Sprite starFilled;
        public Sprite starEmpty;
        public Sprite roundedCard;
        public Sprite iconTarjetas;
        public Sprite iconCaja;
        public Sprite iconAccion;
        public Sprite iconCuentos;
        public Sprite sky;
        public Sprite hillsFar;
        public Sprite hillsMid;
        public Sprite ground;
        public Sprite cloud;
        public Sprite tree;
        public Sprite bush;
        public Sprite blobShadow;
        public FaceExpressionSetSO expressionSet;
        public GameObject perritoPrefab;
        public GameObject ninoPrefab;
        public GameObject ninaPrefab;
    }

    public static class Sprint2ArtGenerator
    {
        private const string UiDir = "Assets/_Project/Art/UI";
        private const string ModulesUiDir = "Assets/_Project/Art/UI/Modules";
        private const string ExpressionsDir = "Assets/_Project/Art/UI/Expressions";
        private const string BgDir = "Assets/_Project/Art/Backgrounds25D";
        private const string CharMatDir = "Assets/_Project/Art/Materials/Characters";
        private const string CharPrefabDir = "Assets/_Project/Prefabs/Characters";
        private const string CharDataDir = "Assets/_Project/Data/Characters";

        private static readonly Color WhiteWarm = Hex("#FAF7F0");
        private static readonly Color TextDark = Hex("#2C3A47");
        private static readonly Color SoftCoral = Hex("#F28C7D");
        private static readonly Color RewardAmber = Hex("#F6B84C");

        public static void EnsureStarSprites(out Sprite filledStar, out Sprite emptyStar)
        {
            Sprint1SceneSetup.EnsureFolder(UiDir);
            filledStar = WriteAndLoadSprite(UiDir + "/Star_Filled.png", DrawStarTexture(128, true), 100f, Vector4.zero);
            emptyStar = WriteAndLoadSprite(UiDir + "/Star_Empty.png", DrawStarTexture(128, false), 100f, Vector4.zero);
        }

        public static Sprint2ArtBundle GenerateAllAssets()
        {
            Sprint1SceneSetup.EnsureFolder(UiDir);
            Sprint1SceneSetup.EnsureFolder(ModulesUiDir);
            Sprint1SceneSetup.EnsureFolder(ExpressionsDir);
            Sprint1SceneSetup.EnsureFolder(BgDir);
            Sprint1SceneSetup.EnsureFolder(CharMatDir);
            Sprint1SceneSetup.EnsureFolder(CharPrefabDir);
            Sprint1SceneSetup.EnsureFolder(CharDataDir);

            var bundle = new Sprint2ArtBundle();
            EnsureStarSprites(out bundle.starFilled, out bundle.starEmpty);
            bundle.roundedCard = WriteAndLoadSprite(UiDir + "/UI_RoundedCard.png", DrawRoundedRectTexture(64, 16), 100f, new Vector4(16f, 16f, 16f, 16f));

            bundle.iconTarjetas = WriteAndLoadSprite(ModulesUiDir + "/Icon_TarjetasVivas.png", DrawIconTarjetas(128), 100f, Vector4.zero);
            bundle.iconCaja = WriteAndLoadSprite(ModulesUiDir + "/Icon_CajaMagica.png", DrawIconCaja(128), 100f, Vector4.zero);
            bundle.iconAccion = WriteAndLoadSprite(ModulesUiDir + "/Icon_ArmaLaAccion.png", DrawIconAccion(128), 100f, Vector4.zero);
            bundle.iconCuentos = WriteAndLoadSprite(ModulesUiDir + "/Icon_Cuentos.png", DrawIconCuentos(128), 100f, Vector4.zero);

            bundle.sky = WriteAndLoadSprite(BgDir + "/Hub_Sky.png", DrawSkyTexture(512, 256), 32f, Vector4.zero);
            bundle.hillsFar = WriteAndLoadSprite(BgDir + "/Hub_HillsFar.png", DrawHillsTexture(512, 160, Hex("#BFDDC8"), Hex("#D6EBDC"), 0.50f, 0.20f, 1.1f), 32f, Vector4.zero);
            bundle.hillsMid = WriteAndLoadSprite(BgDir + "/Hub_HillsMid.png", DrawHillsTexture(512, 160, Hex("#99CFA8"), Hex("#B9DFC4"), 0.44f, 0.24f, 1.9f), 32f, Vector4.zero);
            bundle.ground = WriteAndLoadSprite(BgDir + "/Hub_Ground.png", DrawGroundTexture(512, 128), 32f, Vector4.zero);
            bundle.cloud = WriteAndLoadSprite(BgDir + "/Hub_Cloud.png", DrawCloudTexture(256, 128), 100f, Vector4.zero);
            bundle.tree = WriteAndLoadSprite(BgDir + "/Hub_Tree.png", DrawTreeTexture(256, 320), 100f, Vector4.zero);
            bundle.bush = WriteAndLoadSprite(BgDir + "/Hub_Bush.png", DrawBushTexture(256, 128), 100f, Vector4.zero);
            bundle.blobShadow = WriteAndLoadSprite(BgDir + "/Hub_BlobShadow.png", DrawBlobShadowTexture(128, 64), 100f, Vector4.zero);

            bundle.expressionSet = CreateExpressionSet();

            bundle.perritoPrefab = CreatePerritoPrefab();
            bundle.ninoPrefab = CreateNinoPrefab();
            bundle.ninaPrefab = CreateNinaPrefab();

            AssetDatabase.SaveAssets();
            return bundle;
        }

        private static FaceExpressionSetSO CreateExpressionSet()
        {
            var entries = new[]
            {
                new FaceExpressionEntry { expression = FaceExpression.Neutral, sprite = WriteAndLoadSprite(ExpressionsDir + "/Face_Neutral.png", DrawFaceTexture(256, FaceExpression.Neutral), 256f, Vector4.zero) },
                new FaceExpressionEntry { expression = FaceExpression.Feliz, sprite = WriteAndLoadSprite(ExpressionsDir + "/Face_Feliz.png", DrawFaceTexture(256, FaceExpression.Feliz), 256f, Vector4.zero) },
                new FaceExpressionEntry { expression = FaceExpression.Sorpresa, sprite = WriteAndLoadSprite(ExpressionsDir + "/Face_Sorpresa.png", DrawFaceTexture(256, FaceExpression.Sorpresa), 256f, Vector4.zero) },
                new FaceExpressionEntry { expression = FaceExpression.Pensando, sprite = WriteAndLoadSprite(ExpressionsDir + "/Face_Pensando.png", DrawFaceTexture(256, FaceExpression.Pensando), 256f, Vector4.zero) },
                new FaceExpressionEntry { expression = FaceExpression.Animo, sprite = WriteAndLoadSprite(ExpressionsDir + "/Face_Animo.png", DrawFaceTexture(256, FaceExpression.Animo), 256f, Vector4.zero) }
            };

            string path = CharDataDir + "/FaceExpressionSet.asset";
            var set = Sprint1SceneSetup.GetOrCreateAsset<FaceExpressionSetSO>(path);
            set.entries = entries;
            EditorUtility.SetDirty(set);
            return set;
        }

        private static GameObject CreatePerritoPrefab()
        {
            Material fur = GetOrCreateMatteMaterial("Mat_Perrito_Fur", Hex("#E8B87D"));
            Material ear = GetOrCreateMatteMaterial("Mat_Perrito_Ear", Hex("#C68B53"));
            Material belly = GetOrCreateMatteMaterial("Mat_Perrito_Belly", Hex("#F7EAD7"));
            Material nose = GetOrCreateMatteMaterial("Mat_Dark_Detail", TextDark);

            var root = new GameObject("Placeholder_Perrito");

            // Torso & belly
            AddPart(root.transform, "Body", PrimitiveType.Capsule, new Vector3(0f, 0.72f, 0f), new Vector3(0.92f, 0.58f, 0.76f), Vector3.zero, fur);
            AddPart(root.transform, "Belly", PrimitiveType.Sphere, new Vector3(0f, 0.68f, -0.32f), new Vector3(0.56f, 0.52f, 0.24f), Vector3.zero, belly);

            // Chibi head
            AddPart(root.transform, "Head", PrimitiveType.Sphere, new Vector3(0f, 1.56f, 0f), new Vector3(1.18f, 1.04f, 1.02f), Vector3.zero, fur);

            // Floppy friendly ears
            AddPart(root.transform, "Ear_L", PrimitiveType.Capsule, new Vector3(-0.56f, 1.44f, 0.04f), new Vector3(0.28f, 0.36f, 0.22f), new Vector3(0f, 0f, -14f), ear);
            AddPart(root.transform, "Ear_R", PrimitiveType.Capsule, new Vector3(0.56f, 1.44f, 0.04f), new Vector3(0.28f, 0.36f, 0.22f), new Vector3(0f, 0f, 14f), ear);

            // Small dark nose button centered between eyes and smile
            AddPart(root.transform, "NoseButton", PrimitiveType.Sphere, new Vector3(0f, 1.52f, -0.51f), new Vector3(0.12f, 0.085f, 0.09f), Vector3.zero, nose);

            // Arms, feet & stub tail
            AddPart(root.transform, "Arm_L", PrimitiveType.Capsule, new Vector3(-0.48f, 0.74f, 0f), new Vector3(0.25f, 0.26f, 0.25f), new Vector3(0f, 0f, -24f), fur);
            AddPart(root.transform, "Arm_R", PrimitiveType.Capsule, new Vector3(0.48f, 0.74f, 0f), new Vector3(0.25f, 0.26f, 0.25f), new Vector3(0f, 0f, 24f), fur);
            AddPart(root.transform, "Foot_L", PrimitiveType.Sphere, new Vector3(-0.24f, 0.16f, -0.06f), new Vector3(0.32f, 0.24f, 0.42f), Vector3.zero, ear);
            AddPart(root.transform, "Foot_R", PrimitiveType.Sphere, new Vector3(0.24f, 0.16f, -0.06f), new Vector3(0.32f, 0.24f, 0.42f), Vector3.zero, ear);
            AddPart(root.transform, "Tail", PrimitiveType.Capsule, new Vector3(0f, 0.56f, 0.44f), new Vector3(0.18f, 0.22f, 0.18f), new Vector3(38f, 0f, 0f), ear);

            AddFaceAnchor(root.transform, new Vector3(0f, 1.56f, -0.58f));
            return SaveAndDestroyPrefab(root, CharPrefabDir + "/Placeholder_Perrito.prefab");
        }

        private static GameObject CreateNinoPrefab()
        {
            Material skin = GetOrCreateMatteMaterial("Mat_Skin_Warm", Hex("#F0C6A0"));
            Material hair = GetOrCreateMatteMaterial("Mat_Nino_Hair", Hex("#594236"));
            Material shirt = GetOrCreateMatteMaterial("Mat_Nino_Shirt", Hex("#4A90E2"));
            Material pants = GetOrCreateMatteMaterial("Mat_Nino_Pants", Hex("#4E6B8A"));

            var root = new GameObject("Placeholder_Nino");

            AddPart(root.transform, "Shirt", PrimitiveType.Capsule, new Vector3(0f, 0.76f, 0f), new Vector3(0.84f, 0.54f, 0.66f), Vector3.zero, shirt);
            AddPart(root.transform, "Head", PrimitiveType.Sphere, new Vector3(0f, 1.56f, 0f), new Vector3(1.12f, 1.04f, 0.98f), Vector3.zero, skin);
            AddPart(root.transform, "HairCap", PrimitiveType.Sphere, new Vector3(0f, 1.72f, 0.08f), new Vector3(1.18f, 0.78f, 1.04f), Vector3.zero, hair);
            AddPart(root.transform, "HairTuft", PrimitiveType.Sphere, new Vector3(-0.18f, 2.04f, -0.18f), new Vector3(0.36f, 0.24f, 0.30f), new Vector3(0f, 0f, 18f), hair);

            AddPart(root.transform, "Arm_L", PrimitiveType.Capsule, new Vector3(-0.48f, 0.78f, 0f), new Vector3(0.24f, 0.28f, 0.24f), new Vector3(0f, 0f, -26f), shirt);
            AddPart(root.transform, "Arm_R", PrimitiveType.Capsule, new Vector3(0.48f, 0.78f, 0f), new Vector3(0.24f, 0.28f, 0.24f), new Vector3(0f, 0f, 26f), shirt);
            AddPart(root.transform, "Hand_L", PrimitiveType.Sphere, new Vector3(-0.62f, 0.52f, 0f), new Vector3(0.20f, 0.20f, 0.20f), Vector3.zero, skin);
            AddPart(root.transform, "Hand_R", PrimitiveType.Sphere, new Vector3(0.62f, 0.52f, 0f), new Vector3(0.20f, 0.20f, 0.20f), Vector3.zero, skin);

            AddPart(root.transform, "Leg_L", PrimitiveType.Capsule, new Vector3(-0.22f, 0.24f, 0f), new Vector3(0.28f, 0.24f, 0.28f), Vector3.zero, pants);
            AddPart(root.transform, "Leg_R", PrimitiveType.Capsule, new Vector3(0.22f, 0.24f, 0f), new Vector3(0.28f, 0.24f, 0.28f), Vector3.zero, pants);

            AddFaceAnchor(root.transform, new Vector3(0f, 1.54f, -0.56f));
            return SaveAndDestroyPrefab(root, CharPrefabDir + "/Placeholder_Nino.prefab");
        }

        private static GameObject CreateNinaPrefab()
        {
            Material skin = GetOrCreateMatteMaterial("Mat_Skin_Warm", Hex("#F0C6A0"));
            Material hair = GetOrCreateMatteMaterial("Mat_Nina_Hair", Hex("#6B4736"));
            Material dress = GetOrCreateMatteMaterial("Mat_Nina_Dress", SoftCoral);
            Material shoe = GetOrCreateMatteMaterial("Mat_Nina_Shoe", Hex("#5C6B78"));

            var root = new GameObject("Placeholder_Nina");

            // Dress body
            AddPart(root.transform, "DressTop", PrimitiveType.Capsule, new Vector3(0f, 0.78f, 0f), new Vector3(0.80f, 0.48f, 0.66f), Vector3.zero, dress);
            AddPart(root.transform, "DressSkirt", PrimitiveType.Sphere, new Vector3(0f, 0.48f, 0f), new Vector3(0.98f, 0.64f, 0.84f), Vector3.zero, dress);

            AddPart(root.transform, "Head", PrimitiveType.Sphere, new Vector3(0f, 1.56f, 0f), new Vector3(1.12f, 1.04f, 0.98f), Vector3.zero, skin);
            AddPart(root.transform, "HairCap", PrimitiveType.Sphere, new Vector3(0f, 1.72f, 0.08f), new Vector3(1.18f, 0.80f, 1.04f), Vector3.zero, hair);
            AddPart(root.transform, "HairBun_L", PrimitiveType.Sphere, new Vector3(-0.62f, 1.84f, 0.10f), new Vector3(0.36f, 0.36f, 0.34f), Vector3.zero, hair);
            AddPart(root.transform, "HairBun_R", PrimitiveType.Sphere, new Vector3(0.62f, 1.84f, 0.10f), new Vector3(0.36f, 0.36f, 0.34f), Vector3.zero, hair);

            AddPart(root.transform, "Arm_L", PrimitiveType.Capsule, new Vector3(-0.47f, 0.78f, 0f), new Vector3(0.22f, 0.27f, 0.22f), new Vector3(0f, 0f, -26f), dress);
            AddPart(root.transform, "Arm_R", PrimitiveType.Capsule, new Vector3(0.47f, 0.78f, 0f), new Vector3(0.22f, 0.27f, 0.22f), new Vector3(0f, 0f, 26f), dress);
            AddPart(root.transform, "Hand_L", PrimitiveType.Sphere, new Vector3(-0.60f, 0.53f, 0f), new Vector3(0.19f, 0.19f, 0.19f), Vector3.zero, skin);
            AddPart(root.transform, "Hand_R", PrimitiveType.Sphere, new Vector3(0.60f, 0.53f, 0f), new Vector3(0.19f, 0.19f, 0.19f), Vector3.zero, skin);

            AddPart(root.transform, "Shoe_L", PrimitiveType.Sphere, new Vector3(-0.22f, 0.14f, -0.04f), new Vector3(0.28f, 0.22f, 0.34f), Vector3.zero, shoe);
            AddPart(root.transform, "Shoe_R", PrimitiveType.Sphere, new Vector3(0.22f, 0.14f, -0.04f), new Vector3(0.28f, 0.22f, 0.34f), Vector3.zero, shoe);

            AddFaceAnchor(root.transform, new Vector3(0f, 1.54f, -0.56f));
            return SaveAndDestroyPrefab(root, CharPrefabDir + "/Placeholder_Nina.prefab");
        }

        private static void AddFaceAnchor(Transform parent, Vector3 localPos)
        {
            var anchor = new GameObject("FaceAnchor");
            anchor.transform.SetParent(parent, false);
            anchor.transform.localPosition = localPos;
            anchor.transform.localRotation = Quaternion.identity;
        }

        private static void AddPart(Transform parent, string name, PrimitiveType type, Vector3 pos, Vector3 scale, Vector3 euler, Material mat)
        {
            GameObject part = GameObject.CreatePrimitive(type);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = pos;
            part.transform.localRotation = Quaternion.Euler(euler);
            part.transform.localScale = scale;

            Collider col = part.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);

            var renderer = part.GetComponent<MeshRenderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = mat;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
        }

        private static GameObject SaveAndDestroyPrefab(GameObject root, string prefabPath)
        {
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return saved;
        }

        private static Material GetOrCreateMatteMaterial(string name, Color color)
        {
            string path = CharMatDir + "/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("Universal Render Pipeline/Lit")
                ?? Shader.Find("Standard")
                ?? Shader.Find("Mobile/Diffuse");

            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (shader != null && mat.shader != shader)
            {
                mat.shader = shader;
            }

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.1f);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.1f);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Sprite WriteAndLoadSprite(string assetPath, Texture2D tex, float pixelsPerUnit, Vector4 border)
        {
            byte[] png = tex.EncodeToPNG();
            Object.DestroyImmediate(tex);

            string fullPath = Path.Combine(Directory.GetCurrentDirectory(), assetPath);
            File.WriteAllBytes(fullPath, png);

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = pixelsPerUnit;
                importer.spriteBorder = border;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        private static Texture2D CreateBlank(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var pixels = new Color[w * h];
            tex.SetPixels(pixels);
            return tex;
        }

        private static Texture2D DrawStarTexture(int size, bool filled)
        {
            var tex = CreateBlank(size, size);
            Vector2 center = new Vector2(size * 0.5f, size * 0.48f);
            float outerR = size * 0.42f;
            float innerR = size * 0.19f;

            Vector2[] verts = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float angle = Mathf.PI * 0.5f + i * Mathf.PI / 5f;
                float r = (i % 2 == 0) ? outerR : innerR;
                verts[i] = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * r;
            }

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    bool inside = IsPointInPolygon(p, verts);
                    float edgeDist = DistanceToPolygonEdges(p, verts);

                    if (filled)
                    {
                        float alpha = inside ? 1f : Mathf.Clamp01(1f - edgeDist / 1.8f);
                        if (alpha > 0.01f)
                        {
                            tex.SetPixel(x, y, new Color(WhiteWarm.r, WhiteWarm.g, WhiteWarm.b, alpha));
                        }
                    }
                    else
                    {
                        float stroke = Mathf.Clamp01(1f - Mathf.Max(0f, edgeDist - 4.2f) / 1.8f);
                        float fillAlpha = inside ? 0.28f : 0f;
                        float alpha = Mathf.Max(stroke, fillAlpha);
                        if (alpha > 0.01f)
                        {
                            tex.SetPixel(x, y, new Color(WhiteWarm.r, WhiteWarm.g, WhiteWarm.b, alpha));
                        }
                    }
                }
            }

            tex.Apply();
            return tex;
        }

        private static Texture2D DrawRoundedRectTexture(int size, float radius)
        {
            var tex = CreateBlank(size, size);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    Vector2 half = new Vector2(size * 0.5f - radius, size * 0.5f - radius);
                    Vector2 d = new Vector2(Mathf.Abs(p.x - size * 0.5f) - half.x, Mathf.Abs(p.y - size * 0.5f) - half.y);
                    float dist = Vector2.Distance(Vector2.Max(d, Vector2.zero), Vector2.zero) + Mathf.Min(Mathf.Max(d.x, d.y), 0f) - radius;
                    float alpha = Mathf.Clamp01(0.5f - dist);
                    if (alpha > 0.01f)
                    {
                        tex.SetPixel(x, y, new Color(WhiteWarm.r, WhiteWarm.g, WhiteWarm.b, alpha));
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D DrawIconTarjetas(int s)
        {
            var tex = CreateBlank(s, s);
            FillRoundedRect(tex, 18, 28, 70, 76, 10, new Color(WhiteWarm.r, WhiteWarm.g, WhiteWarm.b, 0.55f));
            FillRoundedRect(tex, 38, 18, 72, 82, 10, WhiteWarm);
            FillRoundedRect(tex, 50, 56, 48, 32, 6, new Color(TextDark.r, TextDark.g, TextDark.b, 0.25f));
            FillRoundedRect(tex, 50, 38, 48, 9, 4, new Color(TextDark.r, TextDark.g, TextDark.b, 0.45f));
            FillRoundedRect(tex, 58, 26, 32, 7, 3, new Color(TextDark.r, TextDark.g, TextDark.b, 0.30f));
            tex.Apply();
            return tex;
        }

        private static Texture2D DrawIconCaja(int s)
        {
            var tex = CreateBlank(s, s);
            FillRoundedRect(tex, 22, 18, 84, 58, 10, WhiteWarm);
            FillRoundedRect(tex, 14, 72, 100, 22, 8, WhiteWarm);
            FillRoundedRect(tex, 57, 18, 14, 76, 4, new Color(TextDark.r, TextDark.g, TextDark.b, 0.25f));
            FillCircle(tex, new Vector2(52, 100), 11, WhiteWarm);
            FillCircle(tex, new Vector2(76, 100), 11, WhiteWarm);
            tex.Apply();
            return tex;
        }

        private static Texture2D DrawIconAccion(int s)
        {
            var tex = CreateBlank(s, s);
            FillRoundedRect(tex, 12, 42, 34, 48, 8, WhiteWarm);
            FillRoundedRect(tex, 49, 42, 34, 48, 8, new Color(WhiteWarm.r, WhiteWarm.g, WhiteWarm.b, 0.85f));
            FillRoundedRect(tex, 86, 42, 30, 48, 8, WhiteWarm);
            FillCircle(tex, new Vector2(46, 66), 7, WhiteWarm);
            FillCircle(tex, new Vector2(83, 66), 7, new Color(WhiteWarm.r, WhiteWarm.g, WhiteWarm.b, 0.85f));
            tex.Apply();
            return tex;
        }

        private static Texture2D DrawIconCuentos(int s)
        {
            var tex = CreateBlank(s, s);
            FillRoundedRect(tex, 16, 26, 46, 76, 8, WhiteWarm);
            FillRoundedRect(tex, 66, 26, 46, 76, 8, WhiteWarm);
            FillRoundedRect(tex, 58, 24, 12, 78, 4, new Color(TextDark.r, TextDark.g, TextDark.b, 0.25f));
            FillRoundedRect(tex, 26, 78, 26, 7, 3, new Color(TextDark.r, TextDark.g, TextDark.b, 0.30f));
            FillRoundedRect(tex, 26, 62, 26, 7, 3, new Color(TextDark.r, TextDark.g, TextDark.b, 0.30f));
            FillRoundedRect(tex, 76, 78, 26, 7, 3, new Color(TextDark.r, TextDark.g, TextDark.b, 0.30f));
            FillRoundedRect(tex, 76, 62, 26, 7, 3, new Color(TextDark.r, TextDark.g, TextDark.b, 0.30f));
            tex.Apply();
            return tex;
        }

        private static Texture2D DrawFaceTexture(int s, FaceExpression expression)
        {
            var tex = CreateBlank(s, s);
            Vector2 leftEye = new Vector2(s * 0.32f, s * 0.58f);
            Vector2 rightEye = new Vector2(s * 0.68f, s * 0.58f);
            Vector2 leftCheek = new Vector2(s * 0.20f, s * 0.43f);
            Vector2 rightCheek = new Vector2(s * 0.80f, s * 0.43f);

            // Soft rosy cheeks on every friendly expression
            Color cheekColor = new Color(SoftCoral.r, SoftCoral.g, SoftCoral.b, 0.48f);
            FillEllipse(tex, leftCheek, 22f, 13f, cheekColor);
            FillEllipse(tex, rightCheek, 22f, 13f, cheekColor);

            switch (expression)
            {
                case FaceExpression.Feliz:
                    DrawArc(tex, leftEye - new Vector2(0f, 8f), 20f, 18f, 20f, 160f, 7f, TextDark);
                    DrawArc(tex, rightEye - new Vector2(0f, 8f), 20f, 18f, 20f, 160f, 7f, TextDark);
                    FillHalfMouth(tex, new Vector2(s * 0.5f, s * 0.36f), 42f, 28f, TextDark, SoftCoral);
                    break;

                case FaceExpression.Sorpresa:
                    FillCircle(tex, leftEye, 22f, TextDark);
                    FillCircle(tex, rightEye, 22f, TextDark);
                    FillCircle(tex, leftEye + new Vector2(-7f, 7f), 7f, WhiteWarm);
                    FillCircle(tex, rightEye + new Vector2(-7f, 7f), 7f, WhiteWarm);
                    DrawArc(tex, leftEye + new Vector2(0f, 22f), 22f, 12f, 35f, 145f, 5f, TextDark);
                    DrawArc(tex, rightEye + new Vector2(0f, 22f), 22f, 12f, 35f, 145f, 5f, TextDark);
                    FillEllipse(tex, new Vector2(s * 0.5f, s * 0.30f), 16f, 20f, TextDark);
                    FillEllipse(tex, new Vector2(s * 0.5f, s * 0.28f), 10f, 13f, SoftCoral);
                    break;

                case FaceExpression.Pensando:
                    FillCircle(tex, leftEye + new Vector2(6f, 5f), 17f, TextDark);
                    FillCircle(tex, rightEye + new Vector2(6f, 5f), 17f, TextDark);
                    FillCircle(tex, leftEye + new Vector2(2f, 11f), 6f, WhiteWarm);
                    FillCircle(tex, rightEye + new Vector2(2f, 11f), 6f, WhiteWarm);
                    DrawArc(tex, leftEye + new Vector2(0f, 20f), 20f, 7f, 18f, 150f, 5f, TextDark);
                    DrawArc(tex, rightEye + new Vector2(0f, 26f), 20f, 10f, 28f, 155f, 5f, TextDark);
                    DrawArc(tex, new Vector2(s * 0.52f, s * 0.30f), 18f, 6f, 195f, 345f, 6f, TextDark);
                    FillCircle(tex, new Vector2(s * 0.80f, s * 0.78f), 7f, RewardAmber);
                    break;

                case FaceExpression.Animo:
                    FillCircle(tex, leftEye, 19f, TextDark);
                    FillCircle(tex, rightEye, 19f, TextDark);
                    FillCircle(tex, leftEye + new Vector2(-6f, 7f), 6.5f, WhiteWarm);
                    FillCircle(tex, rightEye + new Vector2(-6f, 7f), 6.5f, WhiteWarm);
                    FillCircle(tex, leftEye + new Vector2(7f, -6f), 3.5f, WhiteWarm);
                    FillCircle(tex, rightEye + new Vector2(7f, -6f), 3.5f, WhiteWarm);
                    DrawArc(tex, leftEye + new Vector2(0f, 21f), 22f, 10f, 25f, 155f, 6f, TextDark);
                    DrawArc(tex, rightEye + new Vector2(0f, 21f), 22f, 10f, 25f, 155f, 6f, TextDark);
                    FillHalfMouth(tex, new Vector2(s * 0.5f, s * 0.35f), 38f, 24f, TextDark, SoftCoral);
                    break;

                default: // Neutral
                    FillCircle(tex, leftEye, 18f, TextDark);
                    FillCircle(tex, rightEye, 18f, TextDark);
                    FillCircle(tex, leftEye + new Vector2(-6f, 6f), 6f, WhiteWarm);
                    FillCircle(tex, rightEye + new Vector2(-6f, 6f), 6f, WhiteWarm);
                    DrawArc(tex, new Vector2(s * 0.5f, s * 0.37f), 26f, 14f, 200f, 340f, 6.5f, TextDark);
                    break;
            }

            tex.Apply();
            return tex;
        }

        private static Texture2D DrawSkyTexture(int w, int h)
        {
            var tex = CreateBlank(w, h);
            Color top = Hex("#CFE9F7");
            Color bottom = Hex("#F7F4EC");
            Color sun = Hex("#FBE6B5");
            Vector2 sunPos = new Vector2(w * 0.78f, h * 0.76f);

            for (int y = 0; y < h; y++)
            {
                Color row = Color.Lerp(bottom, top, (float)y / (h - 1));
                for (int x = 0; x < w; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), sunPos);
                    float sunAlpha = Mathf.Clamp01(1f - (d - 34f) / 4f);
                    float haloAlpha = Mathf.Clamp01(1f - d / 88f) * 0.25f;
                    Color c = Color.Lerp(row, sun, Mathf.Max(sunAlpha, haloAlpha));
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D DrawHillsTexture(int w, int h, Color fill, Color highlight, float baseFrac, float ampFrac, float phase)
        {
            var tex = CreateBlank(w, h);
            for (int x = 0; x < w; x++)
            {
                float u = (float)x / w;
                float hillY = h * (baseFrac + ampFrac * Mathf.Sin(u * Mathf.PI * 2f + phase) + ampFrac * 0.35f * Mathf.Sin(u * Mathf.PI * 4f + phase * 0.5f));
                for (int y = 0; y < h; y++)
                {
                    if (y > hillY) continue;
                    Color c = (hillY - y < 5f) ? highlight : fill;
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D DrawGroundTexture(int w, int h)
        {
            var tex = CreateBlank(w, h);
            Color grass = Hex("#7EC28E");
            Color grassTop = Hex("#9ED6AA");
            Color path = Hex("#E9DFC8");
            for (int y = 0; y < h; y++)
            {
                Color c = y > h * 0.72f ? grassTop : (y > h * 0.54f ? grass : path);
                for (int x = 0; x < w; x++)
                {
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D DrawCloudTexture(int w, int h)
        {
            var tex = CreateBlank(w, h);
            Color shadow = Hex("#E6ECEF");
            FillRoundedRect(tex, 38, 22, 180, 44, 22, shadow);
            FillCircle(tex, new Vector2(82, 62), 34, shadow);
            FillCircle(tex, new Vector2(128, 76), 42, shadow);
            FillCircle(tex, new Vector2(174, 58), 32, shadow);

            FillRoundedRect(tex, 38, 28, 180, 42, 20, WhiteWarm);
            FillCircle(tex, new Vector2(82, 68), 32, WhiteWarm);
            FillCircle(tex, new Vector2(128, 82), 40, WhiteWarm);
            FillCircle(tex, new Vector2(174, 64), 30, WhiteWarm);
            tex.Apply();
            return tex;
        }

        private static Texture2D DrawTreeTexture(int w, int h)
        {
            var tex = CreateBlank(w, h);
            Color trunk = Hex("#B5835A");
            Color canopyBack = Hex("#5CC489");
            Color canopyFront = Hex("#7FD0A0");
            FillRoundedRect(tex, 110, 12, 36, 130, 8, trunk);
            FillCircle(tex, new Vector2(128, 198), 72, canopyBack);
            FillCircle(tex, new Vector2(92, 174), 48, canopyBack);
            FillCircle(tex, new Vector2(166, 176), 48, canopyBack);
            FillCircle(tex, new Vector2(118, 212), 44, canopyFront);
            FillCircle(tex, new Vector2(150, 196), 34, canopyFront);
            tex.Apply();
            return tex;
        }

        private static Texture2D DrawBushTexture(int w, int h)
        {
            var tex = CreateBlank(w, h);
            Color dark = Hex("#6BB884");
            Color light = Hex("#87CF9C");
            FillCircle(tex, new Vector2(76, 44), 38, dark);
            FillCircle(tex, new Vector2(128, 56), 48, dark);
            FillCircle(tex, new Vector2(180, 44), 36, dark);
            FillRoundedRect(tex, 42, 10, 172, 38, 16, dark);
            FillCircle(tex, new Vector2(114, 64), 30, light);
            FillCircle(tex, new Vector2(158, 52), 22, light);

            // Tiny warm amber paper flowers
            FillCircle(tex, new Vector2(84, 52), 7, RewardAmber);
            FillCircle(tex, new Vector2(138, 72), 7, SoftCoral);
            FillCircle(tex, new Vector2(174, 48), 6, RewardAmber);
            tex.Apply();
            return tex;
        }

        private static Texture2D DrawBlobShadowTexture(int w, int h)
        {
            var tex = CreateBlank(w, h);
            Vector2 center = new Vector2(w * 0.5f, h * 0.5f);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = (x + 0.5f - center.x) / (w * 0.45f);
                    float dy = (y + 0.5f - center.y) / (h * 0.42f);
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(1f - dist) * 0.28f;
                    if (alpha > 0.005f)
                    {
                        tex.SetPixel(x, y, new Color(TextDark.r, TextDark.g, TextDark.b, alpha));
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        private static void FillRoundedRect(Texture2D tex, float x0, float y0, float width, float height, float r, Color color)
        {
            int minX = Mathf.Max(0, Mathf.FloorToInt(x0 - 2));
            int maxX = Mathf.Min(tex.width - 1, Mathf.CeilToInt(x0 + width + 2));
            int minY = Mathf.Max(0, Mathf.FloorToInt(y0 - 2));
            int maxY = Mathf.Min(tex.height - 1, Mathf.CeilToInt(y0 + height + 2));

            Vector2 center = new Vector2(x0 + width * 0.5f, y0 + height * 0.5f);
            Vector2 half = new Vector2(Mathf.Max(0f, width * 0.5f - r), Mathf.Max(0f, height * 0.5f - r));

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    Vector2 d = new Vector2(Mathf.Abs(x + 0.5f - center.x) - half.x, Mathf.Abs(y + 0.5f - center.y) - half.y);
                    float dist = Vector2.Distance(Vector2.Max(d, Vector2.zero), Vector2.zero) + Mathf.Min(Mathf.Max(d.x, d.y), 0f) - r;
                    float a = Mathf.Clamp01(0.5f - dist);
                    if (a > 0.01f) BlendPixel(tex, x, y, new Color(color.r, color.g, color.b, color.a * a));
                }
            }
        }

        private static void FillCircle(Texture2D tex, Vector2 center, float radius, Color color)
        {
            FillEllipse(tex, center, radius, radius, color);
        }

        private static void FillEllipse(Texture2D tex, Vector2 center, float rx, float ry, Color color)
        {
            int minX = Mathf.Max(0, Mathf.FloorToInt(center.x - rx - 2));
            int maxX = Mathf.Min(tex.width - 1, Mathf.CeilToInt(center.x + rx + 2));
            int minY = Mathf.Max(0, Mathf.FloorToInt(center.y - ry - 2));
            int maxY = Mathf.Min(tex.height - 1, Mathf.CeilToInt(center.y + ry + 2));
            float approxRadius = Mathf.Min(rx, ry);

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    float dx = (x + 0.5f - center.x) / rx;
                    float dy = (y + 0.5f - center.y) / ry;
                    float dist = (Mathf.Sqrt(dx * dx + dy * dy) - 1f) * approxRadius;
                    float a = Mathf.Clamp01(0.5f - dist);
                    if (a > 0.01f) BlendPixel(tex, x, y, new Color(color.r, color.g, color.b, color.a * a));
                }
            }
        }

        private static void FillHalfMouth(Texture2D tex, Vector2 center, float rx, float ry, Color mouthColor, Color tongueColor)
        {
            FillHalfEllipse(tex, center, rx, ry, mouthColor);
            FillHalfEllipse(tex, center - new Vector2(0f, ry * 0.25f), rx * 0.62f, ry * 0.52f, tongueColor);
        }

        private static void FillHalfEllipse(Texture2D tex, Vector2 center, float rx, float ry, Color color)
        {
            int minX = Mathf.Max(0, Mathf.FloorToInt(center.x - rx - 2));
            int maxX = Mathf.Min(tex.width - 1, Mathf.CeilToInt(center.x + rx + 2));
            int minY = Mathf.Max(0, Mathf.FloorToInt(center.y - ry - 2));
            int maxY = Mathf.Min(tex.height - 1, Mathf.CeilToInt(center.y + 2));

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    if (y + 0.5f > center.y) continue;
                    float dx = (x + 0.5f - center.x) / rx;
                    float dy = (y + 0.5f - center.y) / ry;
                    float dist = (Mathf.Sqrt(dx * dx + dy * dy) - 1f) * Mathf.Min(rx, ry);
                    float a = Mathf.Clamp01(0.5f - dist);
                    if (a > 0.01f) BlendPixel(tex, x, y, new Color(color.r, color.g, color.b, color.a * a));
                }
            }
        }

        private static void DrawArc(Texture2D tex, Vector2 center, float rx, float ry, float startDeg, float endDeg, float thickness, Color color)
        {
            int steps = 64;
            for (int i = 0; i <= steps; i++)
            {
                float angle = Mathf.Lerp(startDeg, endDeg, (float)i / steps) * Mathf.Deg2Rad;
                Vector2 pt = center + new Vector2(Mathf.Cos(angle) * rx, Mathf.Sin(angle) * ry);
                FillCircle(tex, pt, thickness * 0.5f, color);
            }
        }

        private static void BlendPixel(Texture2D tex, int x, int y, Color src)
        {
            Color dst = tex.GetPixel(x, y);
            float outA = src.a + dst.a * (1f - src.a);
            if (outA < 0.001f) return;
            Color outRgb = (src * src.a + dst * dst.a * (1f - src.a)) / outA;
            tex.SetPixel(x, y, new Color(outRgb.r, outRgb.g, outRgb.b, outA));
        }

        private static bool IsPointInPolygon(Vector2 p, Vector2[] verts)
        {
            bool inside = false;
            for (int i = 0, j = verts.Length - 1; i < verts.Length; j = i++)
            {
                bool intersect = ((verts[i].y > p.y) != (verts[j].y > p.y))
                    && (p.x < (verts[j].x - verts[i].x) * (p.y - verts[i].y) / (verts[j].y - verts[i].y) + verts[i].x);
                if (intersect) inside = !inside;
            }
            return inside;
        }

        private static float DistanceToPolygonEdges(Vector2 p, Vector2[] verts)
        {
            float minDist = float.MaxValue;
            for (int i = 0, j = verts.Length - 1; i < verts.Length; j = i++)
            {
                Vector2 a = verts[j];
                Vector2 b = verts[i];
                Vector2 ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude));
                float d = Vector2.Distance(p, a + ab * t);
                if (d < minDist) minDist = d;
            }
            return minDist;
        }

        private static Color Hex(string hex) => Sprint1SceneSetup.Hex(hex);
    }
}
