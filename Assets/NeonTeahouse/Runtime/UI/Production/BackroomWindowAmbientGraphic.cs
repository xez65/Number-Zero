using UnityEngine;
using UnityEngine.UI;

namespace NeonTeahouse.UI.Production
{
    /// <summary>
    /// Renders high-fluidity 60fps+ Cyber-Chang'an exterior window animation inside the 148x130 window aperture:
    /// twinkling stars, silky diagonal shooting stars/meteors, multi-altitude hovering high-tech cyber vehicles,
    /// skyline aviation beacons, neon strip scanlines, and smoothly drifting canal water reflections.
    /// Uses continuous sub-pixel floating-point coordinates on the 3x-scaled 1920x1080 canvas so motion stays
    /// razor-smooth at native display refresh rates while keeping crisp pixel-art proportions.
    /// </summary>
    public sealed class BackroomWindowAmbientGraphic : MaskableGraphic
    {
        private struct StarSpec
        {
            public float x, y;
            public float speed, phase;
            public bool warm;
        }

        private struct MeteorSpec
        {
            public float startX, startY, endX, endY;
            public float period, activeStart, activeDuration, phaseOffset;
            public int tailSteps;
            public bool warmTint;
        }

        private struct VehicleSpec
        {
            public float laneY;
            public bool leftToRight;
            public float period, phaseOffset;
            public float bodyWidth, bodyHeight;
            public int style; // 0=cruiser, 1=spinner, 2=shuttle, 3=interceptor pair, 4=patrol skimmer
        }

        private struct BeaconSpec
        {
            public float x, y;
            public float period, phaseOffset;
            public bool cyan;
        }

        private struct RippleSpec
        {
            public float baseX, y, width;
            public float speed, phaseOffset;
            public bool cyan;
        }

        private static readonly StarSpec[] Stars =
        {
            new StarSpec { x = 18f,  y = 14f, speed = 1.9f, phase = 0.2f, warm = false },
            new StarSpec { x = 35f,  y = 11f, speed = 2.4f, phase = 1.5f, warm = true  },
            new StarSpec { x = 44f,  y = 20f, speed = 1.6f, phase = 2.8f, warm = false },
            new StarSpec { x = 64f,  y = 14f, speed = 2.1f, phase = 0.7f, warm = false },
            new StarSpec { x = 76f,  y = 19f, speed = 2.7f, phase = 3.6f, warm = true  },
            new StarSpec { x = 86f,  y = 10f, speed = 1.8f, phase = 4.9f, warm = false },
            new StarSpec { x = 105f, y = 15f, speed = 2.3f, phase = 2.1f, warm = false },
            new StarSpec { x = 114f, y = 21f, speed = 1.7f, phase = 5.2f, warm = true  },
            new StarSpec { x = 128f, y = 12f, speed = 2.5f, phase = 0.9f, warm = false },
            new StarSpec { x = 138f, y = 18f, speed = 2.0f, phase = 3.1f, warm = false },
            new StarSpec { x = 60f,  y = 27f, speed = 1.5f, phase = 1.1f, warm = false },
            new StarSpec { x = 109f, y = 29f, speed = 2.2f, phase = 4.2f, warm = true  },
        };

        // 4 staggered diagonal shooting stars across the upper starry sky (right-to-left descending)
        private static readonly MeteorSpec[] Meteors =
        {
            new MeteorSpec { startX = 143f, startY = 8f,  endX = 32f, endY = 43f, period = 5.4f, activeStart = 0.04f, activeDuration = 0.30f, phaseOffset = 0.00f, tailSteps = 18, warmTint = false },
            new MeteorSpec { startX = 120f, startY = 6f,  endX = 18f, endY = 39f, period = 6.7f, activeStart = 0.38f, activeDuration = 0.28f, phaseOffset = 0.14f, tailSteps = 16, warmTint = true  },
            new MeteorSpec { startX = 147f, startY = 14f, endX = 66f, endY = 42f, period = 4.8f, activeStart = 0.56f, activeDuration = 0.27f, phaseOffset = 0.20f, tailSteps = 15, warmTint = false },
            new MeteorSpec { startX = 96f,  startY = 7f,  endX = 6f,  endY = 37f, period = 7.6f, activeStart = 0.18f, activeDuration = 0.26f, phaseOffset = 0.42f, tailSteps = 15, warmTint = false },
        };

        // 5 parallax cyber air-traffic lanes across the Cyber-Chang'an skyline
        private static readonly VehicleSpec[] Vehicles =
        {
            new VehicleSpec { laneY = 20f, leftToRight = true,  period = 10.6f, phaseOffset = 0.34f, bodyWidth = 7f,  bodyHeight = 2f, style = 0 },
            new VehicleSpec { laneY = 32f, leftToRight = false, period = 8.2f,  phaseOffset = 0.46f, bodyWidth = 8f,  bodyHeight = 2f, style = 1 },
            new VehicleSpec { laneY = 45f, leftToRight = true,  period = 13.4f, phaseOffset = 0.68f, bodyWidth = 10f, bodyHeight = 3f, style = 2 },
            new VehicleSpec { laneY = 56f, leftToRight = false, period = 6.6f,  phaseOffset = 0.22f, bodyWidth = 5f,  bodyHeight = 2f, style = 3 },
            new VehicleSpec { laneY = 66f, leftToRight = true,  period = 14.8f, phaseOffset = 0.54f, bodyWidth = 6f,  bodyHeight = 2f, style = 4 },
        };

        // Measured tower spire tips (screen coords minus WindowX=450, WindowY=61)
        private static readonly BeaconSpec[] Beacons =
        {
            new BeaconSpec { x = 52f,  y = 18f, period = 2.4f, phaseOffset = 0.00f, cyan = false }, // Pagoda spire (502, 79)
            new BeaconSpec { x = 97f,  y = 13f, period = 1.9f, phaseOffset = 0.45f, cyan = false }, // Tall right spire (547, 74)
            new BeaconSpec { x = 121f, y = 27f, period = 2.8f, phaseOffset = 0.72f, cyan = true  }, // Mid-right skyscraper (571, 88)
            new BeaconSpec { x = 17f,  y = 18f, period = 3.1f, phaseOffset = 0.20f, cyan = true  }, // Far-left cyber tower (467, 79)
        };

        // Shimmering canal water reflection ribbons (below the stone arch bridge & eaves)
        private static readonly RippleSpec[] Ripples =
        {
            new RippleSpec { baseX = 68f,  y = 107f, width = 8f,  speed = 1.35f, phaseOffset = 0.2f, cyan = true  },
            new RippleSpec { baseX = 76f,  y = 111f, width = 10f, speed = 1.65f, phaseOffset = 1.4f, cyan = true  },
            new RippleSpec { baseX = 63f,  y = 116f, width = 7f,  speed = 1.15f, phaseOffset = 2.7f, cyan = true  },
            new RippleSpec { baseX = 72f,  y = 121f, width = 11f, speed = 1.55f, phaseOffset = 0.8f, cyan = true  },
            new RippleSpec { baseX = 48f,  y = 113f, width = 6f,  speed = 1.40f, phaseOffset = 3.5f, cyan = false },
            new RippleSpec { baseX = 44f,  y = 120f, width = 8f,  speed = 1.25f, phaseOffset = 1.9f, cyan = false },
            new RippleSpec { baseX = 108f, y = 114f, width = 7f,  speed = 1.70f, phaseOffset = 2.2f, cyan = false },
            new RippleSpec { baseX = 113f, y = 122f, width = 9f,  speed = 1.30f, phaseOffset = 4.1f, cyan = false },
            new RippleSpec { baseX = 86f,  y = 117f, width = 5f,  speed = 1.80f, phaseOffset = 5.0f, cyan = true  },
            new RippleSpec { baseX = 56f,  y = 124f, width = 9f,  speed = 1.45f, phaseOffset = 0.6f, cyan = true  },
        };

        private float phaseTime;
        private bool reducedMotion;
        public int LastVertexCount { get; private set; }

        public void SetPhase(float seconds, bool reduced, bool force)
        {
            if (!force && reduced && reducedMotion && Mathf.Approximately(phaseTime, seconds))
                return;
            phaseTime = seconds;
            reducedMotion = reduced;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();

            DrawStars(vh, phaseTime);
            DrawNeonTowerScanlines(vh, phaseTime);
            DrawBeacons(vh, phaseTime);
            DrawCanalRipples(vh, phaseTime);
            DrawVehicles(vh, phaseTime);
            if (!reducedMotion)
                DrawMeteors(vh, phaseTime);

            LastVertexCount = vh.currentVertCount;
        }

        private void DrawStars(VertexHelper vh, float t)
        {
            for (var i = 0; i < Stars.Length; i++)
            {
                var s = Stars[i];
                var wave = 0.5f + 0.5f * Mathf.Sin(t * s.speed + s.phase);
                var alpha = Mathf.Lerp(0.18f, 0.88f, wave * wave);
                var col = s.warm
                    ? new Color(0.98f, 0.90f, 0.72f, alpha)
                    : new Color(0.74f, 0.95f, 0.99f, alpha);
                AddSmoothRect(vh, s.x, s.y, 1f, 1f, col);
                if (wave > 0.72f)
                {
                    var flareT = Mathf.Clamp01((wave - 0.72f) / 0.28f);
                    var flare = new Color(col.r, col.g, col.b, alpha * 0.44f * flareT);
                    var arm = Mathf.Lerp(0.4f, 1.0f, flareT);
                    AddSmoothRect(vh, s.x - arm, s.y + 0.15f, 1f + arm * 2f, 0.7f, flare);
                    AddSmoothRect(vh, s.x + 0.15f, s.y - arm, 0.7f, 1f + arm * 2f, flare);
                }
            }
        }

        private void DrawMeteors(VertexHelper vh, float t)
        {
            for (var i = 0; i < Meteors.Length; i++)
            {
                var m = Meteors[i];
                var cycle = Mathf.Repeat(t / m.period + m.phaseOffset, 1f);
                if (cycle < m.activeStart || cycle > m.activeStart + m.activeDuration)
                    continue;

                var u = (cycle - m.activeStart) / m.activeDuration;
                var envelope = Mathf.Clamp01(Mathf.Sin(u * Mathf.PI) * 1.40f);

                var headX = Mathf.Lerp(m.startX, m.endX, u);
                var headY = Mathf.Lerp(m.startY, m.endY, u);
                var dx = m.endX - m.startX;
                var dy = m.endY - m.startY;
                var len = Mathf.Sqrt(dx * dx + dy * dy);
                if (len < 0.001f) continue;
                var dirX = dx / len;
                var dirY = dy / len;

                var headCol = m.warmTint
                    ? new Color(1.00f, 0.97f, 0.86f, 0.98f * envelope)
                    : new Color(0.94f, 1.00f, 1.00f, 0.98f * envelope);
                var glowCol = m.warmTint
                    ? new Color(0.96f, 0.78f, 0.44f, 0.48f * envelope)
                    : new Color(0.30f, 0.90f, 0.88f, 0.50f * envelope);

                // Soft glowing meteor head in native sub-pixel precision
                AddSmoothRect(vh, headX - 0.5f, headY - 0.5f, 2.2f, 1.8f, glowCol);
                AddSmoothRect(vh, headX, headY, 1.6f, 0.9f, headCol);

                // Fine 15..18-step tapered diagonal trail for buttery smooth 60fps+ streaking
                for (var step = 1; step <= m.tailSteps; step++)
                {
                    var frac = 1f - (float)step / (m.tailSteps + 1);
                    var dist = step * 1.15f;
                    var tx = headX - dirX * dist;
                    var ty = headY - dirY * dist;
                    var a = frac * frac * 0.86f * envelope;
                    if (a < 0.03f) continue;
                    var tailCol = m.warmTint
                        ? Color.Lerp(new Color(0.42f, 0.76f, 0.86f, a), new Color(0.98f, 0.84f, 0.56f, a), frac)
                        : Color.Lerp(new Color(0.22f, 0.55f, 0.78f, a), new Color(0.48f, 0.97f, 0.96f, a), frac);
                    var segW = Mathf.Lerp(0.8f, 1.65f, frac);
                    var segH = Mathf.Lerp(0.55f, 0.95f, frac);
                    AddSmoothRect(vh, tx, ty, segW, segH, tailCol);
                }
            }
        }

        private void DrawVehicles(VertexHelper vh, float t)
        {
            for (var i = 0; i < Vehicles.Length; i++)
            {
                var v = Vehicles[i];
                var u = Mathf.Repeat(t / v.period + v.phaseOffset, 1f);
                var span = FormalBackroomAmbientLoop.WindowWidth + 44f;
                var px = v.leftToRight
                    ? -22f + u * span
                    : (FormalBackroomAmbientLoop.WindowWidth + 22f) - u * span;
                // Continuous gentle hover float (zero staircase snapping!)
                var bob = Mathf.Sin(t * 2.4f + i * 1.7f) * 0.55f;
                var py = v.laneY + bob;

                DrawSingleVehicle(vh, px, py, v.bodyWidth, v.bodyHeight, v.leftToRight, v.style, t + i * 0.7f);

                if (v.style == 3)
                {
                    var wx = v.leftToRight ? px - 12f : px + 12f;
                    var wy = py - 2.8f + Mathf.Sin(t * 3.1f + 0.9f) * 0.35f;
                    DrawSingleVehicle(vh, wx, wy, 4.2f, 1.2f, v.leftToRight, 0, t + 1.3f);
                }
            }
        }

        private void DrawSingleVehicle(VertexHelper vh, float x, float y, float bw, float bh, bool leftToRight, int style, float t)
        {
            var hullCol = new Color(0.08f, 0.11f, 0.19f, 0.95f);
            var rimCol = new Color(0.22f, 0.36f, 0.48f, 0.88f);
            var cyanCol = new Color(0.32f, 0.94f, 0.91f, 0.96f);
            var amberCol = new Color(0.97f, 0.75f, 0.36f, 0.96f);
            var crimsonCol = new Color(0.96f, 0.34f, 0.38f, 0.95f);

            var dir = leftToRight ? 1f : -1f;
            var noseX = leftToRight ? x + bw - 1f : x;
            var tailX = leftToRight ? x : x + bw - 1f;

            AddSmoothRect(vh, x, y, bw, bh, hullCol);
            if (bw >= 5f)
                AddSmoothRect(vh, x + 0.9f, y, bw - 1.8f, 0.85f, rimCol);

            if (style == 2)
            {
                AddSmoothRect(vh, x + 2f, y + 1f, 2f, 0.9f, amberCol);
                AddSmoothRect(vh, x + 5f, y + 1f, 2f, 0.9f, amberCol);
                AddSmoothRect(vh, x + 1.8f, y + bh, bw - 3.6f, 0.8f, new Color(0.26f, 0.86f, 0.85f, 0.55f));
            }
            else if (style == 1)
            {
                AddSmoothRect(vh, x + 2f, y + 0.9f, bw - 4f, 0.9f, new Color(0.30f, 0.92f, 0.90f, 0.82f));
                AddSmoothRect(vh, x + 1f, y + bh, bw - 2f, 0.7f, new Color(0.26f, 0.84f, 0.86f, 0.36f));
            }
            else if (style == 4)
            {
                var strobeWave = 0.5f + 0.5f * Mathf.Sin(t * 5.6f);
                var strobeCol = Color.Lerp(amberCol, cyanCol, strobeWave);
                AddSmoothRect(vh, x + bw * 0.5f - 0.5f, y - 0.8f, 1f, 0.8f, strobeCol);
                AddSmoothRect(vh, x + 1f, y + bh, bw - 2f, 0.7f, new Color(0.26f, 0.84f, 0.86f, 0.32f));
            }
            else if (bw >= 6f)
            {
                AddSmoothRect(vh, x + (leftToRight ? bw - 3f : 2f), y + 0.1f, 1.1f, 0.8f, amberCol);
            }

            // Smooth 3-tier headlight beam
            var headLight = (style == 1 || style == 2) ? amberCol : cyanCol;
            var lightY = y + (bh > 1.3f ? 0.95f : 0.15f);
            AddSmoothRect(vh, noseX, lightY, 1f, 0.85f, headLight);
            AddSmoothRect(vh, leftToRight ? noseX + 1f : noseX - 2.2f, lightY, 2.2f, 0.8f, new Color(headLight.r, headLight.g, headLight.b, 0.44f));
            AddSmoothRect(vh, leftToRight ? noseX + 3.2f : noseX - 5.4f, lightY + 0.1f, 3.2f, 0.65f, new Color(headLight.r, headLight.g, headLight.b, 0.18f));

            // Fine smooth neon slipstream contrail (14 sub-segments)
            var tailPrimary = (style == 1 || style == 0) ? crimsonCol : cyanCol;
            AddSmoothRect(vh, tailX, lightY, 1f, 0.85f, tailPrimary);

            var trailLen = style == 1 ? 14 : (style == 3 ? 13 : 11);
            for (var s = 1; s <= trailLen; s++)
            {
                var frac = 1f - (float)s / (trailLen + 1);
                var alpha = frac * frac * 0.68f;
                if (alpha < 0.04f) continue;
                var tx = tailX - dir * (s * 0.88f);
                var segH = Mathf.Lerp(0.45f, 0.82f, frac);
                var col = new Color(tailPrimary.r, tailPrimary.g, tailPrimary.b, alpha);
                AddSmoothRect(vh, tx, lightY + (0.85f - segH) * 0.5f, 1.05f, segH, col);
            }
        }

        private void DrawBeacons(VertexHelper vh, float t)
        {
            for (var i = 0; i < Beacons.Length; i++)
            {
                var b = Beacons[i];
                var wave = 0.5f + 0.5f * Mathf.Sin((t / b.period + b.phaseOffset) * Mathf.PI * 2f);
                var pulse = Mathf.Pow(wave, 2.2f);
                var coreAlpha = Mathf.Lerp(0.26f, 0.96f, pulse);
                var core = b.cyan
                    ? new Color(0.42f, 0.96f, 0.94f, coreAlpha)
                    : new Color(0.98f, 0.34f, 0.38f, coreAlpha);
                var halo = new Color(core.r, core.g, core.b, coreAlpha * 0.36f * pulse);

                AddSmoothRect(vh, b.x, b.y, 1f, 1f, core);
                if (pulse > 0.15f)
                {
                    var spread = Mathf.Lerp(0.5f, 1.4f, pulse);
                    AddSmoothRect(vh, b.x - spread, b.y + 0.1f, 1f + spread * 2f, 0.8f, halo);
                    AddSmoothRect(vh, b.x + 0.1f, b.y - spread, 0.8f, 1f + spread * 2f, halo);
                }
            }
        }

        private void DrawNeonTowerScanlines(VertexHelper vh, float t)
        {
            var centerPulse = 0.08f + 0.14f * (0.5f + 0.5f * Mathf.Sin(t * 1.9f));
            var scanY1 = 66f + Mathf.Repeat(t * 7.5f, 22f);
            AddSmoothRect(vh, 74f, scanY1, 6f, 0.9f, new Color(0.48f, 0.98f, 0.96f, 0.34f));
            AddSmoothRect(vh, 74f, 65f, 6f, 23f, new Color(0.26f, 0.88f, 0.86f, centerPulse * 0.45f));

            var scanY2 = 36f + Mathf.Repeat(t * 5.2f + 7f, 16f);
            AddSmoothRect(vh, 24f, scanY2, 6f, 0.9f, new Color(0.48f, 0.98f, 0.96f, 0.30f));

            var amberPulse = 0.06f + 0.12f * (0.5f + 0.5f * Mathf.Sin(t * 2.6f + 1.2f));
            AddSmoothRect(vh, 113f, 35f, 11f, 5f, new Color(0.95f, 0.78f, 0.42f, amberPulse));
        }

        private void DrawCanalRipples(VertexHelper vh, float t)
        {
            for (var i = 0; i < Ripples.Length; i++)
            {
                var r = Ripples[i];
                var drift = Mathf.Sin(t * r.speed + r.phaseOffset) * 2.3f;
                var shimmer = 0.5f + 0.5f * Mathf.Sin(t * (r.speed * 1.45f) + r.phaseOffset * 1.7f);
                var alpha = Mathf.Lerp(0.10f, 0.36f, shimmer);
                var widthAnim = r.width + Mathf.Sin(t * r.speed * 1.2f + r.phaseOffset) * 1.2f;
                var col = r.cyan
                    ? new Color(0.32f, 0.88f, 0.86f, alpha)
                    : new Color(0.92f, 0.72f, 0.42f, alpha);
                AddSmoothRect(vh, r.baseX + drift, r.y, widthAnim, 0.85f, col);
            }
        }

        private static void AddSmoothRect(VertexHelper vh, float x, float y, float width, float height, Color col)
        {
            if (width <= 0.01f || height <= 0.01f || col.a <= 0.005f) return;
            var cx0 = Mathf.Max(0f, x);
            var cy0 = Mathf.Max(0f, y);
            var cx1 = Mathf.Min(FormalBackroomAmbientLoop.WindowWidth, x + width);
            var cy1 = Mathf.Min(FormalBackroomAmbientLoop.WindowHeight, y + height);
            if (cx1 <= cx0 || cy1 <= cy0) return;

            var y0 = -cy1;
            var y1 = -cy0;
            var idx = vh.currentVertCount;
            var c32 = (Color32)col;
            vh.AddVert(new Vector3(cx0, y0, 0f), c32, Vector2.zero);
            vh.AddVert(new Vector3(cx0, y1, 0f), c32, Vector2.up);
            vh.AddVert(new Vector3(cx1, y1, 0f), c32, Vector2.one);
            vh.AddVert(new Vector3(cx1, y0, 0f), c32, Vector2.right);
            vh.AddTriangle(idx, idx + 1, idx + 2);
            vh.AddTriangle(idx + 2, idx + 3, idx);
        }
    }
}
