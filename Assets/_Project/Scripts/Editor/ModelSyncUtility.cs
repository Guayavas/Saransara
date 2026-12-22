using System;
using System.Collections.Generic;
using System.IO;
using HablaConmigo.Characters;
using HablaConmigo.Core;
using HablaConmigo.Data;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HablaConmigo.Editor
{
    public static class ModelSyncUtility
    {
        private const string ModelsCharactersDir = "Assets/_Project/Art/Models/Characters";
        private const string ModelsPropsDir = "Assets/_Project/Art/Models/Props";
        private const string PrefabsCharactersDir = "Assets/_Project/Prefabs/Characters";
        private const string PrefabsPropsDir = "Assets/_Project/Prefabs/Props";
        private const string CharactersDataDir = "Assets/_Project/Data/Characters";
        private const string SharedExpressionSetPath = CharactersDataDir + "/FaceExpressionSet.asset";
        private const string PerritoExpressionSetPath = CharactersDataDir + "/FaceExpressionSet_Perrito.asset";
        private const string PerritoExpressionsDir = "Assets/_Project/Art/UI/Expressions/Perrito";
        private const string KidHubScenePath = "Assets/_Project/Scenes/02_KidHub.unity";

        // Calibrated for perrito.glb (snout + 3D nose protrude in -Z; eyes sit on head cranium).
        private static readonly Vector3 PerritoFaceLocalOffset = new Vector3(0f, 0.51f, -0.495f);
        private const float PerritoFaceScale = 0.86f;
        private static readonly Vector3 PerritoMouthLocalOffset = new Vector3(0f, -0.045f, -0.215f);
        private const float PerritoMouthScale = 0.42f;

        private static readonly Color EyeDark = Sprint1SceneSetup.Hex("#3B261C");
        private static readonly Color BrowWarm = Sprint1SceneSetup.Hex("#9E6A3A");
        private static readonly Color HighlightCream = Sprint1SceneSetup.Hex("#FAF7F0");
        private static readonly Color SoftCoral = Sprint1SceneSetup.Hex("#F28C7D");
        private static readonly Color RewardAmber = Sprint1SceneSetup.Hex("#F6B84C");

        private readonly struct CastSpec
        {
            public readonly string id;
            public readonly string fileStem;
            public readonly string assetPath;
            public readonly string prefabPath;

            public CastSpec(string id, string fileStem)
            {
                this.id = id;
                this.fileStem = fileStem;
                assetPath = $"{CharactersDataDir}/Character_{fileStem}.asset";
                prefabPath = $"{PrefabsCharactersDir}/{fileStem}.prefab";
            }
        }

        private static readonly CastSpec[] Cast =
        {
            new CastSpec("perrito", "Perrito"),
            new CastSpec("nino", "Nino"),
            new CastSpec("nina", "Nina")
        };

        [MenuItem("HablaConmigo/Sprint 2/Sincronizar Personajes (Elenco)")]
        public static void SyncCastCharacters()
        {
            Sprint1SceneSetup.EnsureFolder(ModelsCharactersDir);
            Sprint1SceneSetup.EnsureFolder(PrefabsCharactersDir);
            Sprint1SceneSetup.EnsureFolder(CharactersDataDir);

            var synced = new List<string>();
            var fallback = new List<string>();
            var skipped = new List<string>();
            CharacterDefinitionSO perritoDef = null;
            FaceExpressionSetSO perritoSet = null;

            foreach (CastSpec member in Cast)
            {
                CharacterDefinitionSO def = AssetDatabase.LoadAssetAtPath<CharacterDefinitionSO>(member.assetPath);
                if (def == null)
                {
                    skipped.Add($"{member.fileStem} (falta {member.assetPath})");
                    continue;
                }

                if (member.id == "perrito")
                {
                    perritoDef = def;
                }

                string glbPath = FindGlbById(ModelsCharactersDir, member.id);
                if (string.IsNullOrEmpty(glbPath))
                {
                    // Preserve placeholder intact as fallback when the .glb is not yet created.
                    def.useRealModel = false;
                    EditorUtility.SetDirty(def);
                    fallback.Add(member.fileStem);
                    continue;
                }

                AssetDatabase.ImportAsset(glbPath, ImportAssetOptions.ForceUpdate);
                GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(glbPath);
                if (modelAsset == null)
                {
                    skipped.Add($"{member.fileStem} ({glbPath} aún no importado por glTFast)");
                    continue;
                }

                bool hasSnout = CharacterPresenter.FindChildRecursiveIgnoreCase(modelAsset.transform, "snout") != null
                    || member.id == "perrito";

                Vector3 faceOffset;
                float faceScale;
                Vector3 mouthOffset = PerritoMouthLocalOffset;
                float mouthScale = PerritoMouthScale;
                FaceExpressionSetSO realSet = null;

                if (hasSnout)
                {
                    faceOffset = PerritoFaceLocalOffset;
                    faceScale = PerritoFaceScale;
                    if (member.id == "perrito")
                    {
                        perritoSet = CreateOrUpdatePerritoExpressionSet();
                        realSet = perritoSet;
                    }
                }
                else
                {
                    Transform head = CharacterPresenter.FindChildRecursiveIgnoreCase(modelAsset.transform, "head");
                    faceOffset = head != null ? EstimateFaceOffsetFromHeadBounds(head) : def.faceLocalOffset;
                    faceScale = def.faceScale;
                }

                GameObject prefabAsset = BuildOrUpdatePrefabFromGlb(
                    modelAsset,
                    member.prefabPath,
                    true,
                    hasSnout,
                    faceOffset,
                    mouthOffset);

                // Keep def.modelPrefab (placeholder) untouched for instant rollback.
                def.realModelPrefab = prefabAsset;
                def.useRealModel = true;
                def.realModelLocalOffset = Vector3.zero;
                def.realModelLocalRotation = Vector3.zero;
                def.realModelLocalScale = Vector3.one;
                def.realFaceLocalOffset = faceOffset;
                def.realFaceScale = faceScale;
                def.realExpressionSet = realSet;
                def.realMouthLocalOffset = mouthOffset;
                def.realMouthScale = mouthScale;
                EditorUtility.SetDirty(def);

                synced.Add($"{member.fileStem} ({(hasSnout ? "2 planos: head + snout" : "1 plano: head")}, 7 animaciones)");
            }

            AssetDatabase.SaveAssets();

            UpdateKidHubPreview(perritoDef);
            RunCastSelfCheck(perritoSet);

            string summary =
                $"Sincronizados ({synced.Count}): {(synced.Count > 0 ? string.Join(", ", synced) : "ninguno")}\n" +
                $"Con placeholder de respaldo ({fallback.Count}): {(fallback.Count > 0 ? string.Join(", ", fallback) : "ninguno")}" +
                (skipped.Count > 0 ? $"\nOmitidos ({skipped.Count}): {string.Join(", ", skipped)}" : string.Empty);

            Debug.Log("[HablaConmigo] Sincronizar Personajes (Elenco):\n" + summary);
            EditorUtility.DisplayDialog("Sincronizar Personajes (Elenco)", summary, "Listo");
        }

        [MenuItem("HablaConmigo/Modelos/Convertir .glb Seleccionado a Prefab")]
        public static void ConvertSelectedGlbToPrefab()
        {
            string glbPath = GetSelectedGlbPath();
            if (string.IsNullOrEmpty(glbPath))
            {
                EditorUtility.DisplayDialog("Convertir .glb a Prefab", "Selecciona un archivo .glb en la ventana Project.", "Entendido");
                return;
            }

            AssetDatabase.ImportAsset(glbPath, ImportAssetOptions.ForceUpdate);
            GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(glbPath);
            if (modelAsset == null)
            {
                EditorUtility.DisplayDialog(
                    "Convertir .glb a Prefab",
                    $"Unity aún no importa '{glbPath}' como GameObject.\nRevisa que glTFast esté activo en Package Manager.",
                    "Entendido");
                return;
            }

            bool isCharacter = glbPath.Replace('\\', '/').StartsWith(ModelsCharactersDir + "/", StringComparison.OrdinalIgnoreCase);
            string targetDir = isCharacter ? PrefabsCharactersDir : PrefabsPropsDir;
            Sprint1SceneSetup.EnsureFolder(targetDir);

            string fileName = Path.GetFileNameWithoutExtension(glbPath);
            string prefabPath = $"{targetDir}/{fileName}.prefab";

            bool hasSnout = isCharacter && CharacterPresenter.FindChildRecursiveIgnoreCase(modelAsset.transform, "snout") != null;
            Transform head = isCharacter ? CharacterPresenter.FindChildRecursiveIgnoreCase(modelAsset.transform, "head") : null;
            Vector3 faceOffset = hasSnout
                ? PerritoFaceLocalOffset
                : (head != null ? EstimateFaceOffsetFromHeadBounds(head) : new Vector3(0f, 0.44f, -0.49f));

            GameObject prefab = BuildOrUpdatePrefabFromGlb(
                modelAsset,
                prefabPath,
                isCharacter,
                hasSnout,
                faceOffset,
                PerritoMouthLocalOffset);

            AssetDatabase.SaveAssets();
            EditorGUIUtility.PingObject(prefab);
            Debug.Log($"[HablaConmigo] Prefab generado/actualizado: {prefabPath}");
            EditorUtility.DisplayDialog("Convertir .glb a Prefab", $"Listo:\n{prefabPath}", "OK");
        }

        [MenuItem("HablaConmigo/Modelos/Convertir .glb Seleccionado a Prefab", true)]
        private static bool ValidateConvertSelectedGlbToPrefab()
        {
            return !string.IsNullOrEmpty(GetSelectedGlbPath());
        }

        private static string GetSelectedGlbPath()
        {
            if (Selection.activeObject == null) return null;
            string path = AssetDatabase.GetAssetPath(Selection.activeObject);
            if (string.IsNullOrEmpty(path)) return null;
            return path.EndsWith(".glb", StringComparison.OrdinalIgnoreCase) ? path : null;
        }

        private static GameObject BuildOrUpdatePrefabFromGlb(
            GameObject modelAsset,
            string prefabPath,
            bool addFaceAnchors,
            bool addMouthAnchor,
            Vector3 faceOffset,
            Vector3 mouthOffset)
        {
            GameObject instance = PrefabUtility.InstantiatePrefab(modelAsset) as GameObject;
            if (instance == null)
            {
                throw new InvalidOperationException($"No se pudo instanciar el modelo '{modelAsset.name}'.");
            }

            try
            {
                instance.name = Path.GetFileNameWithoutExtension(prefabPath);

                if (addFaceAnchors)
                {
                    Transform head = CharacterPresenter.FindChildRecursiveIgnoreCase(instance.transform, "head");
                    if (head != null)
                    {
                        EnsureAnchor(head, "FaceAnchor", faceOffset);
                    }

                    if (addMouthAnchor)
                    {
                        Transform snout = CharacterPresenter.FindChildRecursiveIgnoreCase(instance.transform, "snout");
                        if (snout != null)
                        {
                            EnsureAnchor(snout, "MouthAnchor", mouthOffset);
                        }
                    }

                    CharacterMotionController motion = instance.GetComponent<CharacterMotionController>();
                    if (motion == null)
                    {
                        motion = instance.AddComponent<CharacterMotionController>();
                    }
                    motion.BindRig(addMouthAnchor);
                }

                GameObject saved = PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
                return saved;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(instance);
            }
        }

        private static void EnsureAnchor(Transform parent, string anchorName, Vector3 localPos)
        {
            Transform anchor = parent.Find(anchorName);
            if (anchor == null)
            {
                var go = new GameObject(anchorName);
                anchor = go.transform;
                anchor.SetParent(parent, false);
            }
            anchor.localPosition = localPos;
            anchor.localRotation = Quaternion.identity;
            anchor.localScale = Vector3.one;
        }

        private static void UpdateKidHubPreview(CharacterDefinitionSO initialDef)
        {
            if (initialDef == null) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            EditorSceneManager.OpenScene(KidHubScenePath, OpenSceneMode.Single);
            CharacterPresenter presenter = UnityEngine.Object.FindObjectOfType<CharacterPresenter>();
            if (presenter == null)
            {
                Debug.LogWarning("[HablaConmigo] No se encontró CharacterPresenter en 02_KidHub.");
                return;
            }

            var pso = new SerializedObject(presenter);
            SerializedProperty useRealProp = pso.FindProperty("useRealModels");
            if (useRealProp != null) useRealProp.boolValue = true;
            Transform safeParent = (pso.FindProperty("visualBounceRoot")?.objectReferenceValue as Transform) ?? presenter.transform;
            pso.ApplyModifiedPropertiesWithoutUndo();

            if (presenter.FaceController != null)
            {
                presenter.FaceController.transform.SetParent(safeParent, false);
                if (presenter.FaceController.MouthRenderer != null)
                {
                    presenter.FaceController.MouthRenderer.transform.SetParent(safeParent, false);
                }
            }

            bool useReal = initialDef.HasActiveRealModel;
            GameObject prefab = useReal ? initialDef.realModelPrefab : initialDef.modelPrefab;
            GameObject preview = null;

            Transform modelRoot = presenter.ModelRoot;
            if (modelRoot != null)
            {
                for (int i = modelRoot.childCount - 1; i >= 0; i--)
                {
                    UnityEngine.Object.DestroyImmediate(modelRoot.GetChild(i).gameObject);
                }

                if (prefab != null)
                {
                    preview = PrefabUtility.InstantiatePrefab(prefab, modelRoot) as GameObject;
                    if (preview != null)
                    {
                        preview.name = prefab.name;
                        preview.transform.localPosition = useReal ? initialDef.realModelLocalOffset : initialDef.modelLocalOffset;
                        preview.transform.localRotation = useReal ? Quaternion.Euler(initialDef.realModelLocalRotation) : Quaternion.identity;
                        preview.transform.localScale = useReal ? initialDef.realModelLocalScale : initialDef.modelLocalScale;
                    }
                }
            }

            if (presenter.FaceController != null && preview != null)
            {
                FaceExpressionSetSO activeSet = useReal && initialDef.realExpressionSet != null
                    ? initialDef.realExpressionSet
                    : initialDef.expressionSet;
                float faceScale = useReal ? initialDef.realFaceScale : initialDef.faceScale;

                Transform faceTransform = presenter.FaceController.transform;
                Transform faceAnchor = CharacterPresenter.FindChildRecursiveIgnoreCase(preview.transform, "FaceAnchor");
                if (faceAnchor != null)
                {
                    faceTransform.SetParent(faceAnchor, false);
                    faceTransform.localPosition = Vector3.zero;
                    faceTransform.localRotation = Quaternion.identity;
                    faceTransform.localScale = Vector3.one * faceScale;
                }
                else if (modelRoot != null)
                {
                    faceTransform.SetParent(modelRoot, false);
                    faceTransform.localPosition = useReal ? initialDef.realFaceLocalOffset : initialDef.faceLocalOffset;
                    faceTransform.localRotation = Quaternion.identity;
                    faceTransform.localScale = Vector3.one * faceScale;
                }

                SpriteRenderer mouthSr = EnsureMouthRenderer(presenter.FaceController, safeParent);
                bool hasSplitMouth = activeSet != null && activeSet.GetMouthSprite(FaceExpression.Neutral) != null;
                if (hasSplitMouth)
                {
                    Transform mouthAnchor = CharacterPresenter.FindChildRecursiveIgnoreCase(preview.transform, "MouthAnchor");
                    if (mouthAnchor != null)
                    {
                        mouthSr.transform.SetParent(mouthAnchor, false);
                        mouthSr.transform.localPosition = Vector3.zero;
                    }
                    else
                    {
                        Transform snout = CharacterPresenter.FindChildRecursiveIgnoreCase(preview.transform, "snout");
                        mouthSr.transform.SetParent(snout != null ? snout : faceTransform.parent, false);
                        mouthSr.transform.localPosition = initialDef.realMouthLocalOffset;
                    }
                    mouthSr.transform.localRotation = Quaternion.identity;
                    mouthSr.transform.localScale = Vector3.one * initialDef.realMouthScale;
                }

                presenter.FaceController.SetExpressionSet(activeSet);
                presenter.FaceController.SetExpression(FaceExpression.Feliz);
                EditorUtility.SetDirty(presenter.FaceController);
            }

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        }

        private static SpriteRenderer EnsureMouthRenderer(FaceExpressionController faceController, Transform fallbackParent)
        {
            SpriteRenderer mouthSr = faceController.MouthRenderer;
            if (mouthSr == null && fallbackParent != null)
            {
                Transform existing = fallbackParent.Find("MouthPlane");
                if (existing != null) mouthSr = existing.GetComponent<SpriteRenderer>();
            }

            if (mouthSr == null)
            {
                var mouthGo = new GameObject("MouthPlane");
                mouthGo.transform.SetParent(fallbackParent, false);
                mouthSr = mouthGo.AddComponent<SpriteRenderer>();
                mouthSr.sortingOrder = 6;
            }

            var fso = new SerializedObject(faceController);
            SerializedProperty mouthProp = fso.FindProperty("mouthRenderer");
            if (mouthProp != null) mouthProp.objectReferenceValue = mouthSr;
            fso.ApplyModifiedPropertiesWithoutUndo();
            return mouthSr;
        }

        private static string FindGlbById(string dir, string id)
        {
            if (!Directory.Exists(dir)) return null;
            foreach (string file in Directory.GetFiles(dir, "*.glb"))
            {
                string stem = Path.GetFileNameWithoutExtension(file);
                if (string.Equals(stem, id, StringComparison.OrdinalIgnoreCase))
                {
                    return file.Replace('\\', '/');
                }
            }
            return null;
        }

        private static Vector3 EstimateFaceOffsetFromHeadBounds(Transform head)
        {
            MeshFilter[] filters = head.GetComponentsInChildren<MeshFilter>(true);
            bool hasBounds = false;
            Bounds localBounds = default;

            foreach (MeshFilter mf in filters)
            {
                if (mf == null || mf.sharedMesh == null) continue;
                Bounds mb = mf.sharedMesh.bounds;
                Vector3 c = mb.center;
                Vector3 e = mb.extents;
                for (int sx = -1; sx <= 1; sx += 2)
                {
                    for (int sy = -1; sy <= 1; sy += 2)
                    {
                        for (int sz = -1; sz <= 1; sz += 2)
                        {
                            Vector3 worldCorner = mf.transform.TransformPoint(c + new Vector3(e.x * sx, e.y * sy, e.z * sz));
                            Vector3 headLocalCorner = head.InverseTransformPoint(worldCorner);
                            if (!hasBounds)
                            {
                                localBounds = new Bounds(headLocalCorner, Vector3.zero);
                                hasBounds = true;
                            }
                            else
                            {
                                localBounds.Encapsulate(headLocalCorner);
                            }
                        }
                    }
                }
            }

            if (!hasBounds) return new Vector3(0f, 0.44f, -0.49f);
            return new Vector3(localBounds.center.x, localBounds.center.y, localBounds.min.z - 0.045f);
        }

        private static void RunCastSelfCheck(FaceExpressionSetSO perritoSet)
        {
            foreach (CastSpec member in Cast)
            {
                CharacterDefinitionSO def = AssetDatabase.LoadAssetAtPath<CharacterDefinitionSO>(member.assetPath);
                if (def != null)
                {
                    Assert(def.modelPrefab != null, $"{member.fileStem} debe conservar su placeholder en modelPrefab.");
                }
            }

            float dynClip = CharacterPresenter.ComputeClipPlaybackSpeed(new SensoryPreset { mode = SensoryMode.Dinamico, animationSpeed = 1f });
            float eqClip = CharacterPresenter.ComputeClipPlaybackSpeed(new SensoryPreset { mode = SensoryMode.Equilibrado, animationSpeed = 0.75f });
            float calmClip = CharacterPresenter.ComputeClipPlaybackSpeed(new SensoryPreset { mode = SensoryMode.CalmaTotal, animationSpeed = 0.5f });
            Assert(calmClip > 0f && calmClip < eqClip,
                "CalmaTotal debe mantener clips lentos y suaves (> 0 y < Equilibrado).");
            Assert(eqClip < dynClip,
                "Equilibrado debe reducir velocidad de clips.");
            Assert(Mathf.Approximately(dynClip, 1f),
                "Dinámico debe usar speed = 1.");

            CharacterMotionController.ComputeSensoryScales(new SensoryPreset { mode = SensoryMode.Dinamico, animationSpeed = 1f }, out float dynAmp, out float dynSpd);
            CharacterMotionController.ComputeSensoryScales(new SensoryPreset { mode = SensoryMode.Equilibrado, animationSpeed = 0.75f }, out float eqAmp, out float eqSpd);
            CharacterMotionController.ComputeSensoryScales(new SensoryPreset { mode = SensoryMode.CalmaTotal, animationSpeed = 0.5f }, out float calmAmp, out float calmSpd);
            Assert(Mathf.Approximately(dynAmp, 1f) && dynSpd >= 1f, "Dinámico debe usar amplitud completa.");
            Assert(eqAmp > calmAmp && eqAmp < dynAmp && eqSpd < dynSpd, "Equilibrado debe estar entre CalmaTotal y Dinámico.");
            Assert(calmAmp > 0f && calmSpd > 0f && calmSpd < eqSpd, "CalmaTotal debe conservar gestos lentos y suaves sin congelar al personaje.");

            foreach (CastSpec member in Cast)
            {
                CharacterDefinitionSO def = AssetDatabase.LoadAssetAtPath<CharacterDefinitionSO>(member.assetPath);
                if (def == null || !def.HasActiveRealModel) continue;

                CharacterMotionController motion = def.realModelPrefab.GetComponent<CharacterMotionController>();
                Assert(motion != null && motion.HasCompleteBaseRig,
                    $"{member.fileStem}.prefab debe tener CharacterMotionController con los 7 pivotes base.");
                Assert(CharacterPresenter.FindChildRecursiveIgnoreCase(def.realModelPrefab.transform, "FaceAnchor") != null,
                    $"{member.fileStem}.prefab perdió su FaceAnchor.");
                if (member.id == "perrito")
                {
                    Assert(CharacterPresenter.FindChildRecursiveIgnoreCase(def.realModelPrefab.transform, "MouthAnchor") != null,
                        "Perrito.prefab perdió su MouthAnchor.");
                }
            }

            if (perritoSet != null)
            {
                foreach (FaceExpression expr in Enum.GetValues(typeof(FaceExpression)))
                {
                    Assert(perritoSet.GetSprite(expr) != null, $"Falta sprite de ojos para {expr} en FaceExpressionSet_Perrito.");
                    Assert(perritoSet.GetMouthSprite(expr) != null, $"Falta sprite de boca para {expr} en FaceExpressionSet_Perrito.");
                }
            }

            FaceExpressionSetSO sharedSet = AssetDatabase.LoadAssetAtPath<FaceExpressionSetSO>(SharedExpressionSetPath);
            if (sharedSet != null)
            {
                Assert(sharedSet.GetMouthSprite(FaceExpression.Neutral) == null,
                    "FaceExpressionSet compartido (Niño/Niña) no debe tener mouthSprite.");
            }
        }

        private static FaceExpressionSetSO CreateOrUpdatePerritoExpressionSet()
        {
            Sprint1SceneSetup.EnsureFolder(PerritoExpressionsDir);
            Sprint1SceneSetup.EnsureFolder(CharactersDataDir);

            FaceExpression[] all = (FaceExpression[])Enum.GetValues(typeof(FaceExpression));
            var entries = new FaceExpressionEntry[all.Length];
            for (int i = 0; i < all.Length; i++)
            {
                FaceExpression expr = all[i];
                Sprite eyes = WriteAndLoadSprite($"{PerritoExpressionsDir}/Perrito_Eyes_{expr}.png", DrawEyesTexture(256, expr), 256f);
                Sprite mouth = WriteAndLoadSprite($"{PerritoExpressionsDir}/Perrito_Mouth_{expr}.png", DrawMouthTexture(256, expr), 256f);
                entries[i] = new FaceExpressionEntry { expression = expr, sprite = eyes, mouthSprite = mouth };
            }

            var set = Sprint1SceneSetup.GetOrCreateAsset<FaceExpressionSetSO>(PerritoExpressionSetPath);
            set.entries = entries;
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets();
            return set;
        }

        private static Texture2D DrawEyesTexture(int s, FaceExpression expression)
        {
            var tex = CreateBlank(s, s);
            Vector2 leftEye = new Vector2(s * 0.30f, s * 0.56f);
            Vector2 rightEye = new Vector2(s * 0.70f, s * 0.56f);
            Vector2 leftCheek = new Vector2(s * 0.17f, s * 0.34f);
            Vector2 rightCheek = new Vector2(s * 0.83f, s * 0.34f);

            Color cheekColor = new Color(SoftCoral.r, SoftCoral.g, SoftCoral.b, 0.52f);
            FillEllipse(tex, leftCheek, 22f, 12f, cheekColor);
            FillEllipse(tex, rightCheek, 22f, 12f, cheekColor);

            switch (expression)
            {
                case FaceExpression.Feliz:
                    DrawArc(tex, leftEye - new Vector2(0f, 10f), 22f, 20f, 20f, 160f, 9f, EyeDark);
                    DrawArc(tex, rightEye - new Vector2(0f, 10f), 22f, 20f, 20f, 160f, 9f, EyeDark);
                    DrawArc(tex, leftEye + new Vector2(0f, 28f), 19f, 9f, 30f, 150f, 5.5f, BrowWarm);
                    DrawArc(tex, rightEye + new Vector2(0f, 28f), 19f, 9f, 30f, 150f, 5.5f, BrowWarm);
                    break;

                case FaceExpression.Sorpresa:
                    FillEllipse(tex, leftEye, 22f, 26f, EyeDark);
                    FillEllipse(tex, rightEye, 22f, 26f, EyeDark);
                    FillCircle(tex, leftEye + new Vector2(-6f, 9f), 8f, HighlightCream);
                    FillCircle(tex, rightEye + new Vector2(-6f, 9f), 8f, HighlightCream);
                    FillCircle(tex, leftEye + new Vector2(7f, -9f), 3.5f, HighlightCream);
                    FillCircle(tex, rightEye + new Vector2(7f, -9f), 3.5f, HighlightCream);
                    DrawArc(tex, leftEye + new Vector2(0f, 34f), 20f, 11f, 32f, 148f, 6f, BrowWarm);
                    DrawArc(tex, rightEye + new Vector2(0f, 34f), 20f, 11f, 32f, 148f, 6f, BrowWarm);
                    break;

                case FaceExpression.Pensando:
                    FillEllipse(tex, leftEye + new Vector2(5f, 5f), 17f, 22f, EyeDark);
                    FillEllipse(tex, rightEye + new Vector2(5f, 5f), 17f, 22f, EyeDark);
                    FillCircle(tex, leftEye + new Vector2(1f, 12f), 6.5f, HighlightCream);
                    FillCircle(tex, rightEye + new Vector2(1f, 12f), 6.5f, HighlightCream);
                    DrawArc(tex, leftEye + new Vector2(0f, 26f), 18f, 6f, 22f, 152f, 5.5f, BrowWarm);
                    DrawArc(tex, rightEye + new Vector2(0f, 34f), 19f, 11f, 28f, 152f, 5.5f, BrowWarm);
                    FillCircle(tex, new Vector2(s * 0.87f, s * 0.82f), 7f, RewardAmber);
                    break;

                case FaceExpression.Animo:
                    FillEllipse(tex, leftEye, 20f, 25f, EyeDark);
                    FillEllipse(tex, rightEye, 20f, 25f, EyeDark);
                    FillCircle(tex, leftEye + new Vector2(-6f, 9f), 7.5f, HighlightCream);
                    FillCircle(tex, rightEye + new Vector2(-6f, 9f), 7.5f, HighlightCream);
                    FillCircle(tex, leftEye + new Vector2(7f, -8f), 4f, HighlightCream);
                    FillCircle(tex, rightEye + new Vector2(7f, -8f), 4f, HighlightCream);
                    DrawArc(tex, leftEye + new Vector2(0f, 30f), 20f, 10f, 28f, 152f, 6f, BrowWarm);
                    DrawArc(tex, rightEye + new Vector2(0f, 30f), 20f, 10f, 28f, 152f, 6f, BrowWarm);
                    break;

                default:
                    FillEllipse(tex, leftEye, 19f, 24f, EyeDark);
                    FillEllipse(tex, rightEye, 19f, 24f, EyeDark);
                    FillCircle(tex, leftEye + new Vector2(-6f, 8f), 7f, HighlightCream);
                    FillCircle(tex, rightEye + new Vector2(-6f, 8f), 7f, HighlightCream);
                    FillCircle(tex, leftEye + new Vector2(6f, -8f), 3f, HighlightCream);
                    FillCircle(tex, rightEye + new Vector2(6f, -8f), 3f, HighlightCream);
                    DrawArc(tex, leftEye + new Vector2(0f, 28f), 18f, 7f, 30f, 150f, 5.5f, BrowWarm);
                    DrawArc(tex, rightEye + new Vector2(0f, 28f), 18f, 7f, 30f, 150f, 5.5f, BrowWarm);
                    break;
            }

            tex.Apply();
            return tex;
        }

        private static Texture2D DrawMouthTexture(int s, FaceExpression expression)
        {
            var tex = CreateBlank(s, s);
            float cx = s * 0.5f;
            float cy = s * 0.56f;

            switch (expression)
            {
                case FaceExpression.Feliz:
                    FillHalfEllipse(tex, new Vector2(cx, cy), 56f, 48f, EyeDark);
                    FillHalfEllipse(tex, new Vector2(cx, cy - 15f), 34f, 30f, SoftCoral);
                    DrawArc(tex, new Vector2(cx - 28f, cy + 8f), 28f, 20f, 190f, 355f, 9f, EyeDark);
                    DrawArc(tex, new Vector2(cx + 28f, cy + 8f), 28f, 20f, 185f, 350f, 9f, EyeDark);
                    break;

                case FaceExpression.Sorpresa:
                    FillEllipse(tex, new Vector2(cx, cy - 10f), 24f, 30f, EyeDark);
                    FillEllipse(tex, new Vector2(cx, cy - 14f), 14f, 19f, SoftCoral);
                    break;

                case FaceExpression.Pensando:
                    DrawArc(tex, new Vector2(cx + 4f, cy - 8f), 28f, 14f, 20f, 160f, 9f, EyeDark);
                    break;

                case FaceExpression.Animo:
                    FillHalfEllipse(tex, new Vector2(cx, cy), 50f, 40f, EyeDark);
                    FillHalfEllipse(tex, new Vector2(cx, cy - 12f), 30f, 25f, SoftCoral);
                    DrawArc(tex, new Vector2(cx - 25f, cy + 7f), 25f, 18f, 190f, 355f, 9f, EyeDark);
                    DrawArc(tex, new Vector2(cx + 25f, cy + 7f), 25f, 18f, 185f, 350f, 9f, EyeDark);
                    break;

                default:
                    DrawArc(tex, new Vector2(cx - 28f, cy + 6f), 28f, 22f, 190f, 355f, 10f, EyeDark);
                    DrawArc(tex, new Vector2(cx + 28f, cy + 6f), 28f, 22f, 185f, 350f, 10f, EyeDark);
                    break;
            }

            tex.Apply();
            return tex;
        }

        private static Sprite WriteAndLoadSprite(string assetPath, Texture2D tex, float pixelsPerUnit)
        {
            byte[] png = tex.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(tex);

            string fullPath = Path.Combine(Directory.GetCurrentDirectory(), assetPath);
            File.WriteAllBytes(fullPath, png);

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = pixelsPerUnit;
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
            tex.SetPixels(new Color[w * h]);
            return tex;
        }

        private static void FillCircle(Texture2D tex, Vector2 center, float radius, Color color)
            => FillEllipse(tex, center, radius, radius, color);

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

        private static void FillHalfEllipse(Texture2D tex, Vector2 center, float rx, float ry, Color color)
        {
            int minX = Mathf.Max(0, Mathf.FloorToInt(center.x - rx - 2));
            int maxX = Mathf.Min(tex.width - 1, Mathf.CeilToInt(center.x + rx + 2));
            int minY = Mathf.Max(0, Mathf.FloorToInt(center.y - ry - 2));
            int maxY = Mathf.Min(tex.height - 1, Mathf.CeilToInt(center.y + 2));
            float approxRadius = Mathf.Min(rx, ry);

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    if (y + 0.5f > center.y) continue;
                    float dx = (x + 0.5f - center.x) / rx;
                    float dy = (y + 0.5f - center.y) / ry;
                    float dist = (Mathf.Sqrt(dx * dx + dy * dy) - 1f) * approxRadius;
                    float a = Mathf.Clamp01(0.5f - dist);
                    if (a > 0.01f) BlendPixel(tex, x, y, new Color(color.r, color.g, color.b, color.a * a));
                }
            }
        }

        private static void DrawArc(Texture2D tex, Vector2 center, float rx, float ry, float startDeg, float endDeg, float thickness, Color color)
        {
            const int steps = 64;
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

        private static void Assert(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException("[ModelSyncUtility] " + message);
            }
        }
    }
}
