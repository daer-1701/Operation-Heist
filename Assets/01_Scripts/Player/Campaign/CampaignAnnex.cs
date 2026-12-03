using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OperationHeist.Player
{
    /// <summary>Original, deterministic service routes shared by local and cooperative scenes.</summary>
    public static class CampaignAnnex
    {
        private const string AnnexName = "Ampliación de operaciones";

        private sealed class Layout
        {
            public readonly float EdgeX, ExtentZ, EntranceZ, ExitZ, Width, GateZ;
            public readonly string Sign;

            public Layout(float edgeX, float extentZ, float entranceZ, float exitZ, float width,
                string sign, float gateZ = 0)
            {
                EdgeX = edgeX;
                ExtentZ = extentZ;
                EntranceZ = entranceZ;
                ExitZ = exitZ;
                Width = width;
                Sign = sign;
                GateZ = gateZ;
            }
        }

        private static Layout GetLayout(CampaignContract contract) => contract.Number switch
        {
            1 => new Layout(-14, 16, -12, 12, 10, "Andén de carga"),
            2 => new Layout(-7.6f, 7.5f, -6, 0, 12, "Acceso de servicio"),
            3 => new Layout(20, 23, -15, 3, 11, "Restauración", -2),
            4 => new Layout(20, 23, -15, 6, 12, "Mantenimiento", -2),
            _ => new Layout(-20, 23, -15, 1, 10, "Túnel de servicio", -4)
        };

        public static string RouteName(CampaignContract contract) => GetLayout(contract).Sign;
        public static bool RouteIsEast(CampaignContract contract) => GetLayout(contract).EdgeX > 0;

        public static ContractIntel Install(Scene scene, MissionControl[] controls)
        {
            var contract = CampaignContract.ForScene(scene.name);
            if (contract == null) return null;
            var existing = scene.GetRootGameObjects().FirstOrDefault(root => root.name == AnnexName);
            if (existing != null) return existing.GetComponentInChildren<ContractIntel>(true);
            var layout = GetLayout(contract);
            var roots = scene.GetRootGameObjects();
            bool bank = contract == CampaignContract.Bank;
            bool depot = contract == CampaignContract.Depot;
            string wallName = depot ? "Pared oeste" : layout.EdgeX < 0 ? "Muro oeste" : "Muro este";
            var originalWall = roots.SelectMany(root => root.GetComponentsInChildren<Transform>())
                .FirstOrDefault(item => item.name == wallName);
            var bankWalls = bank
                ? roots.FirstOrDefault(root => root.name == "Banco")?.transform.Cast<Transform>()
                    .Where(child => child.name == "OH_Wall" && Mathf.Abs(child.position.x - layout.EdgeX) < .01f &&
                        (Mathf.Abs(child.position.z - layout.EntranceZ) < .01f ||
                         Mathf.Abs(child.position.z - layout.ExitZ) < .01f)).ToArray()
                : null;
            var reference = bank ? bankWalls?.FirstOrDefault() : originalWall;
            var material = reference != null ? reference.GetComponentInChildren<MeshRenderer>()?.sharedMaterial : null;
            if (material == null || (bank && bankWalls.Length != 2)) return null;
            var annex = new GameObject(AnnexName).transform;
            if (annex.gameObject.scene != scene) SceneManager.MoveGameObjectToScene(annex.gameObject, scene);
            var wall = new Finish(material, bank || contract == CampaignContract.Museum
                ? new Color(.52f, .48f, .41f) : new Color(.25f, .30f, .33f));
            var floor = new Finish(material, new Color(.21f, .23f, .24f));
            var frame = new Finish(material, new Color(.12f, .16f, .17f));
            var stripe = new Finish(material, new Color(.19f, .46f, .42f));
            float edge = layout.EdgeX;
            float outward = Mathf.Sign(edge);
            float outer = edge + outward * layout.Width;
            float middle = (outer + edge) * .5f;
            float south = bank ? -layout.ExtentZ : layout.EntranceZ - 3;
            float north = bank ? 3 : layout.ExitZ + 3;
            float depth = north - south;
            float center = (south + north) * .5f;
            float halfGap = bank ? 1.5f : 1.8f;

            if (bank)
            {
                foreach (var tile in bankWalls) tile.gameObject.SetActive(false);
            }
            else
            {
                originalWall.gameObject.SetActive(false);
                Wall(annex, "Fachada de acceso", edge, -layout.ExtentZ, layout.EntranceZ - halfGap, wall);
                Wall(annex, "Fachada central", edge, layout.EntranceZ + halfGap, layout.ExitZ - halfGap, wall);
                Wall(annex, "Fachada interior", edge, layout.ExitZ + halfGap, layout.ExtentZ, wall);
            }

            Box(annex, "Pavimento", new Vector3(middle, -.24f, center),
                new Vector3(layout.Width + 1, .48f, depth), floor);
            Box(annex, "Cubierta", new Vector3(middle, 3.95f, center),
                new Vector3(layout.Width + .4f, .2f, depth), frame, false);
            Wall(annex, "Cerramiento", outer, south, north, wall);
            foreach (float z in new[] { south, north })
                Box(annex, "Cierre transversal", new Vector3(middle, 2, z),
                    new Vector3(layout.Width + .3f, 4, .38f), wall);

            foreach (var (z, offset) in new[] { (layout.EntranceZ, 2.7f), (layout.ExitZ, -2.7f) })
            {
                Box(annex, "Umbral de servicio", new Vector3(edge, .013f, z),
                    new Vector3(1.1f, .026f, 2 * halfGap), stripe, false);
                WorldSignage.ServicePortal(annex, layout.Sign, new Vector3(edge - outward * .27f, 2.85f, z), outward * 90, 2 * halfGap);
                Box(annex, "Isla de cobertura", new Vector3(middle, .67f, z + offset),
                    new Vector3(3.4f, 1.34f, .72f), frame);
                Box(annex, "Banda de protección", new Vector3(middle, 1.36f, z + offset),
                    new Vector3(3.4f, .05f, .74f), stripe, false);
                var equipment = new Vector3(outer - outward * 1.2f, .65f, z);
                bool technical = contract == CampaignContract.Blackout || contract == CampaignContract.Finale;
                Box(annex, technical ? "Armario técnico" : "Contenedor de servicio", equipment,
                    new Vector3(1.3f, technical ? 1.9f : 1.3f, 2.8f), wall);
                for (int i = -2; i <= 2; i++)
                    Box(annex, "Frente acanalado", equipment + new Vector3(-outward * .67f, .25f, i * .47f),
                        new Vector3(.05f, .66f, .06f), stripe, false);
                var lamp = new GameObject("Luz de servicio", typeof(Light)).GetComponent<Light>();
                lamp.transform.SetParent(annex);
                lamp.transform.position = new Vector3(middle, 3.55f, z);
                lamp.type = LightType.Point;
                lamp.color = bank ? new Color(1f, .87f, .66f) : new Color(.73f, .88f, 1f);
                lamp.intensity = 4;
                lamp.range = 9;
            }

            var machinery = new GameObject("Ventilación de servicio");
            machinery.transform.SetParent(annex);
            machinery.transform.position = new Vector3(outer - outward, 2.8f, center);
            var ambience = ContractSfx.CreateSource(machinery, true);
            ambience.clip = ContractSfx.Get(ContractSfx.Cue.Ventilation);
            ambience.volume = .29f;
            ambience.loop = true;
            ambience.Play();

            if (layout.GateZ != 0)
            {
                var hatch = Box(annex, "Compuerta de servicio",
                    new Vector3(middle, 2, layout.GateZ), new Vector3(layout.Width + .2f, 4, .36f), stripe);
                var firstControl = controls?.FirstOrDefault(control => control.Step == 0);
                firstControl?.ConfigureSideGate(hatch);
            }

            var cabinetPosition = new Vector3(outer - outward * .95f, .54f, layout.ExitZ + 1.9f);
            Box(annex, "Mesa de registros", cabinetPosition, new Vector3(1.1f, 1.08f, 1.15f), frame);
            var cachePosition = cabinetPosition + new Vector3(-outward * .21f, .60f, 0);
            var cache = Box(annex, "Registro de servicio", cachePosition,
                new Vector3(.34f, .12f, .58f), stripe);
            WorldSignage.ServiceDesk(annex, cachePosition + new Vector3(0, .53f, 0), outward * 90);
            return cache.AddComponent<ContractIntel>();
        }

        private static void Wall(Transform parent, string name, float x, float south, float north, Finish material)
        {
            if (south >= north) return;
            Box(parent, name, new Vector3(x, 2, (south + north) * .5f), new Vector3(.4f, 4, north - south), material);
        }

        private static GameObject Box(Transform parent, string name, Vector3 position, Vector3 size,
            Finish material, bool solid = true)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(parent);
            box.transform.position = position;
            box.transform.localScale = size;
            var renderer = box.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material.Material;
            var properties = new MaterialPropertyBlock();
            properties.SetColor("_BaseColor", material.Color);
            renderer.SetPropertyBlock(properties);
            if (!solid) box.GetComponent<Collider>().enabled = false;
            return box;
        }
        private readonly struct Finish
        {
            public readonly Material Material;
            public readonly Color Color;

            public Finish(Material material, Color color)
            {
                Material = material;
                Color = color;
            }
        }
    }
}
