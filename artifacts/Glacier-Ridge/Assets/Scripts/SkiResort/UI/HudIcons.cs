using System.Collections.Generic;
using UnityEngine;

namespace AlpineResort.UI
{
    /// <summary>Every pictogram the HUD needs, generated at runtime so the project ships no image assets.</summary>
    public enum HudIcon
    {
        Resort,
        Build,
        Finance,
        Stocks,
        Research,
        Mountain,
        Lift,
        Run,
        Snow,
        Groomer,
        Coin,
        Chart,
        Flask,
        Ticket,
        Staff,
        Play,
        Pause,
        Fast,
        Next,
        Plus,
        Minus,
        Close,
        Down,
        Up,
        Ski,
        House,
        Star,
        Warning,
        Check,
        Calendar,
        Bolt,
        Hammer,
        Moon,
        Food,
        Bed,
        Lamp
    }

    /// <summary>
    /// Resolves each pictogram to its baked PNG under Resources/Ui/Icons and caches the reference.
    /// If the art is missing it rasterises the shape once instead, so the HUD never loses an icon.
    /// </summary>
    public static class HudIcons
    {
        private const int MaskSize = 64;
        private const int OutputSize = 32;

        private static readonly Dictionary<HudIcon, Texture2D> Cache = new Dictionary<HudIcon, Texture2D>();
        private static readonly Dictionary<HudIcon, Texture2D> SmallCache = new Dictionary<HudIcon, Texture2D>();

        public static Texture2D Get(HudIcon icon)
        {
            return Get(icon, OutputSize);
        }

        /// <summary>IMGUI draws an image at its native size, so each icon exists at 32 px and 16 px.</summary>
        public static Texture2D Get(HudIcon icon, int target)
        {
            bool small = target < 24;
            Dictionary<HudIcon, Texture2D> cache = small ? SmallCache : Cache;
            Texture2D texture;
            if (cache.TryGetValue(icon, out texture) && texture != null)
                return texture;

            texture = UiSkin.Icon(icon, small);
            if (texture == null)
                texture = Render(icon, small ? 2 : 4, small ? OutputSize / 2 : OutputSize);
            cache[icon] = texture;
            return texture;
        }

        public static GUIContent Content(HudIcon icon, string tooltip)
        {
            return Content(icon, tooltip, OutputSize);
        }

        public static GUIContent Content(HudIcon icon, string tooltip, int target)
        {
            return new GUIContent(Get(icon, target), tooltip);
        }

        private static Texture2D Render(HudIcon icon, int downsample, int outputSize)
        {
            Mask mask = new Mask();
            switch (icon)
            {
                case HudIcon.Resort: DrawResort(mask); break;
                case HudIcon.Build: DrawHammer(mask); break;
                case HudIcon.Finance: DrawCoins(mask); break;
                case HudIcon.Stocks: DrawChart(mask); break;
                case HudIcon.Research: DrawFlask(mask); break;
                case HudIcon.Mountain: DrawMountain(mask); break;
                case HudIcon.Lift: DrawLift(mask); break;
                case HudIcon.Run: DrawRun(mask); break;
                case HudIcon.Snow: DrawSnowflake(mask); break;
                case HudIcon.Groomer: DrawGroomer(mask); break;
                case HudIcon.Coin: DrawCoin(mask); break;
                case HudIcon.Chart: DrawChart(mask); break;
                case HudIcon.Flask: DrawFlask(mask); break;
                case HudIcon.Ticket: DrawTicket(mask); break;
                case HudIcon.Staff: DrawStaff(mask); break;
                case HudIcon.Play: DrawTriangle(mask, 22f, 20f, 26f); break;
                case HudIcon.Pause: DrawPause(mask); break;
                case HudIcon.Fast: DrawFast(mask); break;
                case HudIcon.Next: DrawNext(mask); break;
                case HudIcon.Plus: DrawPlus(mask); break;
                case HudIcon.Minus: DrawMinus(mask); break;
                case HudIcon.Close: DrawClose(mask); break;
                case HudIcon.Down: DrawChevron(mask, false); break;
                case HudIcon.Up: DrawChevron(mask, true); break;
                case HudIcon.Ski: DrawSkis(mask); break;
                case HudIcon.House: DrawHouse(mask); break;
                case HudIcon.Star: DrawStar(mask); break;
                case HudIcon.Warning: DrawWarning(mask); break;
                case HudIcon.Check: DrawCheck(mask); break;
                case HudIcon.Calendar: DrawCalendar(mask); break;
                case HudIcon.Bolt: DrawBolt(mask); break;
                case HudIcon.Hammer: DrawHammer(mask); break;
                case HudIcon.Moon: DrawMoon(mask); break;
                case HudIcon.Food: DrawFood(mask); break;
                case HudIcon.Bed: DrawBed(mask); break;
                case HudIcon.Lamp: DrawLamp(mask); break;
            }
            return mask.ToTexture(icon.ToString(), downsample, outputSize);
        }

        // ---- Icon drawings (y grows upward, 64x64 canvas) ---------------------

        private static void DrawResort(Mask m)
        {
            m.FillPolygon(new[]
            {
                new Vector2(4f, 24f), new Vector2(20f, 48f), new Vector2(36f, 24f)
            });
            m.FillPolygon(new[]
            {
                new Vector2(26f, 24f), new Vector2(43f, 56f), new Vector2(60f, 24f)
            });
            m.FillRect(14f, 8f, 36f, 15f);
            m.FillRect(28f, 15f, 8f, 8f);
        }

        private static void DrawMountain(Mask m)
        {
            m.FillPolygon(new[]
            {
                new Vector2(4f, 14f), new Vector2(24f, 50f), new Vector2(44f, 14f)
            });
            m.FillPolygon(new[]
            {
                new Vector2(32f, 14f), new Vector2(46f, 40f), new Vector2(60f, 14f)
            });
            m.FillRect(4f, 10f, 56f, 4f);
        }

        private static void DrawHammer(Mask m)
        {
            m.Line(20f, 12f, 42f, 44f, 6f);
            m.FillRect(30f, 38f, 24f, 12f);
            m.FillRect(36f, 34f, 10f, 8f);
        }

        private static void DrawCoins(Mask m)
        {
            m.StrokeCircle(24f, 22f, 14f, 5f);
            m.StrokeCircle(38f, 34f, 14f, 5f);
            m.FillRect(22f, 20f, 4f, 8f);
            m.FillRect(36f, 32f, 4f, 8f);
        }

        private static void DrawCoin(Mask m)
        {
            m.StrokeCircle(32f, 32f, 22f, 5f);
            m.Line(32f, 44f, 32f, 20f, 5f);
            m.Line(26f, 38f, 38f, 38f, 4f);
            m.Line(26f, 26f, 38f, 26f, 4f);
        }

        private static void DrawChart(Mask m)
        {
            m.Line(8f, 10f, 8f, 54f, 4f);
            m.Line(8f, 10f, 56f, 10f, 4f);
            m.Line(14f, 22f, 26f, 32f, 4f);
            m.Line(26f, 32f, 36f, 24f, 4f);
            m.Line(36f, 24f, 52f, 44f, 4f);
            m.FillCircle(52f, 44f, 4.5f);
        }

        private static void DrawFlask(Mask m)
        {
            m.FillRect(27f, 40f, 10f, 14f);
            m.FillPolygon(new[]
            {
                new Vector2(20f, 12f), new Vector2(44f, 12f), new Vector2(38f, 40f), new Vector2(26f, 40f)
            });
            m.Line(18f, 11f, 46f, 11f, 5f);
            m.FillCircle(30f, 22f, 3f);
            m.FillCircle(37f, 28f, 2.2f);
        }

        private static void DrawLift(Mask m)
        {
            m.Line(18f, 8f, 18f, 56f, 4f);
            m.Line(18f, 50f, 50f, 30f, 3f);
            m.Line(18f, 30f, 50f, 50f, 3f);
            m.FillRect(38f, 24f, 12f, 8f);
            m.Line(44f, 32f, 44f, 40f, 3f);
        }

        private static void DrawRun(Mask m)
        {
            m.Line(38f, 56f, 26f, 40f, 10f);
            m.Line(26f, 40f, 40f, 24f, 10f);
            m.Line(40f, 24f, 24f, 8f, 10f);
        }

        private static void DrawSnowflake(Mask m)
        {
            m.Line(32f, 8f, 32f, 56f, 4f);
            m.Line(11f, 20f, 53f, 44f, 4f);
            m.Line(11f, 44f, 53f, 20f, 4f);
            m.Line(32f, 52f, 40f, 58f, 3f);
            m.Line(32f, 52f, 24f, 58f, 3f);
            m.Line(32f, 12f, 40f, 6f, 3f);
            m.Line(32f, 12f, 24f, 6f, 3f);
        }

        private static void DrawMoon(Mask m)
        {
            m.StrokeCircle(30f, 36f, 18f, 6f);
            m.FillCircle(52f, 48f, 3.5f);
            m.FillCircle(14f, 52f, 2.5f);
            m.FillCircle(18f, 14f, 2f);
        }

        private static void DrawFood(Mask m)
        {
            // Fork on the left, knife on the right.
            m.FillRect(17f, 8f, 5f, 48f);
            m.FillRect(11f, 38f, 4f, 18f);
            m.FillRect(23f, 38f, 4f, 18f);
            m.FillRect(11f, 52f, 16f, 4f);
            m.FillPolygon(new[]
            {
                new Vector2(38f, 8f), new Vector2(44f, 8f), new Vector2(52f, 34f), new Vector2(44f, 56f), new Vector2(38f, 52f)
            });
        }

        private static void DrawBed(Mask m)
        {
            m.FillRect(8f, 42f, 6f, 14f);
            m.FillRect(8f, 20f, 48f, 8f);
            m.FillRect(8f, 8f, 5f, 16f);
            m.FillRect(51f, 8f, 5f, 16f);
            m.FillRect(15f, 28f, 14f, 8f);
            m.FillRect(31f, 28f, 22f, 8f);
        }

        private static void DrawLamp(Mask m)
        {
            m.FillRect(30f, 6f, 5f, 34f);
            m.FillRect(22f, 4f, 21f, 4f);
            m.FillPolygon(new[]
            {
                new Vector2(20f, 40f), new Vector2(45f, 40f), new Vector2(39f, 54f), new Vector2(26f, 54f)
            });
            m.Line(16f, 58f, 12f, 62f, 3f);
            m.Line(32f, 58f, 32f, 63f, 3f);
            m.Line(49f, 58f, 53f, 62f, 3f);
        }

        private static void DrawGroomer(Mask m)
        {
            m.FillRect(16f, 24f, 28f, 18f);
            m.FillRect(26f, 38f, 14f, 10f);
            m.FillCircle(22f, 20f, 5f);
            m.FillCircle(38f, 20f, 5f);
            m.Line(12f, 14f, 50f, 14f, 5f);
        }

        private static void DrawTicket(Mask m)
        {
            m.FillRect(10f, 20f, 44f, 24f);
            m.FillCircle(10f, 32f, 5f);
            m.FillCircle(54f, 32f, 5f);
            m.Line(22f, 46f, 34f, 46f, 3f);
        }

        private static void DrawStaff(Mask m)
        {
            m.FillCircle(24f, 40f, 8f);
            m.FillCircle(42f, 44f, 6.5f);
            m.FillPolygon(new[]
            {
                new Vector2(10f, 14f), new Vector2(38f, 14f), new Vector2(34f, 30f), new Vector2(14f, 30f)
            });
            m.FillPolygon(new[]
            {
                new Vector2(32f, 16f), new Vector2(52f, 16f), new Vector2(50f, 36f), new Vector2(34f, 36f)
            });
        }

        private static void DrawTriangle(Mask m, float cx, float cy, float half)
        {
            m.FillPolygon(new[]
            {
                new Vector2(cx - half * 0.75f, cy - half),
                new Vector2(cx - half * 0.75f, cy + half),
                new Vector2(cx + half, cy)
            });
        }

        private static void DrawPause(Mask m)
        {
            m.FillRect(20f, 14f, 8f, 36f);
            m.FillRect(36f, 14f, 8f, 36f);
        }

        private static void DrawFast(Mask m)
        {
            DrawTriangle(m, 26f, 32f, 16f);
            DrawTriangle(m, 44f, 32f, 16f);
        }

        private static void DrawNext(Mask m)
        {
            DrawTriangle(m, 26f, 32f, 18f);
            m.FillRect(44f, 14f, 7f, 36f);
        }

        private static void DrawPlus(Mask m)
        {
            m.FillRect(28f, 12f, 8f, 40f);
            m.FillRect(12f, 28f, 40f, 8f);
        }

        private static void DrawMinus(Mask m)
        {
            m.FillRect(12f, 28f, 40f, 8f);
        }

        private static void DrawClose(Mask m)
        {
            m.Line(18f, 18f, 46f, 46f, 8f);
            m.Line(18f, 46f, 46f, 18f, 8f);
        }

        private static void DrawChevron(Mask m, bool up)
        {
            if (up)
            {
                m.Line(14f, 24f, 32f, 42f, 7f);
                m.Line(32f, 42f, 50f, 24f, 7f);
            }
            else
            {
                m.Line(14f, 40f, 32f, 22f, 7f);
                m.Line(32f, 22f, 50f, 40f, 7f);
            }
        }

        private static void DrawSkis(Mask m)
        {
            m.Line(18f, 8f, 30f, 56f, 6f);
            m.Line(34f, 8f, 46f, 56f, 6f);
        }

        private static void DrawHouse(Mask m)
        {
            m.FillPolygon(new[]
            {
                new Vector2(10f, 32f), new Vector2(32f, 54f), new Vector2(54f, 32f)
            });
            m.FillRect(16f, 8f, 32f, 25f);
            m.FillRect(28f, 8f, 8f, 14f);
        }

        private static void DrawStar(Mask m)
        {
            Vector2[] points = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float angle = -Mathf.PI * 0.5f + i * Mathf.PI / 5f;
                float radius = i % 2 == 0 ? 26f : 11f;
                points[i] = new Vector2(32f + Mathf.Cos(angle) * radius, 32f + Mathf.Sin(angle) * radius);
            }
            m.FillPolygon(points);
        }

        private static void DrawWarning(Mask m)
        {
            m.FillPolygon(new[]
            {
                new Vector2(32f, 56f), new Vector2(58f, 10f), new Vector2(6f, 10f)
            });
            // Cut the exclamation back out of the triangle.
            m.EraseRect(29f, 22f, 6f, 22f);
            m.EraseCircle(32f, 17f, 3.4f);
        }

        private static void DrawCheck(Mask m)
        {
            m.Line(12f, 32f, 26f, 18f, 7f);
            m.Line(26f, 18f, 52f, 46f, 7f);
        }

        private static void DrawCalendar(Mask m)
        {
            m.FillRect(10f, 10f, 44f, 38f);
            m.FillRect(16f, 46f, 6f, 10f);
            m.FillRect(42f, 46f, 6f, 10f);
            m.EraseRect(15f, 38f, 34f, 4f);
            m.EraseRect(21f, 22f, 6f, 6f);
            m.EraseRect(31f, 22f, 6f, 6f);
        }

        private static void DrawBolt(Mask m)
        {
            m.FillPolygon(new[]
            {
                new Vector2(36f, 58f), new Vector2(18f, 32f), new Vector2(30f, 32f),
                new Vector2(26f, 6f), new Vector2(46f, 36f), new Vector2(34f, 36f)
            });
        }

        // ---- Rasterisation ----------------------------------------------------

        private sealed class Mask
        {
            public const int Size = MaskSize;
            public readonly float[] Alpha = new float[MaskSize * MaskSize];

            public void Blend(int x, int y, float alpha)
            {
                if (x < 0 || y < 0 || x >= Size || y >= Size || alpha <= 0f)
                    return;
                int index = y * Size + x;
                if (alpha > Alpha[index])
                    Alpha[index] = Mathf.Clamp01(alpha);
            }

            public void Erase(int x, int y)
            {
                if (x < 0 || y < 0 || x >= Size || y >= Size)
                    return;
                Alpha[y * Size + x] = 0f;
            }

            public void FillRect(float x, float y, float width, float height)
            {
                int x0 = Mathf.FloorToInt(x);
                int y0 = Mathf.FloorToInt(y);
                int x1 = Mathf.CeilToInt(x + width);
                int y1 = Mathf.CeilToInt(y + height);
                for (int py = y0; py < y1; py++)
                {
                    for (int px = x0; px < x1; px++)
                    {
                        // 2x2 coverage keeps the small faces from stair-stepping.
                        float coverage = 0f;
                        for (int sy = 0; sy < 2; sy++)
                        {
                            for (int sx = 0; sx < 2; sx++)
                            {
                                float fx = px + (sx + 0.5f) * 0.5f;
                                float fy = py + (sy + 0.5f) * 0.5f;
                                if (fx >= x && fx <= x + width && fy >= y && fy <= y + height)
                                    coverage += 0.25f;
                            }
                        }
                        Blend(px, py, coverage);
                    }
                }
            }

            public void EraseRect(float x, float y, float width, float height)
            {
                int x0 = Mathf.Max(0, Mathf.FloorToInt(x));
                int y0 = Mathf.Max(0, Mathf.FloorToInt(y));
                int x1 = Mathf.Min(Size, Mathf.CeilToInt(x + width));
                int y1 = Mathf.Min(Size, Mathf.CeilToInt(y + height));
                for (int py = y0; py < y1; py++)
                {
                    for (int px = x0; px < x1; px++)
                    {
                        float fx = px + 0.5f;
                        float fy = py + 0.5f;
                        if (fx >= x && fx <= x + width && fy >= y && fy <= y + height)
                            Erase(px, py);
                    }
                }
            }

            public void FillCircle(float cx, float cy, float radius)
            {
                for (int y = 0; y < Size; y++)
                {
                    for (int x = 0; x < Size; x++)
                    {
                        float dx = x + 0.5f - cx;
                        float dy = y + 0.5f - cy;
                        float distance = Mathf.Sqrt(dx * dx + dy * dy);
                        Blend(x, y, Mathf.Clamp01(radius - distance + 0.5f));
                    }
                }
            }

            public void StrokeCircle(float cx, float cy, float radius, float width)
            {
                for (int y = 0; y < Size; y++)
                {
                    for (int x = 0; x < Size; x++)
                    {
                        float dx = x + 0.5f - cx;
                        float dy = y + 0.5f - cy;
                        float distance = Mathf.Sqrt(dx * dx + dy * dy);
                        float edge = Mathf.Abs(distance - radius);
                        Blend(x, y, Mathf.Clamp01(width * 0.5f - edge + 0.5f));
                    }
                }
            }

            public void EraseCircle(float cx, float cy, float radius)
            {
                for (int y = 0; y < Size; y++)
                {
                    for (int x = 0; x < Size; x++)
                    {
                        float dx = x + 0.5f - cx;
                        float dy = y + 0.5f - cy;
                        if (Mathf.Sqrt(dx * dx + dy * dy) <= radius)
                            Erase(x, y);
                    }
                }
            }

            public void Line(float x0, float y0, float x1, float y1, float width)
            {
                float dx = x1 - x0;
                float dy = y1 - y0;
                float lengthSquared = dx * dx + dy * dy;
                float half = width * 0.5f;
                int minX = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(x0, x1) - half - 1f));
                int maxX = Mathf.Min(Size - 1, Mathf.CeilToInt(Mathf.Max(x0, x1) + half + 1f));
                int minY = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(y0, y1) - half - 1f));
                int maxY = Mathf.Min(Size - 1, Mathf.CeilToInt(Mathf.Max(y0, y1) + half + 1f));
                for (int y = minY; y <= maxY; y++)
                {
                    for (int x = minX; x <= maxX; x++)
                    {
                        float px = x + 0.5f;
                        float py = y + 0.5f;
                        float t = lengthSquared < 0.0001f ? 0f : Mathf.Clamp01(((px - x0) * dx + (py - y0) * dy) / lengthSquared);
                        float cx = x0 + dx * t;
                        float cy = y0 + dy * t;
                        float distance = Mathf.Sqrt((px - cx) * (px - cx) + (py - cy) * (py - cy));
                        Blend(x, y, Mathf.Clamp01(half - distance + 0.5f));
                    }
                }
            }

            public void FillPolygon(Vector2[] points)
            {
                if (points == null || points.Length < 3)
                    return;
                for (int y = 0; y < Size; y++)
                {
                    for (int x = 0; x < Size; x++)
                    {
                        float coverage = 0f;
                        for (int sy = 0; sy < 2; sy++)
                        {
                            for (int sx = 0; sx < 2; sx++)
                            {
                                float px = x + (sx + 0.5f) * 0.5f;
                                float py = y + (sy + 0.5f) * 0.5f;
                                if (Inside(points, px, py))
                                    coverage += 0.25f;
                            }
                        }
                        Blend(x, y, coverage);
                    }
                }
            }

            private static bool Inside(Vector2[] points, float x, float y)
            {
                bool inside = false;
                for (int i = 0, j = points.Length - 1; i < points.Length; j = i++)
                {
                    Vector2 a = points[i];
                    Vector2 b = points[j];
                    if ((a.y > y) != (b.y > y) && x < (b.x - a.x) * (y - a.y) / (b.y - a.y) + a.x)
                        inside = !inside;
                }
                return inside;
            }

            public Texture2D ToTexture(string name, int factor, int outputSize)
            {
                Texture2D texture = new Texture2D(outputSize, outputSize, TextureFormat.RGBA32, false);
                texture.name = name;
                texture.filterMode = FilterMode.Bilinear;
                texture.wrapMode = TextureWrapMode.Clamp;
                texture.hideFlags = HideFlags.HideAndDontSave;
                Color32[] pixels = new Color32[outputSize * outputSize];
                for (int y = 0; y < outputSize; y++)
                {
                    for (int x = 0; x < outputSize; x++)
                    {
                        float total = 0f;
                        for (int sy = 0; sy < factor; sy++)
                            for (int sx = 0; sx < factor; sx++)
                                total += Alpha[(y * factor + sy) * Size + x * factor + sx];
                        float alpha = total / (factor * factor);
                        pixels[y * outputSize + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                    }
                }
                texture.SetPixels32(pixels);
                texture.Apply(false, false);
                return texture;
            }
        }
    }
}
