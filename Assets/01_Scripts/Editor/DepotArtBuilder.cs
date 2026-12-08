using System;
using System.Collections.Generic;
using System.Linq;
using OperationHeist.Network;
using OperationHeist.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace OperationHeist.Editor
{
    public static class DepotArtBuilder
    {
        private const string Source = "Assets/04_Models/ThirdParty/Depot/";
        private const string Materials = "Assets/03_Materials/DepotArt/";
        private const string ArtRoot = "Arte del deposito";
        private const string Visual = "Modelo del deposito";
        private const string CoopScene = "Assets/00_Scenes/Heist_DepotCoop.unity";

        [MenuItem("Operation Heist/Arte/Actualizar el deposito", true)]
        private static bool CanApply() => !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem("Operation Heist/Arte/Actualizar el deposito")]
        public static void Apply()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var box = LoadModel("Carton");
            var panel = LoadModel("Tablero");
            var toolbox = LoadModel("Maletin");
            var pallet = LoadModel("Palet");
            var guardModel = LoadModel("Guardia");
            var guardMaterials = MakeGuardMaterials();
            var wood = MakeMaterial("Madera de palet", "Palet", new Color(.51f, .36f, .22f), .18f, 0f, Vector2.one);
            var carton = MakeMaterial("Carton", "Carton", Color.white, .08f, 0f, Vector2.one);
            var electrical = MakeMaterial("Chapa del tablero", "Tablero", Color.white, .34f, .2f, Vector2.one);
            var caseMaterial = MakeMaterial("Maletin", "Maletin", new Color(.93f, .88f, .8f), .28f, .24f, Vector2.one);
            var floor = MakeMaterial("Hormigon del suelo", "Hormigon", new Color(.86f, .88f, .9f), .14f, 0f, new Vector2(14, 16));
            var wallX = MakeMaterial("Chapa transversal", "Chapa", new Color(.84f, .66f, .56f), .25f, .18f, new Vector2(9, 1.3f));
            var wallZ = MakeMaterial("Chapa longitudinal", "Chapa", new Color(.84f, .66f, .56f), .25f, .18f, new Vector2(10, 1.3f));
            var safetyPaint = MakeMaterial("Pintura de seguridad", "", new Color(.71f, .53f, .26f), .16f, 0f, Vector2.one);
            var exitPaint = MakeMaterial("Pintura de extraccion", "", new Color(.19f, .39f, .39f), .14f, 0f, Vector2.one);
            var housing = MakeMaterial("Carcasa de luminaria", "", new Color(.16f, .20f, .23f), .31f, .3f, Vector2.one);
            var warm = new Color(1f, .69f, .41f);
            var cool = new Color(.65f, .79f, 1f);
            var warmLens = MakeDiffuser("Difusor calido", warm);
            var coolLens = MakeDiffuser("Difusor frio", cool);
            foreach (var path in new[] { LocalMvpBuilder.ScenePath, CoopScene })
            {
                var scene = EditorSceneManager.OpenScene(path);
                var roots = scene.GetRootGameObjects();
                var previous = roots.SingleOrDefault(root => root.name == ArtRoot);
                if (previous != null) UnityEngine.Object.DestroyImmediate(previous);
                var art = new GameObject(ArtRoot).transform;
                var objects = roots.Where(root => root != null)
                    .SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();

                SetSurface(objects, "Suelo", floor);
                SetSurface(objects, "Pared norte", wallX);
                SetSurface(objects, "Pared sur", wallX);
                SetSurface(objects, "Pared este", wallZ);
                SetSurface(objects, "Pared oeste", wallZ);
                SetSurface(objects, "Zona de extraccion", exitPaint);
                foreach (var mark in objects.Where(obj => obj.name == "Marca de objetivo" || obj.name == "Banda de seguridad"))
                    mark.GetComponent<MeshRenderer>().sharedMaterial = safetyPaint;

                foreach (var shelf in objects.Where(obj => obj.name == "OH_StorageShelf"))
                {
                    Place(box, art, shelf.TransformPoint(new Vector3(-.31f, .15f, -.02f)), new Vector3(.46f, .46f, .39f),
                        shelf.rotation, carton).name = "Caja de estanteria";
                    Place(box, art, shelf.TransformPoint(new Vector3(.29f, .75f, -.045f)), new Vector3(.40f, .36f, .34f),
                        shelf.rotation, carton).name = "Caja de estanteria";
                    Place(box, art, shelf.TransformPoint(new Vector3(-.21f, 1.35f, -.055f)), new Vector3(.53f, .37f, .31f),
                        shelf.rotation, carton).name = "Caja de estanteria";
                }

                foreach (var target in objects.Where(obj => obj.name == "Carga almacenada" || obj.name == "Cobertura de entrada"))
                {
                    var collider = target.GetComponent<BoxCollider>();
                    if (collider == null) continue;
                    var bounds = collider.bounds;
                    var width = bounds.size.x / (bounds.size.x >= 2f ? 3 : 2);
                    var columns = Mathf.RoundToInt(bounds.size.x / width);
                    for (int column = 0; column < columns; column++)
                    {
                        var x = bounds.min.x + (column + .5f) * width;
                        var bottom = new Vector3(x, bounds.min.y, bounds.center.z);
                        var height = bounds.size.y * (column % 2 == 0 ? .99f : .94f);
                        Place(box, art, bottom, new Vector3(width * .97f, height, bounds.size.z * .97f), target.rotation, carton)
                            .name = "Cartones de carga";
                    }
                    target.GetComponent<MeshRenderer>().enabled = false;
                }

                foreach (var target in objects.Where(obj => obj.name == "Palet"))
                {
                    var bounds = target.GetComponent<BoxCollider>().bounds;
                    Place(pallet, art, new Vector3(bounds.center.x, bounds.min.y, bounds.center.z), bounds.size,
                        target.rotation, wood).name = "Palet de madera";
                    target.GetComponent<MeshRenderer>().enabled = false;
                }

                var loot = objects.Where(obj => obj.TryGetComponent<LootItem>(out _) || obj.TryGetComponent<NetworkLootItem>(out _)).ToArray();
                var guards = objects.Where(obj => obj.TryGetComponent<PatrolGuard>(out _)).ToArray();
                foreach (var target in loot)
                {
                    ClearVisualMeshes(target);
                    var model = Place(toolbox, target, target.position + Vector3.up * .06f,
                        new Vector3(.59f, .46f, .38f), target.rotation, caseMaterial);
                    model.name = Visual;
                }

                var terminal = objects.Single(obj => obj != null && obj.name == "Terminal de extraccion");
                terminal.GetComponent<Renderer>().enabled = false;
                var screen = objects.Single(obj => obj != null && obj.name == "Pantalla terminal");
                var screenRenderer = screen.GetComponent<Renderer>();
                screenRenderer.transform.localScale = new Vector3(.36f, .14f, .035f);
                screen.SetPositionAndRotation(new Vector3(0, 1.55f, -13.61f), Quaternion.identity);
                Place(panel, art, new Vector3(0, 1.1f, -13.92f), new Vector3(.87f, .53f, .29f),
                    Quaternion.identity, electrical).name = "Carcasa del terminal";
                Place(panel, art, new Vector3(-13.68f, 1.05f, -11.7f), new Vector3(.65f, .69f, .22f),
                    Quaternion.Euler(0f, 90f, 0f), electrical).name = "Tablero de despacho";
                Place(panel, art, new Vector3(13.68f, 1.05f, -3.1f), new Vector3(.65f, .69f, .22f),
                    Quaternion.Euler(0f, -90f, 0f), electrical).name = "Tablero de vigilancia";

                foreach (var guard in guards)
                {
                    ClearVisualMeshes(guard);
                    var model = Place(guardModel, guard, guard.position, new Vector3(.65f, 1.79f, .42f),
                        guard.rotation, preserveProportions: true);
                    model.name = Visual;
                    foreach (var renderer in model.GetComponentsInChildren<Renderer>())
                    {
                        var materials = renderer.sharedMaterials;
                        for (int index = 0; index < materials.Length; index++)
                        {
                            if (materials[index] == null || !guardMaterials.TryGetValue(materials[index].name, out var surface))
                                throw new InvalidOperationException("Material del guardia sin asignar: " + renderer.name);
                            materials[index] = surface;
                        }
                        renderer.sharedMaterials = materials;
                    }
                    model.AddComponent<RigidCharacterCycle>();
                }

                RenderSettings.ambientMode = AmbientMode.Flat;
                RenderSettings.ambientLight = new Color(.46f, .50f, .55f);
                var main = objects.Single(obj => obj != null && obj.name == "Luz principal").GetComponent<Light>();
                main.color = cool;
                main.intensity = .35f;
                main.shadows = LightShadows.None;
                foreach (var light in objects.Where(obj => obj != null).Select(obj => obj.GetComponent<Light>()).Where(light => light != null))
                {
                    if (light.name.StartsWith("Luz objetivo", StringComparison.Ordinal))
                        SetSpot(light, warm, 3.1f, 8.5f, 82f);
                    else if (light.name == "Luz extraccion")
                        SetSpot(light, new Color(.56f, .91f, .86f), 3.1f, 9f, 96f);
                }

                AddLight(art, "Entrada · luz de turno", new Vector3(0, 3.78f, -8.7f), warm, 4.2f, 13f, 120f, housing, warmLens, true);
                AddLight(art, "Pasillo central · luz fria", new Vector3(0, 3.78f, 2.5f), cool, 3.4f, 12f, 116f, housing, coolLens, true);
                AddLight(art, "Carga oeste · luz fria", new Vector3(-10, 3.78f, 2.7f), cool, 3.7f, 14f, 108f, housing, coolLens);
                AddLight(art, "Carga este · luz fria", new Vector3(10, 3.78f, 2.7f), cool, 3.7f, 14f, 108f, housing, coolLens);
                AddLight(art, "Cruce norte · luz de paso", new Vector3(0, 3.78f, 10.5f), warm, 2.6f, 12f, 105f, housing, warmLens);

                if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("No se pudo guardar " + path);
                Debug.Log("DEPOT_ART_SAVED " + path);
            }
            AssetDatabase.SaveAssets();
        }

        private static void ClearVisualMeshes(Transform target)
        {
            var previous = target.Find(Visual);
            if (previous != null) UnityEngine.Object.DestroyImmediate(previous.gameObject);
            // The cooperative loot component controls Renderer.enabled. Clear the old meshes so
            // its visibility updates only show the new asset and existing non-mesh signage.
            foreach (var filter in target.GetComponentsInChildren<MeshFilter>(true))
                if (filter.GetComponent<MeshRenderer>() != null) filter.sharedMesh = null;
            foreach (var skin in target.GetComponentsInChildren<SkinnedMeshRenderer>(true)) skin.sharedMesh = null;
        }

        private static void SetSurface(Transform[] objects, string name, Material material)
        {
            objects.Single(obj => obj.name == name).GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        private static GameObject LoadModel(string folder)
        {
            return AssetDatabase.LoadAssetAtPath<GameObject>(Source + folder + "/" + folder + ".fbx")
                ?? throw new InvalidOperationException("No se importo el modelo " + folder);
        }

        private static Material MakeMaterial(string name, string folder, Color color, float smoothness,
            float metallic, Vector2 tiles)
        {
            var material = LoadOrCreateMaterial(name);
            var albedo = folder.Length == 0 ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(Source + folder + "/Base.jpg");
            var normalPath = Source + folder + "/Normal.jpg";
            var importer = folder.Length == 0 ? null : AssetImporter.GetAtPath(normalPath) as TextureImporter;
            if (importer != null && importer.textureType != TextureImporterType.NormalMap)
            {
                importer.textureType = TextureImporterType.NormalMap;
                importer.SaveAndReimport();
            }
            var normals = folder.Length == 0 ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
            material.SetColor("_BaseColor", color);
            material.SetTexture("_BaseMap", albedo);
            material.SetTextureScale("_BaseMap", tiles);
            material.SetTexture("_BumpMap", normals);
            material.SetFloat("_BumpScale", .65f);
            if (normals != null) material.EnableKeyword("_NORMALMAP");
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_Metallic", metallic);
            EditorUtility.SetDirty(material);
            return material;
        }

        [Serializable]
        private sealed class GuardMaterialList
        {
            public GuardMaterial[] entries = Array.Empty<GuardMaterial>();
        }

        [Serializable]
        private sealed class GuardMaterial
        {
            public string name = "";
            public float[] color = Array.Empty<float>();
            public bool cutout;
            public string texture = "";
        }

        private static Dictionary<string, Material> MakeGuardMaterials()
        {
            var folder = Source + "Guardia/";
            var data = AssetDatabase.LoadAssetAtPath<TextAsset>(folder + "Materiales.json");
            var entries = JsonUtility.FromJson<GuardMaterialList>(data.text).entries;
            var result = new Dictionary<string, Material>();
            foreach (var entry in entries)
            {
                var material = LoadOrCreateMaterial(entry.name);
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(folder + entry.texture);
                material.SetTexture("_BaseMap", texture);
                material.SetColor("_BaseColor", texture != null ? Color.white : new Color(entry.color[0], entry.color[1], entry.color[2], entry.color[3]));
                material.SetFloat("_Smoothness", .21f);
                if (entry.cutout)
                {
                    material.SetFloat("_AlphaClip", 1f);
                    material.SetFloat("_Cutoff", .45f);
                    material.SetFloat("_Cull", (float)CullMode.Off);
                    material.EnableKeyword("_ALPHATEST_ON");
                    material.SetOverrideTag("RenderType", "TransparentCutout");
                    material.renderQueue = (int)RenderQueue.AlphaTest;
                }
                EditorUtility.SetDirty(material);
                result.Add(entry.name, material);
            }
            return result;
        }

        private static Material LoadOrCreateMaterial(string name)
        {
            if (!AssetDatabase.IsValidFolder(Materials.TrimEnd('/'))) AssetDatabase.CreateFolder("Assets/03_Materials", "DepotArt");
            var path = Materials + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static Material MakeDiffuser(string name, Color light)
        {
            var material = LoadOrCreateMaterial(name);
            material.SetColor("_BaseColor", light);
            material.SetColor("_EmissionColor", light * 1.8f);
            material.EnableKeyword("_EMISSION");
            EditorUtility.SetDirty(material);
            return material;
        }

        private static GameObject Place(GameObject source, Transform parent, Vector3 foot, Vector3 size,
            Quaternion rotation, Material overrideMaterial = null, bool preserveProportions = false)
        {
            var container = new GameObject(source.name);
            container.transform.SetParent(parent, false);
            container.transform.SetPositionAndRotation(foot, rotation);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(source, container.transform);
            var bounds = new Bounds();
            var haveBounds = false;
            var renderers = model.GetComponentsInChildren<Renderer>();
            foreach (var renderer in renderers)
            {
                var local = renderer.localBounds;
                var toContainer = container.transform.worldToLocalMatrix * renderer.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    var vertex = local.center + Vector3.Scale(local.extents,
                        new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var point = toContainer.MultiplyPoint3x4(vertex);
                    if (!haveBounds) { bounds = new Bounds(point, Vector3.zero); haveBounds = true; }
                    else bounds.Encapsulate(point);
                }
                if (overrideMaterial != null)
                    renderer.sharedMaterials = Enumerable.Repeat(overrideMaterial, renderer.sharedMaterials.Length).ToArray();
            }
            if (!haveBounds || bounds.size.x <= 0f || bounds.size.y <= 0f || bounds.size.z <= 0f)
                throw new InvalidOperationException("Limites invalidos: " + source.name);

            var fit = preserveProportions ? Vector3.one * (size.y / bounds.size.y)
                : new Vector3(size.x / bounds.size.x, size.y / bounds.size.y, size.z / bounds.size.z);
            var parentScale = container.transform.lossyScale;
            fit = Vector3.Scale(fit, new Vector3(1f / parentScale.x, 1f / parentScale.y, 1f / parentScale.z));
            container.transform.localScale = fit;
            model.transform.localPosition -= new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            return container;
        }

        private static void AddLight(Transform parent, string name, Vector3 position, Color color,
            float intensity, float range, float angle, Material housing, Material diffuser, bool shadows = false)
        {
            var lamp = new GameObject(name, typeof(Light));
            lamp.transform.SetParent(parent, false);
            lamp.transform.position = position;
            var light = lamp.GetComponent<Light>();
            SetSpot(light, color, intensity, range, angle);
            if (shadows) light.shadows = LightShadows.Soft;
            Fixture(parent, "Soporte de luminaria", position + Vector3.up * .105f, new Vector3(1.38f, .10f, .30f), housing);
            Fixture(parent, "Difusor de luminaria", position + Vector3.up * .048f, new Vector3(1.24f, .027f, .22f), diffuser);
        }

        private static void Fixture(Transform parent, string name, Vector3 center, Vector3 size, Material material)
        {
            var piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
            UnityEngine.Object.DestroyImmediate(piece.GetComponent<Collider>());
            piece.name = name;
            piece.transform.SetParent(parent, false);
            piece.transform.position = center;
            piece.transform.localScale = size;
            var renderer = piece.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        private static void SetSpot(Light lamp, Color color, float intensity, float range, float angle)
        {
            lamp.type = LightType.Spot;
            lamp.color = color;
            lamp.intensity = intensity;
            lamp.range = range;
            lamp.spotAngle = angle;
            lamp.innerSpotAngle = angle * .68f;
            lamp.shadows = LightShadows.None;
            lamp.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        }
    }
}
