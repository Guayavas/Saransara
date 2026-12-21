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
    public static class PerritoPilotLinker
    {
        private const string PreferredV2ModelPath = "Assets/_Project/Art/Models/perrito_v2.glb";
        private const string PerritoArtDir = "Assets/_Project/Art/Characters/Perrito";
        private const string PreferredModelPath = PerritoArtDir + "/Perrito.glb";
        private const string PerritoAssetPath = "Assets/_Project/Data/Characters/Character_Perrito.asset";
        private const string KidHubScenePath = "Assets/_Project/Scenes/02_KidHub.unity";

        private static readonly string[] ExpectedBones =
        {
            "root", "body", "head", "arm_L", "arm_R", "leg_L", "leg_R", "ear_L", "ear_R", "tail"
        };

        [MenuItem("HablaConmigo/Sprint 2/Vincular Prueba Perrito Blockbench")]
        public static void LinkPerritoPilot()
        {
            string modelPath = FindModelPath();
            if (string.IsNullOrEmpty(modelPath))
            {
                EditorUtility.DisplayDialog(
                    "Piloto Perrito Blockbench",
                    $"No se encontró ningún modelo .glb o .fbx en:\n{PerritoArtDir}\n\nEsperado: {PreferredModelPath}",
                    "Entendido");
                return;
            }

            AssetDatabase.ImportAsset(modelPath, ImportAssetOptions.ForceUpdate);
            GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (modelAsset == null)
            {
                EditorUtility.DisplayDialog(
                    "Piloto Perrito Blockbench",
                    $"El archivo existe en:\n{modelPath}\n\n" +
                    "Pero Unity aún no lo importa como GameObject.\n" +
                    "Verifica que el paquete 'com.unity.cloud.gltfast' ya haya terminado de descargarse en Window → Package Manager y vuelve a ejecutar este menú.",
                    "Entendido");
                return;
            }

            CharacterDefinitionSO def = AssetDatabase.LoadAssetAtPath<CharacterDefinitionSO>(PerritoAssetPath);
            if (def == null)
            {
                EditorUtility.DisplayDialog("Piloto Perrito Blockbench", $"No se encontró {PerritoAssetPath}.", "Entendido");
                return;
            }

            // Preserve def.modelPrefab (Placeholder_Perrito) intact as instant rollback.
            def.realModelPrefab = modelAsset;
            def.useRealModel = true;
            def.realModelLocalOffset = Vector3.zero;
            def.realModelLocalRotation = Vector3.zero;
            def.realModelLocalScale = Vector3.one;

            Transform anchor = CharacterPresenter.FindChildRecursiveIgnoreCase(modelAsset.transform, "FaceAnchor");
            Transform head = CharacterPresenter.FindChildRecursiveIgnoreCase(modelAsset.transform, "head");
            if (anchor == null && head != null)
            {
                def.realFaceLocalOffset = EstimateFaceOffsetFromHeadBounds(head);
            }

            EditorUtility.SetDirty(def);
            AssetDatabase.SaveAssets();

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            EditorSceneManager.OpenScene(KidHubScenePath, OpenSceneMode.Single);
            CharacterPresenter presenter = UnityEngine.Object.FindObjectOfType<CharacterPresenter>();
            if (presenter == null)
            {
                EditorUtility.DisplayDialog("Piloto Perrito Blockbench", "No se encontró CharacterPresenter en 02_KidHub.", "Entendido");
                return;
            }

            var pso = new SerializedObject(presenter);
            SerializedProperty useRealProp = pso.FindProperty("useRealModels");
            if (useRealProp != null)
            {
                useRealProp.boolValue = true;
            }
            pso.ApplyModifiedPropertiesWithoutUndo();

            Transform modelRoot = presenter.ModelRoot;
            GameObject preview = null;
            if (modelRoot != null)
            {
                for (int i = modelRoot.childCount - 1; i >= 0; i--)
                {
                    UnityEngine.Object.DestroyImmediate(modelRoot.GetChild(i).gameObject);
                }

                preview = PrefabUtility.InstantiatePrefab(modelAsset, modelRoot) as GameObject;
                if (preview != null)
                {
                    preview.name = modelAsset.name;
                    preview.transform.localPosition = def.realModelLocalOffset;
                    preview.transform.localRotation = Quaternion.Euler(def.realModelLocalRotation);
                    preview.transform.localScale = def.realModelLocalScale;
                }
            }

            if (presenter.FaceController != null && preview != null)
            {
                Transform faceTransform = presenter.FaceController.transform;
                Transform previewAnchor = CharacterPresenter.FindChildRecursiveIgnoreCase(preview.transform, "FaceAnchor");
                Transform previewHead = CharacterPresenter.FindChildRecursiveIgnoreCase(preview.transform, "head");

                if (previewAnchor != null)
                {
                    faceTransform.SetParent(previewAnchor, false);
                    faceTransform.localPosition = Vector3.zero;
                    faceTransform.localRotation = Quaternion.identity;
                    faceTransform.localScale = Vector3.one * def.realFaceScale;
                }
                else if (previewHead != null)
                {
                    faceTransform.SetParent(previewHead, false);
                    faceTransform.localPosition = def.realFaceLocalOffset;
                    faceTransform.localRotation = Quaternion.identity;
                    faceTransform.localScale = Vector3.one * def.realFaceScale;
                }
                else if (modelRoot != null)
                {
                    faceTransform.SetParent(modelRoot, false);
                    faceTransform.localPosition = def.realFaceLocalOffset;
                    faceTransform.localRotation = Quaternion.identity;
                    faceTransform.localScale = Vector3.one * def.realFaceScale;
                }
            }

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());

            string summary = RunPilotCheck(def, modelAsset);
            Debug.Log("[HablaConmigo] Prueba Piloto Perrito vinculada.\n" + summary);
            EditorUtility.DisplayDialog("Piloto Perrito Blockbench", "Modelo vinculado en 02_KidHub.\n\n" + summary, "Listo");
        }

        private static string FindModelPath()
        {
            if (File.Exists(PreferredV2ModelPath)) return PreferredV2ModelPath;
            if (File.Exists(PreferredModelPath)) return PreferredModelPath;
            if (!Directory.Exists(PerritoArtDir)) return null;

            string[] glbs = Directory.GetFiles(PerritoArtDir, "*.glb");
            if (glbs.Length > 0) return glbs[0].Replace('\\', '/');

            string[] fbxs = Directory.GetFiles(PerritoArtDir, "*.fbx");
            if (fbxs.Length > 0) return fbxs[0].Replace('\\', '/');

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

            if (!hasBounds)
            {
                return new Vector3(0f, 0.44f, -0.49f);
            }

            return new Vector3(localBounds.center.x, localBounds.center.y, localBounds.min.z - 0.045f);
        }

        private static string RunPilotCheck(CharacterDefinitionSO def, GameObject modelAsset)
        {
            Assert(def.modelPrefab != null, "Placeholder_Perrito (modelPrefab) debe seguir asignado como respaldo.");
            Assert(Mathf.Approximately(CharacterPresenter.ComputeClipPlaybackSpeed(new SensoryPreset { mode = SensoryMode.CalmaTotal, animationSpeed = 0.5f }), 0f),
                "CalmaTotal debe pausar clips (speed = 0).");
            Assert(CharacterPresenter.ComputeClipPlaybackSpeed(new SensoryPreset { mode = SensoryMode.Equilibrado, animationSpeed = 0.75f }) < 1f,
                "Equilibrado debe reducir la velocidad de los clips.");
            Assert(Mathf.Approximately(CharacterPresenter.ComputeClipPlaybackSpeed(new SensoryPreset { mode = SensoryMode.Dinamico, animationSpeed = 1f }), 1f),
                "Dinámico debe usar speed = 1.");

            var foundBones = new List<string>();
            var missingBones = new List<string>();
            foreach (string bone in ExpectedBones)
            {
                if (CharacterPresenter.FindChildRecursiveIgnoreCase(modelAsset.transform, bone) != null)
                {
                    foundBones.Add(bone);
                }
                else
                {
                    missingBones.Add(bone);
                }
            }

            var clips = new List<string>();
            Animation anim = modelAsset.GetComponentInChildren<Animation>();
            if (anim != null)
            {
                foreach (AnimationState state in anim)
                {
                    if (state != null) clips.Add(state.name);
                }
            }
            else
            {
                Animator animator = modelAsset.GetComponentInChildren<Animator>();
                if (animator != null && animator.runtimeAnimatorController != null)
                {
                    foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips)
                    {
                        if (clip != null) clips.Add(clip.name);
                    }
                }
            }

            string hasAnchor = CharacterPresenter.FindChildRecursiveIgnoreCase(modelAsset.transform, "FaceAnchor") != null ? "Sí" : "No (usando head + offset)";
            return
                $"Modelo: {modelAsset.name}\n" +
                $"Respaldo placeholder intacto: {def.modelPrefab.name}\n" +
                $"FaceAnchor en modelo: {hasAnchor}\n" +
                $"Huesos ({foundBones.Count}/{ExpectedBones.Length}): {string.Join(", ", foundBones)}" +
                (missingBones.Count > 0 ? $"\nFaltan: {string.Join(", ", missingBones)}" : string.Empty) +
                $"\nClips detectados ({clips.Count}): {(clips.Count > 0 ? string.Join(", ", clips) : "ninguno (revisar export de glTF)")}";
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException("[PerritoPilotLinker] " + message);
            }
        }
    }
}
