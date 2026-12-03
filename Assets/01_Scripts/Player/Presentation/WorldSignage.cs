using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace OperationHeist.Player
{
    /// <summary>Physical, non-interactive plates for the authored contract labels.</summary>
    public static class WorldSignage
    {
        private const string PlateName = "Placa de señalización";
        private static readonly Color Enamel = new(.045f, .065f, .075f);
        private static readonly Color Frame = new(.18f, .23f, .24f);
        private static readonly Color Hardware = new(.37f, .42f, .42f);
        private static readonly Color Exit = new(.18f, .58f, .42f);
        private static readonly Color Technical = new(.88f, .59f, .24f);
        private static readonly Color Directory = new(.32f, .59f, .65f);
        private static Mesh _cube;
        private static Material _material, _ink;
        private static Font _font;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            SceneManager.sceneLoaded -= FitScene;
            SceneManager.sceneLoaded += FitScene;
            Font.textureRebuilt -= UpdateAtlas;
            Font.textureRebuilt += UpdateAtlas;
        }

        private static void FitScene(Scene scene, LoadSceneMode _)
        {
            var contract = CampaignContract.ForScene(scene.name);
            if (contract == null) return;
            Physics.SyncTransforms();
            foreach (var root in scene.GetRootGameObjects())
            foreach (var text in root.GetComponentsInChildren<TextMesh>(true))
            {
                if (text.transform.Find(PlateName) != null || string.IsNullOrWhiteSpace(text.text)) continue;
                FitAuthoredLabel(text, contract);
            }
        }

        private static void FitAuthoredLabel(TextMesh text, CampaignContract contract)
        {
            string label = text.text;
            bool extraction = label.StartsWith("EXTRACCI", StringComparison.Ordinal);
            bool code = contract == CampaignContract.Bank && label.Length <= 3 && int.TryParse(label, out _);
            bool directory = contract == CampaignContract.Depot || label == "BÓVEDA" || extraction;
            float width = code ? .19f : directory ? 1.9f : 1.12f;
            float height = code ? .095f : directory ? .31f : .19f;
            var accent = extraction ? Exit : directory ? Directory : Technical;

            if (code)
            {
                // Place the legend above the switch face so the panel stays visible.
                text.transform.position += Vector3.up * .135f - text.transform.forward * .018f;
                Plate(text, width, height, accent, .015f);
                return;
            }

            var sign = text.transform;
            if (label == "BÓVEDA")
            {
                sign.position += -sign.forward * .26f + Vector3.up * .19f;
                Plate(text, 1.25f, .24f, Technical, .043f);
                Piece(sign, "Travesaño de bóveda", new Vector3(0, -.02f, .25f),
                    new Vector3(1.55f, .27f, .46f), Frame);
                return;
            }
            bool onWall = directory && TryWall(sign, contract == CampaignContract.Depot ? 4.2f : 2.4f);
            if (extraction) text.text = "EXTRACCIÓN";
            else if (label == "DEPOSITO 07 / ULTIMO TURNO") text.text = "DEPÓSITO 07 / ÚLTIMO TURNO";
            Plate(text, width, height, accent, .043f);

            if (onWall) return;
            if (directory)
            {
                // This panel stands above the passage when the opening has no wall behind it.
                AddLegs(sign, width, height, sign.position.y - .08f, .08f);
            }
            else if (contract != CampaignContract.Bank)
            {
                AddLegs(sign, width, height, sign.position.y - .02f, .053f);
            }
        }

        public static void ServicePortal(Transform parent, string label, Vector3 position, float yaw, float opening)
        {
            var text = NewLabel(parent, label, position, yaw);
            Plate(text, 1.75f, .245f, Directory, .045f);
            Piece(text.transform, "Dintel del paso", new Vector3(0, 0, .22f),
                new Vector3(opening + .24f, .32f, .22f), Frame);
        }

        public static void ServiceDesk(Transform parent, Vector3 position, float yaw)
        {
            var text = NewLabel(parent, "REGISTROS", position, yaw);
            Plate(text, .68f, .15f, Technical, .035f);
            AddLegs(text.transform, .68f, .15f, .55f, .04f);
        }

        private static TextMesh NewLabel(Transform parent, string label, Vector3 position, float yaw)
        {
            var text = new GameObject(label, typeof(TextMesh)).GetComponent<TextMesh>();
            text.transform.SetParent(parent, false);
            text.transform.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
            text.text = label.ToUpperInvariant();
            return text;
        }

        private static bool TryWall(Transform sign, float distance)
        {
            Vector3 direction = sign.forward;
            Vector3 origin = sign.position - direction * .06f;
            if (!Physics.Raycast(origin, direction, out var hit, distance, ~0, QueryTriggerInteraction.Ignore) ||
                Vector3.Dot(hit.normal, -direction) < .85f) return false;
            sign.position = hit.point + hit.normal * .09f;
            return true;
        }

        private static void Plate(TextMesh text, float width, float height, Color accent, float depth)
        {
            if (_font == null) _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (_ink == null)
            {
                _ink = new Material(Resources.Load<Shader>("OH_WorldSignText")) { name = "Tinta de señalética" };
                UpdateAtlas(_font);
            }
            text.font = _font;
            text.fontSize = 72;
            text.fontStyle = FontStyle.Bold;
            text.characterSize = .035f;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.color = new Color(.94f, .96f, .91f);
            var renderer = text.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = _ink;
            var bounds = renderer.localBounds.size;
            if (bounds.x > 0 && bounds.y > 0)
                text.characterSize *= Mathf.Min(width * .81f / bounds.x, height * .57f / bounds.y);

            Piece(text.transform, PlateName, new Vector3(0, 0, depth * .5f + .008f),
                new Vector3(width, height, depth), Frame);
            Piece(text.transform, "Frente esmaltado", new Vector3(0, 0, .014f),
                new Vector3(width * .97f, height * .91f, .018f), Enamel);
            Piece(text.transform, "Banda de identificación", new Vector3(-width * .455f, 0, .003f),
                new Vector3(width * .025f, height * .85f, .009f), accent);
            if (width < .4f) return;
            for (int i = -1; i <= 1; i += 2)
            for (int j = -1; j <= 1; j += 2)
                Piece(text.transform, "Remache", new Vector3(i * width * .476f, j * height * .40f, .004f),
                    new Vector3(.014f, .014f, .008f), Hardware);
        }

        private static void UpdateAtlas(Font font)
        {
            if (font == _font && _ink != null) _ink.mainTexture = font.material.mainTexture;
        }

        private static void AddLegs(Transform sign, float width, float height, float reach, float thickness)
        {
            float length = reach - height * .5f;
            for (int i = -1; i <= 1; i += 2)
                Piece(sign, "Soporte", new Vector3(i * width * .41f, -.5f * (reach + height * .5f), .05f),
                    new Vector3(thickness, length, thickness), Frame);
        }

        private static Transform Piece(Transform parent, string name, Vector3 position, Vector3 size, Color color)
        {
            if (_cube == null)
            {
                var primitive = GameObject.CreatePrimitive(PrimitiveType.Cube);
                primitive.SetActive(false);
                _cube = primitive.GetComponent<MeshFilter>().sharedMesh;
                Object.Destroy(primitive);
            }
            if (_material == null)
                _material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Esmalte de señalética" };
            var part = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)).transform;
            part.SetParent(parent, false);
            part.localPosition = position;
            part.localScale = size;
            part.GetComponent<MeshFilter>().sharedMesh = _cube;
            var renderer = part.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = _material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            var properties = new MaterialPropertyBlock();
            properties.SetColor("_BaseColor", color);
            renderer.SetPropertyBlock(properties);
            return part;
        }
    }
}
