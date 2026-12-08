using System;
using System.IO;
using System.Linq;
using OperationHeist.Network;
using OperationHeist.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace OperationHeist.Editor
{
    public static class CampaignArtRefresh
    {
        private const string Art = "Arte de campaña";
        private const string Assets = "Assets/04_Models/ThirdParty/Campaign/";
        private const string Materials = "Assets/03_Materials/CampaignRefresh/";
        private const string Guard = "Assets/04_Models/ThirdParty/Depot/Guardia/Guardia.fbx";
        private const string DepotMaterials = "Assets/03_Materials/DepotArt/";

        private static readonly CampaignContract[] Contracts = {
            CampaignContract.Bank, CampaignContract.Museum, CampaignContract.Blackout, CampaignContract.Finale
        };

        [MenuItem("Operation Heist/Arte/Actualizar capítulos II a V", true)]
        private static bool CanApply() => !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem("Operation Heist/Arte/Actualizar capítulos II a V")]
        public static void Apply()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (!AssetDatabase.IsValidFolder(Materials.TrimEnd('/')))
                AssetDatabase.CreateFolder("Assets/03_Materials", "CampaignRefresh");

            foreach (var contract in Contracts)
            {
                Dress(contract, contract.Scene);
                Dress(contract, contract.CoopScene);
            }
            AssetDatabase.SaveAssets();
        }

        private static void Dress(CampaignContract contract, string sceneName)
        {
            var scene = EditorSceneManager.OpenScene("Assets/00_Scenes/" + sceneName + ".unity");
            foreach (var old in SceneObjects(scene).Where(item => item.name == Art).ToArray())
                if (old != null) Object.DestroyImmediate(old.gameObject);

            var objects = SceneObjects(scene);
            var art = new GameObject(Art).transform;
            var guards = objects.Where(item => item.GetComponent<PatrolGuard>() != null).ToArray();
            var loot = objects.Where(item => item.GetComponent<LootItem>() != null || item.GetComponent<NetworkLootItem>() != null).ToArray();
            var isBank = contract == CampaignContract.Bank;
            var isMuseum = contract == CampaignContract.Museum;
            var isBlackout = contract == CampaignContract.Blackout;
            var cold = new Color(.59f, .77f, 1f);
            var warm = new Color(1f, .75f, .46f);
            var coolFill = new Color(.44f, .50f, .58f);
            var neutralFill = new Color(.54f, .51f, .48f);
            var cabinet = Surface("Acero de equipos", "blue_metal_plate", new Color(.68f, .73f, .77f), .32f, .28f, Vector2.one);
            var structure = Surface("Acero estructural", null, new Color(.16f, .19f, .22f), .24f, .26f, Vector2.one);
            var ivory = Surface("Yeso de galería", null, new Color(.66f, .64f, .56f), .16f, 0, Vector2.one);
            var brass = Surface("Bronce de exposición", null, new Color(.43f, .30f, .17f), .36f, .48f, Vector2.one);
            var exit = Surface("Pintura de extracción", null, new Color(.17f, .36f, .36f), .16f, 0, Vector2.one);
            var floor = isBank || isMuseum
                ? Surface(isBank ? "Mármol del banco" : "Piedra de galería", "marble_tiles",
                    isBank ? new Color(.57f, .53f, .46f) : new Color(.79f, .75f, .66f), .27f, 0,
                    isBank ? new Vector2(1.6f, 1.6f) : new Vector2(16f, 19f))
                : Surface("Suelo de hormigón", "hangar_concrete_floor", new Color(.68f,.72f,.75f), .18f, 0, new Vector2(13,15));
            var wall = isBank
                ? Surface("Mármol de pared", "marble_01", new Color(.76f, .69f, .58f), .29f, 0, new Vector2(1.35f, 1.3f))
                : isMuseum ? ivory : Surface("Panel de nave", "blue_metal_plate", new Color(.58f,.63f,.69f), .23f, .16f, new Vector2(10, 1.4f));

            foreach (var obj in objects)
            {
                if (obj.name is "OH_FloorTile" or "Pavimento") Paint(obj, floor);
                else if (obj.name is "OH_Wall" or "OH_WallHalf" || obj.name.StartsWith("Muro ", StringComparison.Ordinal)) Paint(obj, wall);
                else if (obj.name == "Zona de extraccion") Paint(obj, exit);
                else if (obj.name == "Tabique de exposición") Paint(obj, ivory);
                else if (obj.name == "Pilar de contención") Paint(obj, cabinet);
            }
            if (!isBank) DressCover(art, objects, isMuseum ? brass : cabinet, structure);

            foreach (var guard in guards) InstallGuard(guard);
            foreach (var target in loot)
            {
                var label = target.GetComponent<LootItem>()?.DisplayName ?? target.GetComponent<NetworkLootItem>().DisplayName;
                if (label.Contains("Ídolo", StringComparison.OrdinalIgnoreCase))
                    ReplaceLoot(target, "horse_statue_01", new Vector3(.30f, .29f, .26f));
                else if (isBank || label.Contains("custodia", StringComparison.OrdinalIgnoreCase) && !isMuseum)
                    ReplaceLoot(target, "vintage_suitcase", new Vector3(.53f,.25f,.33f));
                else if (label.Contains("Tablilla", StringComparison.OrdinalIgnoreCase))
                    PaintBody(target, brass);
                else
                    PaintBody(target, cabinet);
            }

            var sun = objects.FirstOrDefault(obj => obj != null && obj.name == "Luz principal");
            if (sun != null && sun.TryGetComponent(out Light primary))
            {
                primary.intensity = .23f;
                primary.color = cold;
                primary.shadows = LightShadows.None;
            }
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = isBank || isMuseum ? neutralFill : isBlackout ? new Color(.22f,.25f,.31f) : coolFill;

            Ceiling(art, structure, isBank);
            if (isBank) Bank(art, objects, warm, cold, structure);
            else if (isMuseum) Museum(art, objects, loot, warm, cold, structure);
            else if (isBlackout) Blackout(art, objects, warm, cold, cabinet, structure);
            else Finale(art, objects, warm, cold, cabinet, structure);

            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("No se pudo guardar " + sceneName);
            Debug.Log($"CAMPAIGN_ART_SAVED {sceneName} guards={guards.Length} loot={loot.Length}");
        }

        private static void Bank(Transform art, Transform[] objects, Color warm, Color cold, Material structure)
        {
            var teller = Required(objects, "OH_TellerCounter");
            SetProp("desk_lamp_arm_01", art, teller.TransformPoint(new Vector3(1.02f,1.09f,-.10f)), new Vector3(.31f,.47f,.28f), 190);
            SetProp("desk_lamp_arm_01", art, teller.TransformPoint(new Vector3(-1.04f,1.09f,-.10f)), new Vector3(.31f,.47f,.28f), 160);
            var chair = Required(objects, "OH_Chair");
            ClearMeshes(chair);
            SetProp("ArmChair_01", art, chair.position, new Vector3(.63f,.92f,.64f), chair.eulerAngles.y);
            Fixture(art, new Vector3(0, 2.77f, -3.7f), warm, 4.8f, 9f, structure, true);
            Fixture(art, new Vector3(0, 2.77f, 2.4f), warm, 4.3f, 8f, structure, true);
            Fixture(art, new Vector3(-4.5f, 2.77f, -.2f), cold, 3.3f, 8f, structure);
            Fixture(art, new Vector3(5.55f, 2.77f, 5.75f), warm, 4.2f, 7f, structure);
            Fixture(art, new Vector3(0, 2.77f, -6.5f), new Color(.59f,.91f,.85f), 3.1f, 7f, structure);
        }

        private static void Museum(Transform art, Transform[] objects, Transform[] loot, Color warm, Color cold, Material structure)
        {
            var showcases = objects.Where(obj => obj != null && obj.name == "OH_MuseumShowcase").ToArray();
            var index = 0;
            foreach (var showcase in showcases)
            {
                var display = showcase.Find("Exhibit");
                if (display == null) continue;
                if (!loot.Any(item => Vector3.Distance(item.position, display.position) < .7f))
                {
                    var slug = index++ % 2 == 0 ? "brass_vase_01" : "antique_ceramic_vase_01";
                    SetProp(slug, art, display.position, new Vector3(.21f,.30f,.21f), 24 * index);
                }
                Fixture(art, display.position.WithHeight(3.68f), warm, 4.3f, 7.5f, structure, index == 1, 69f);
            }
            TintExistingLights(objects, cold, 2.4f);
            Fixture(art, new Vector3(0,3.68f,-15), cold, 5.1f, 12f, structure, true);
            Fixture(art, new Vector3(-8,3.68f,-6), warm, 3.3f, 8f, structure);
            Fixture(art, new Vector3(8,3.68f,5), warm, 3.4f, 9f, structure);
        }

        private static void Blackout(Transform art, Transform[] objects, Color warm, Color cold, Material cabinet, Material structure)
        {
            var normal = Layer(Required(objects, "Iluminación normal"));
            var emergency = Layer(Required(objects, "Iluminación de emergencia"));
            var outage = new Color(1f,.35f,.20f);
            TintExistingLights(normal.parent.GetComponentsInChildren<Transform>(true), cold, 4.4f);
            TintExistingLights(emergency.parent.GetComponentsInChildren<Transform>(true), outage, 2.6f);
            foreach (var desk in objects.Where(obj => obj != null && obj.name == "OH_Desk"))
                SetProp("vintage_radio_transceiver", art, desk.TransformPoint(new Vector3(.34f,.81f,.03f)), new Vector3(.43f,.23f,.24f), 180);
            var onIndicator = Emission("Indicador normal de rack", new Color(.20f,.95f,1f));
            var offIndicator = Emission("Indicador de reserva de rack", new Color(1f,.27f,.12f));
            foreach (var rack in objects.Where(obj => obj != null && obj.name == "OH_BlackoutServerRack"))
            {
                PaintBody(rack, cabinet, true);
                var bounds = rack.GetComponentInChildren<MeshRenderer>().bounds;
                for (int slot = 0; slot < 4; slot++)
                {
                    var contact = new Vector3(bounds.center.x + bounds.extents.x * .63f, bounds.min.y + bounds.size.y * (.39f + .13f * slot), bounds.min.z - .015f);
                    Box(normal, "Estado del servidor", contact, new Vector3(.055f,.018f,.025f), onIndicator);
                    Box(emergency, "Estado del servidor", contact, new Vector3(.055f,.018f,.025f), offIndicator);
                }
            }
            SetProp("steel_frame_shelves_01", art, new Vector3(19.61f,0f,18.5f), new Vector3(1.83f,2.05f,.32f), -90);
            SetProp("utility_box_01", art, new Vector3(-19.58f,1.12f,6.8f), new Vector3(.76f,.73f,.22f), 90);
            SetProp("utility_box_01", art, new Vector3(19.58f,1.12f,-5.5f), new Vector3(.76f,.73f,.22f), -90);
            foreach (var position in new[] { new Vector3(0,3.68f,-16), new Vector3(11,3.68f,-6),
                new Vector3(-10,3.68f,7), new Vector3(0,3.68f,16), new Vector3(10,3.68f,18) })
            {
                Fixture(normal, position, position.z < -10 ? warm : cold, 6.6f, 11f, structure, position.z == 16);
                Fixture(emergency, position, outage, 4.8f, 10f, structure, false, 95f);
            }
        }

        private static void Finale(Transform art, Transform[] objects, Color warm, Color cold, Material cabinet, Material structure)
        {
            TintExistingLights(objects, cold, 2.6f);
            foreach (var enclosure in objects.Where(obj => obj != null && (obj.name == "OH_FinalCoreCradle" || obj.name == "OH_FinalStageConsole")))
                PaintBody(enclosure, cabinet, true);
            var cradle = Required(objects, "OH_FinalCoreCradle");
            var core = objects.First(obj => obj != null &&
                (obj.GetComponent<LootItem>()?.DisplayName ?? obj.GetComponent<NetworkLootItem>()?.DisplayName ?? "")
                    .Contains("núcleo", StringComparison.OrdinalIgnoreCase));
            var baseY = cradle.GetComponentsInChildren<Renderer>(true).Max(renderer => renderer.bounds.max.y) - .09f;
            var coreRenderers = core.GetComponentsInChildren<Renderer>(true);
            var topY = coreRenderers.Min(renderer => renderer.bounds.min.y) + .012f;
            var coreCenter = coreRenderers[0].bounds.center;
            if (topY > baseY)
                Box(art, "Apoyo del núcleo", new Vector3(coreCenter.x, (baseY + topY) * .5f, coreCenter.z),
                    new Vector3(.38f, topY - baseY, .35f), cabinet);
            SetProp("industrial_wall_lamp", art, new Vector3(-19.60f,2.47f,5), new Vector3(.50f,.39f,.33f), 90);
            SetProp("industrial_wall_lamp", art, new Vector3(19.60f,2.47f,13), new Vector3(.50f,.39f,.33f), -90);
            SetProp("utility_box_01", art, new Vector3(19.66f,1.13f,19.6f), new Vector3(.79f,.74f,.19f), -90);
            SetProp("industrial_storage_cart", art, new Vector3(-19.54f,0f,19.5f), new Vector3(.88f,.97f,.43f), 90);
            Fixture(art, new Vector3(0,3.68f,-17), warm, 5.1f, 12f, structure, true);
            Fixture(art, new Vector3(3,3.68f,-6.8f), warm, 4.6f, 9f, structure);
            Fixture(art, new Vector3(-12,3.68f,2), cold, 4.1f, 10f, structure);
            Fixture(art, new Vector3(9,3.68f,11.2f), cold, 4.8f, 11f, structure);
            Fixture(art, new Vector3(10,3.68f,19), new Color(.56f,.93f,.83f), 7.3f, 9f, structure, true, 76f);
            Fixture(art, new Vector3(-9,3.68f,18), warm, 3.6f, 9f, structure);
        }

        private static void DressCover(Transform art, Transform[] objects, Material plate, Material frame)
        {
            foreach (var cover in objects.Where(item => item != null && item.name == "Cobertura de acceso"))
            {
                Paint(cover, frame);
                var bounds = cover.GetComponent<BoxCollider>().bounds;
                var face = new Vector3(bounds.center.x, bounds.center.y, bounds.min.z - .008f);
                Box(art, "Panel de cobertura", face, new Vector3(bounds.size.x * .88f, bounds.size.y * .77f,.026f), plate);
                foreach (float ratio in new[] { -.29f,.29f })
                    Box(art, "Refuerzo de cobertura", face + new Vector3(0,ratio * bounds.size.y,-.022f),
                        new Vector3(bounds.size.x * .91f,.09f,.045f), frame);
            }
        }

        private static void Ceiling(Transform parent, Material metal, bool bank)
        {
            if (bank)
            {
                Box(parent, "Cielorraso", new Vector3(0,3.11f,.25f), new Vector3(15.2f,.12f,15.7f), metal);
                return;
            }
            Box(parent, "Cubierta interior", new Vector3(0,4.06f,0), new Vector3(39.7f,.16f,45.6f), metal);
            for (int x = -15; x <= 15; x += 5)
                Box(parent, "Perfil de cubierta", new Vector3(x,3.91f,0), new Vector3(.16f,.16f,45.5f), metal);
        }

        private static void InstallGuard(Transform owner)
        {
            ClearMeshes(owner);
            var model = Fit(Load<GameObject>(Guard), owner, owner.position, new Vector3(.67f,1.79f,.46f), owner.rotation, true);
            foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
                renderer.sharedMaterials = renderer.sharedMaterials.Select(slot =>
                    Load<Material>(DepotMaterials + slot.name + ".mat")).ToArray();
            model.gameObject.AddComponent<RigidCharacterCycle>();
        }

        private static void ReplaceLoot(Transform owner, string slug, Vector3 size)
        {
            ClearMeshes(owner);
            var box = owner.GetComponent<BoxCollider>();
            var foot = box == null ? owner.position : owner.TransformPoint(box.center - Vector3.up * box.size.y * .5f);
            SetProp(slug, owner, foot + Vector3.up * .015f, size, owner.eulerAngles.y);
        }

        private static void ClearMeshes(Transform root)
        {
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
                if (filter.GetComponent<MeshRenderer>() != null) filter.sharedMesh = null;
            foreach (var skin in root.GetComponentsInChildren<SkinnedMeshRenderer>(true)) skin.sharedMesh = null;
        }

        private static Transform SetProp(string slug, Transform owner, Vector3 foot, Vector3 size, float yaw)
        {
            const string extraSuitcase = "vintage_suitcase_02";
            var model = Fit(Load<GameObject>(Assets + slug + "/" + slug + ".fbx"), owner, foot, size,
                Quaternion.Euler(0,yaw,0), excludedModel: slug == "vintage_suitcase" ? extraSuitcase : null);
            var variant = slug == "vintage_suitcase" ? "01_" : null;
            var surface = Surface(slug, slug, Color.white, .26f, .04f, Vector2.one, variant);
            Material details = null;
            if (slug == "industrial_wall_lamp") details = Surface(slug + " vidrio", slug, Color.white, .48f, 0f, Vector2.one, "glass_");
            if (slug == "vintage_radio_transceiver") details = Surface(slug + " accesorios", slug, Color.white, .21f, .1f, Vector2.one, "accessories_");
            foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
                renderer.sharedMaterials = renderer.sharedMaterials.Select(slot => details != null && slot != null &&
                    (slot.name.Contains("glass", StringComparison.OrdinalIgnoreCase) || slot.name.Contains("accessories", StringComparison.OrdinalIgnoreCase))
                    ? details : surface).ToArray();
            return model;
        }

        private static Transform Fit(GameObject source, Transform owner, Vector3 foot, Vector3 size,
            Quaternion rotation, bool uniform = false, string excludedModel = null)
        {
            var mount = Layer(owner);
            mount.SetPositionAndRotation(foot, rotation);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(source, mount);
            var excluded = excludedModel == null ? Array.Empty<Transform>() : instance.GetComponentsInChildren<Transform>(true)
                .Where(item => item.name.StartsWith(excludedModel, StringComparison.OrdinalIgnoreCase)).ToArray();
            foreach (var item in excluded) item.gameObject.SetActive(false);
            var points = instance.GetComponentsInChildren<Renderer>(true)
                .Where(renderer => !excluded.Any(item => renderer.transform.IsChildOf(item)))
                .SelectMany(renderer => Corners(renderer.localBounds, mount.worldToLocalMatrix * renderer.localToWorldMatrix)).ToArray();
            if (points.Length == 0) throw new InvalidOperationException("Modelo sin geometría: " + source.name);
            var bounds = new Bounds(points[0], Vector3.zero);
            foreach (var point in points) bounds.Encapsulate(point);
            if (Mathf.Min(bounds.size.x, bounds.size.y, bounds.size.z) <= .0001f)
                throw new InvalidOperationException("Límites vacíos: " + source.name);
            var ratio = uniform ? Vector3.one * (size.y / bounds.size.y) : Divide(size, bounds.size);
            mount.localScale = Divide(ratio, mount.lossyScale);
            instance.transform.localPosition -= new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            return mount;
        }

        private static Vector3[] Corners(Bounds bounds, Matrix4x4 transform)
        {
            var points = new Vector3[8];
            for (var i = 0; i < points.Length; i++)
                points[i] = transform.MultiplyPoint3x4(bounds.center + Vector3.Scale(bounds.extents,
                    new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1)));
            return points;
        }

        private static Vector3 Divide(Vector3 x, Vector3 y) => new(x.x/y.x, x.y/y.y, x.z/y.z);
        private static Vector3 WithHeight(this Vector3 position, float height) => new(position.x,height,position.z);
        private static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path)
            ?? throw new InvalidOperationException("Recurso no importado: " + path);

        private static Material Surface(string name, string source, Color color, float smoothness, float metallic, Vector2 tile, string channelPrefix = null)
        {
            var path = Materials + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            if (source != null)
            {
                var directory = Assets + source + "/";
                var files = Directory.GetFiles(directory).Where(file => file.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) || file.EndsWith(".png", StringComparison.OrdinalIgnoreCase)).ToArray();
                var baseMap = files.FirstOrDefault(file => Path.GetFileNameWithoutExtension(file)
                    .Equals(channelPrefix == null ? "Diffuse" : channelPrefix + "diff", StringComparison.OrdinalIgnoreCase));
                if (baseMap == null) throw new InvalidOperationException("Mapa de color ausente: " + source);
                material.SetTexture("_BaseMap", Load<Texture2D>(baseMap.Replace('\\', '/')));
                material.SetTextureScale("_BaseMap", tile);
                var normal = files.FirstOrDefault(file => Path.GetFileNameWithoutExtension(file)
                    .Equals(channelPrefix + "nor_gl", StringComparison.OrdinalIgnoreCase));
                if (normal != null)
                {
                    normal = normal.Replace('\\', '/');
                    if (AssetImporter.GetAtPath(normal) is TextureImporter importer && importer.textureType != TextureImporterType.NormalMap)
                    {
                        importer.textureType = TextureImporterType.NormalMap;
                        importer.SaveAndReimport();
                    }
                    material.SetTexture("_BumpMap", Load<Texture2D>(normal));
                    material.SetFloat("_BumpScale", .58f);
                    material.EnableKeyword("_NORMALMAP");
                }
            }
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_Metallic", metallic);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void Paint(Transform obj, Material material)
        {
            foreach (var renderer in obj.GetComponentsInChildren<MeshRenderer>(true))
                renderer.sharedMaterials = Enumerable.Repeat(material, renderer.sharedMaterials.Length).ToArray();
        }

        private static void PaintBody(Transform root, Material material, bool keepIndicators = false)
        {
            var body = root.Find("Body");
            var renderers = (body == null ? root : body).GetComponentsInChildren<MeshRenderer>(true);
            foreach (var renderer in renderers)
            {
                var slots = renderer.sharedMaterials;
                for (var i = 0; i < slots.Length; i++)
                {
                    var name = slots[i] == null ? "" : slots[i].name.ToLowerInvariant();
                    if (!keepIndicators || !name.Contains("emiss") && !name.Contains("display") && !name.Contains("glow") && !name.Contains("cyan") && !name.Contains("amber"))
                        slots[i] = material;
                }
                renderer.sharedMaterials = slots;
            }
        }

        private static void TintExistingLights(Transform[] objects, Color color, float intensity)
        {
            foreach (var obj in objects.Where(obj => obj != null && obj.name == "Luminaria"))
            {
                var light = obj.GetComponent<Light>();
                light.color = color;
                light.intensity = intensity;
                light.shadows = LightShadows.None;
                light.type = LightType.Spot;
                light.spotAngle = 128f;
                light.innerSpotAngle = 83f;
                light.transform.rotation = Quaternion.Euler(90f,0f,0f);
            }
        }

        private static void Fixture(Transform parent, Vector3 position, Color color, float intensity, float range,
            Material housing, bool shadows = false, float angle = 110f)
        {
            var lamp = new GameObject("Luz de escena", typeof(Light));
            lamp.transform.SetParent(parent, false);
            lamp.transform.SetPositionAndRotation(position, Quaternion.Euler(90,0,0));
            var light = lamp.GetComponent<Light>();
            light.type = LightType.Spot;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.spotAngle = angle;
            light.innerSpotAngle = angle * .70f;
            light.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            var diffuse = Emission("Difusor " + ColorUtility.ToHtmlStringRGB(color), color);
            Box(parent, "Soporte de luminaria", position + Vector3.up * .17f, new Vector3(1.65f,.20f,.31f), housing);
            Box(parent, "Difusor de luminaria", position + Vector3.up * .055f, new Vector3(1.54f,.028f,.23f), diffuse);
        }

        private static Material Emission(string name, Color color)
        {
            var material = Surface(name, null, color, .15f, 0, Vector2.one);
            material.SetColor("_EmissionColor", color * 2.15f);
            material.EnableKeyword("_EMISSION");
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void Box(Transform parent, string name, Vector3 position, Vector3 scale, Material material)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(box.GetComponent<Collider>());
            box.name = name;
            box.transform.SetParent(parent, false);
            box.transform.position = position;
            box.transform.localScale = scale;
            box.GetComponent<MeshRenderer>().sharedMaterial = material;
            box.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        private static Transform Layer(Transform parent)
        {
            var transform = new GameObject(Art).transform;
            transform.SetParent(parent, false);
            return transform;
        }

        private static Transform Required(Transform[] objects, string name) =>
            objects.FirstOrDefault(obj => obj != null && obj.name == name) ?? throw new InvalidOperationException("Objeto de escena ausente: " + name);

        private static Transform[] SceneObjects(Scene scene) => scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
    }
}
