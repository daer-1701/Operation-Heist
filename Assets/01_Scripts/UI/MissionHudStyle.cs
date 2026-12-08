using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace OperationHeist.UI
{
    /// <summary>
    /// Shared presentation tokens for Operation Heist UI.
    /// Visual language mirrors the approved Alan Wake 2–style bocetos (condensed caps, sparse plates, sage accent).
    /// </summary>
    public static class MissionHudStyle
    {
        public static readonly Color Paper = new(.894f, .894f, .878f);
        public static readonly Color PaperDim = new(.894f, .894f, .878f, .62f);
        public static readonly Color Muted = new(.44f, .447f, .44f);
        public static readonly Color Sage = new(.639f, .694f, .659f);
        public static readonly Color Amber = Sage;
        public static readonly Color Danger = new(.745f, .424f, .431f);
        public static readonly Color Panel = new(.04f, .04f, .04f, .72f);
        public static readonly Color PanelSoft = new(.09f, .09f, .09f, .68f);
        public static readonly Color Overlay = new(0f, 0f, 0f, .78f);
        public static readonly Color Ink = new(.03f, .03f, .03f, .94f);
        public static readonly Color Line = new(.86f, .86f, .85f, .35f);
        public static readonly Color KeyBg = new(.90f, .90f, .886f);
        public static readonly Color KeyFg = new(.06f, .06f, .06f);

        public static readonly Vector2 TopLeft = new(0f, 1f);
        public static readonly Vector2 TopRight = Vector2.one;
        public static readonly Vector2 BottomLeft = Vector2.zero;
        public static readonly Vector2 BottomRight = new(1f, 0f);
        public static readonly Vector2 Center = new(.5f, .5f);
        public static readonly Vector2 TopCenter = new(.5f, 1f);
        public static readonly Vector2 BottomCenter = new(.5f, 0f);

        static Font _font;
        static Sprite _white;
        static Sprite _ring;
        static Sprite _disc;
        static Sprite _solidCircle;
        static Sprite _softPanel;
        static Sprite _vignette;
        static Sprite _iconUse;
        static Sprite _iconPickup;
        static Sprite _iconDrop;
        static Texture2D _menuDesk;

        public static Font ResolveFont()
        {
            if (_font != null) return _font;
            var installed = new HashSet<string>(Font.GetOSInstalledFontNames());
            foreach (var name in new[]
                     {
                         "Bahnschrift Condensed",
                         "Bahnschrift SemiBold Condensed",
                         "Bahnschrift",
                         "Arial Narrow",
                         "Franklin Gothic Medium Cond"
                     })
            {
                if (!installed.Contains(name)) continue;
                _font = Font.CreateDynamicFontFromOSFont(name, 64);
                if (_font != null) return _font;
            }

            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return _font;
        }

        public static Sprite WhiteSprite()
        {
            if (_white != null) return _white;
            var tex = Texture2D.whiteTexture;
            _white = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(.5f, .5f), 100f);
            return _white;
        }

        /// <summary>Original cinematic desk backdrop for title/campaign layers (Resources/UI).</summary>
        public static Texture2D MenuDeskTexture()
        {
            if (_menuDesk != null) return _menuDesk;
            _menuDesk = Resources.Load<Texture2D>("UI/OH_MainMenuDesk");
            return _menuDesk;
        }

        public static Sprite RingSprite()
        {
            if (_ring != null) return _ring;
            _ring = BuildCircleSprite("OH_UiRing", fillAlpha: 0f, rimStart: .82f, rimEnd: .98f);
            return _ring;
        }

        public static Sprite DiscSprite()
        {
            if (_disc != null) return _disc;
            _disc = BuildCircleSprite("OH_UiDisc", fillAlpha: .72f, rimStart: .88f, rimEnd: 1f);
            return _disc;
        }

        public static Sprite SolidCircleSprite()
        {
            if (_solidCircle != null) return _solidCircle;
            _solidCircle = BuildCircleSprite("OH_UiSolidCircle", fillAlpha: 1f, rimStart: 1f, rimEnd: 1f);
            return _solidCircle;
        }

        public static Sprite IconUse() => _iconUse ??= BuildActionIcon("OH_IconUse", DrawUseIcon);
        public static Sprite IconPickup() => _iconPickup ??= BuildActionIcon("OH_IconPickup", DrawPickupIcon);
        public static Sprite IconDrop() => _iconDrop ??= BuildActionIcon("OH_IconDrop", DrawDropIcon);

        static Sprite BuildActionIcon(string name, System.Action<Texture2D, int> paint)
        {
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.ARGB32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                name = name
            };
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                tex.SetPixel(x, y, Color.clear);
            paint(tex, size);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(.5f, .5f), 100f);
        }

        static void Set(Texture2D tex, int x, int y, float a = 1f)
        {
            if (x < 0 || y < 0 || x >= tex.width || y >= tex.height) return;
            tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
        }

        static void DrawUseIcon(Texture2D tex, int size)
        {
            // Terminal / use: rounded screen with a tap pointer.
            for (int x = 18; x <= 46; x++)
            for (int y = 28; y <= 46; y++)
                if (x == 18 || x == 46 || y == 28 || y == 46) Set(tex, x, y);
            for (int x = 22; x <= 42; x++)
            for (int y = 32; y <= 42; y++)
                Set(tex, x, y, .35f);
            for (int i = 0; i < 10; i++)
            {
                Set(tex, 34 + i / 3, 26 - i);
                Set(tex, 35 + i / 3, 26 - i);
            }
            Set(tex, 34, 16); Set(tex, 35, 16); Set(tex, 36, 16);
        }

        static void DrawPickupIcon(Texture2D tex, int size)
        {
            // Open hand / grab silhouette.
            for (int y = 18; y <= 40; y++)
            for (int x = 24; x <= 40; x++)
            {
                float cx = 32f, cy = 30f;
                float n = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy) * .7f);
                if (n < 11f) Set(tex, x, y, n > 9f ? 1f : .25f);
            }
            for (int f = 0; f < 4; f++)
            {
                int fx = 22 + f * 6;
                for (int y = 40; y <= 50; y++)
                {
                    Set(tex, fx, y);
                    Set(tex, fx + 1, y);
                }
            }
        }

        static void DrawDropIcon(Texture2D tex, int size)
        {
            // Down arrow into a tray = release / drop.
            for (int y = 18; y <= 34; y++)
            {
                Set(tex, 31, y); Set(tex, 32, y); Set(tex, 33, y);
            }
            for (int i = 0; i < 8; i++)
            {
                Set(tex, 32 - i, 34 + i / 2);
                Set(tex, 32 + i, 34 + i / 2);
            }
            for (int x = 18; x <= 46; x++)
            {
                Set(tex, x, 48);
                Set(tex, x, 49);
            }
            Set(tex, 18, 47); Set(tex, 46, 47);
        }

        public static Sprite SoftPanelSprite()
        {
            if (_softPanel != null) return _softPanel;
            const int size = 64;
            const int radius = 10;
            var tex = new Texture2D(size, size, TextureFormat.ARGB32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                name = "OH_UiSoftPanel"
            };
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float ax = Mathf.Min(x, size - 1 - x);
                float ay = Mathf.Min(y, size - 1 - y);
                float a = 1f;
                if (ax < radius && ay < radius)
                {
                    float dx = radius - ax;
                    float dy = radius - ay;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    a = Mathf.Clamp01(1f - (d - radius + 1f));
                }
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            tex.Apply(false, false);
            _softPanel = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(.5f, .5f), 100f,
                0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
            return _softPanel;
        }

        public static Sprite VignetteSprite()
        {
            if (_vignette != null) return _vignette;
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.ARGB32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                name = "OH_UiVignette"
            };
            float c = (size - 1) * .5f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float nx = Mathf.Abs(x - c) / c;
                float ny = Mathf.Abs(y - c) / c;
                float edge = Mathf.Max(nx, ny);
                float a = Mathf.Clamp01((edge - .35f) / .65f);
                a = a * a;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            tex.Apply(false, true);
            _vignette = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(.5f, .5f), 100f);
            return _vignette;
        }

        static Sprite BuildCircleSprite(string name, float fillAlpha, float rimStart, float rimEnd)
        {
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.ARGB32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                name = name
            };
            float c = (size - 1) * .5f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float n = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c;
                float a = 0f;
                if (n <= rimStart) a = fillAlpha;
                else if (n <= rimEnd) a = Mathf.Lerp(1f, 0f, (n - rimStart) / Mathf.Max(.001f, rimEnd - rimStart));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(.5f, .5f), 100f);
        }

        public static Image SoftPlate(Transform parent, string name, Vector2 anchor, Vector2 offset, Vector2 size,
            Color color, bool raycast = false)
        {
            var image = Plate(parent, name, anchor, offset, size, color, raycast);
            image.sprite = SoftPanelSprite();
            image.type = Image.Type.Sliced;
            return image;
        }

        public static Text Label(Transform parent, string name, Font font, Vector2 anchor, Vector2 offset,
            Vector2 size, int fontSize, Color color, TextAnchor alignment, string content = "",
            bool softOutline = true)
        {
            var label = new GameObject(name, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            var rect = label.rectTransform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = offset;
            rect.sizeDelta = size;
            label.font = font ?? ResolveFont();
            label.fontSize = fontSize;
            label.color = color;
            label.alignment = alignment;
            label.raycastTarget = false;
            label.text = content;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            if (softOutline)
            {
                var outline = label.gameObject.AddComponent<Outline>();
                outline.effectColor = new Color(0f, 0f, 0f, .55f);
                outline.effectDistance = new Vector2(1f, -1f);
            }

            return label;
        }

        public static Image Plate(Transform parent, string name, Vector2 anchor, Vector2 offset, Vector2 size,
            Color color, bool raycast = false)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            var rect = image.rectTransform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = offset;
            rect.sizeDelta = size;
            image.sprite = WhiteSprite();
            image.color = color;
            image.raycastTarget = raycast;
            return image;
        }

        public static Image KeyBadge(Transform parent, string key, Vector2 anchor, Vector2 offset, float height = 24f)
        {
            var font = ResolveFont();
            float width = Mathf.Max(height, 10f + key.Length * height * .42f);
            var plate = Plate(parent, "Key_" + key, anchor, offset, new Vector2(width, height), KeyBg);
            var label = Label(plate.transform, "Label", font, Center, Vector2.zero, new Vector2(width, height),
                Mathf.RoundToInt(height * .62f), KeyFg, TextAnchor.MiddleCenter, key, softOutline: false);
            label.fontStyle = FontStyle.Bold;
            return plate;
        }

        public static string Clock(int seconds) => $"{seconds / 60:00}:{seconds % 60:00}";

        public static string Roman(int number) => number switch
        {
            1 => "I",
            2 => "II",
            3 => "III",
            4 => "IV",
            5 => "V",
            _ => number.ToString()
        };
    }
}
