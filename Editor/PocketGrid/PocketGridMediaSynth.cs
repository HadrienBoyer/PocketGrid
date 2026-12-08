#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using PocketGrid.Data;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace PocketGrid.Editor
{
    /// <summary>
    /// Procedural pixel-art sprite painter, WAV chiptune/3D SFX synthesizer,
    /// URP material builder, and ParticleSystem VFX prefab generator for PocketGrid cartridges.
    /// Zero external asset dependencies.
    /// </summary>
    internal static class PocketGridMediaSynth
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        private static readonly int SmoothnessId = Shader.PropertyToID("_Smoothness");
        private static readonly int MetallicId = Shader.PropertyToID("_Metallic");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly int SurfaceId = Shader.PropertyToID("_Surface");
        private static readonly int AlphaClipId = Shader.PropertyToID("_AlphaClip");
        private static readonly int CutoffId = Shader.PropertyToID("_Cutoff");
        private static readonly int BlendId = Shader.PropertyToID("_Blend");
        private static readonly int SrcBlendId = Shader.PropertyToID("_SrcBlend");
        private static readonly int DstBlendId = Shader.PropertyToID("_DstBlend");
        private static readonly int ZWriteId = Shader.PropertyToID("_ZWrite");

        public static void EnsureFolder(string path)
        {
            string current = "Assets";
            string[] segments = path.Split('/');
            for (int i = 1; i < segments.Length; i++)
            {
                string next = current + "/" + segments[i];
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(current, segments[i]);
                current = next;
            }
        }

        /// <summary>
        /// Writes a crisp 16x16 pixel-art PNG (upscaled cleanly to 64x64) from a 16-row ASCII map.
        /// '.' is transparent.
        /// </summary>
        public static void WritePixelArtPng(string path, string[] rows, Dictionary<char, Color32> palette, int scale = 4)
        {
            int h = rows.Length;
            int w = h > 0 ? rows[0].Length : 16;
            int outW = w * scale;
            int outH = h * scale;

            var tex = new Texture2D(outW, outH, TextureFormat.RGBA32, false);
            var pixels = new Color32[outW * outH];
            var clear = new Color32(0, 0, 0, 0);

            for (int y = 0; y < h; y++)
            {
                string row = rows[y];
                for (int x = 0; x < w; x++)
                {
                    char c = x < row.Length ? row[x] : '.';
                    Color32 col = c != '.' && palette.TryGetValue(c, out var mapped) ? mapped : clear;
                    int flippedY = h - 1 - y;
                    for (int sy = 0; sy < scale; sy++)
                    {
                        for (int sx = 0; sx < scale; sx++)
                        {
                            int px = x * scale + sx;
                            int py = flippedY * scale + sy;
                            pixels[py * outW + px] = col;
                        }
                    }
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }

        public static Texture2D ImportPointTexture(string path, bool alphaIsTransparency = true, bool repeat = false)
        {
            if (AssetImporter.GetAtPath(path) is TextureImporter imp)
            {
                imp.textureType = TextureImporterType.Default;
                imp.filterMode = FilterMode.Point;
                imp.mipmapEnabled = false;
                imp.alphaIsTransparency = alphaIsTransparency;
                imp.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        public static void WriteCartridgeThumbnail(string path, Color32 bg, Color32 gridLine, Color32 accent, bool is3D, bool isBanana)
        {
            const int w = 256;
            const int h = 144;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var px = new Color32[w * h];

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Color32 col = bg;
                    if (!is3D)
                    {
                        bool grid = (x % 20 == 0 || y % 20 == 0);
                        if (grid) col = gridLine;
                        // Stone/Jungle border frame with inner highlight
                        bool border = x < 16 || x >= w - 16 || y < 14 || y >= h - 14;
                        if (border)
                        {
                            bool brickSeam = (y % 12 == 0) || ((x + (y / 12) * 10) % 20 == 0);
                            if (isBanana)
                                col = brickSeam ? new Color32(28, 68, 38, 255) : new Color32(48, 108, 56, 255);
                            else
                                col = brickSeam ? new Color32(36, 44, 52, 255) : new Color32(68, 78, 92, 255);
                        }
                    }
                    else
                    {
                        // Deep atmospheric gradient + warm torchlight + isometric floor
                        float ny = y / (float)h;
                        col = Color32.Lerp(new Color32(16, 18, 28, 255), new Color32(32, 26, 38, 255), ny);

                        int dx = x - w / 2;
                        int dy = y - (h / 2 - 8);
                        int isoX = dx + dy * 2;
                        int isoY = dy * 2 - dx;
                        if (Mathf.Abs(isoX) < 168 && Mathf.Abs(isoY) < 140)
                        {
                            bool checker = (((isoX + 400) / 26) + ((isoY + 400) / 26)) % 2 == 0;
                            col = checker ? new Color32(58, 66, 80, 255) : new Color32(44, 52, 64, 255);
                        }

                        // Warm flickering torch glow halos on left & right walls
                        float dTorchL = Vector2.Distance(new Vector2(x, y), new Vector2(54, 104));
                        float dTorchR = Vector2.Distance(new Vector2(x, y), new Vector2(202, 104));
                        float glow = Mathf.Clamp01(1f - dTorchL / 62f) * 0.45f + Mathf.Clamp01(1f - dTorchR / 62f) * 0.45f;
                        if (glow > 0.01f)
                        {
                            col = Color32.Lerp(col, new Color32(255, 138, 52, 255), Mathf.Clamp01(glow));
                        }
                    }
                    px[y * w + x] = col;
                }
            }

            if (isBanana)
            {
                // Golden target pads
                DrawRect(px, w, h, 174, 86, 26, 26, new Color32(255, 206, 46, 255));
                DrawRect(px, w, h, 179, 91, 16, 16, new Color32(196, 136, 24, 255));
                DrawRect(px, w, h, 174, 34, 26, 26, new Color32(255, 206, 46, 255));
                DrawRect(px, w, h, 179, 39, 16, 16, new Color32(196, 136, 24, 255));

                // Banana crates (wooden frame + bright yellow banana emblem)
                DrawCrate(px, w, h, 118, 82);
                DrawCrate(px, w, h, 128, 36);

                // Monkey hero
                DrawRect(px, w, h, 56, 56, 28, 28, new Color32(142, 84, 42, 255));
                DrawRect(px, w, h, 62, 62, 16, 14, new Color32(236, 194, 144, 255));
                DrawRect(px, w, h, 65, 70, 3, 3, new Color32(24, 20, 18, 255));
                DrawRect(px, w, h, 72, 70, 3, 3, new Color32(24, 20, 18, 255));
            }
            else if (is3D)
            {
                // 3D Carved Stone Pillars (with top + side shading)
                DrawIsoBlock(px, w, h, 42, 92, 24, 28, new Color32(106, 118, 136, 255), new Color32(66, 74, 88, 255));
                DrawIsoBlock(px, w, h, 190, 92, 24, 28, new Color32(106, 118, 136, 255), new Color32(66, 74, 88, 255));
                // Torch flames
                DrawRect(px, w, h, 50, 118, 8, 10, new Color32(255, 198, 62, 255));
                DrawRect(px, w, h, 198, 118, 8, 10, new Color32(255, 198, 62, 255));

                // 3D Knight + Glowing Sword
                DrawIsoBlock(px, w, h, 108, 48, 32, 36, accent, new Color32(168, 64, 34, 255));
                DrawRect(px, w, h, 115, 72, 18, 8, new Color32(245, 245, 250, 255));
                DrawRect(px, w, h, 142, 62, 18, 5, new Color32(215, 240, 255, 255));

                // 3D Slime & Glowing Portal
                DrawIsoBlock(px, w, h, 58, 44, 24, 20, new Color32(240, 78, 88, 255), new Color32(162, 38, 46, 255));
                DrawRect(px, w, h, 64, 54, 4, 4, new Color32(255, 255, 255, 255));
                DrawRect(px, w, h, 72, 54, 4, 4, new Color32(255, 255, 255, 255));
                DrawIsoBlock(px, w, h, 174, 44, 26, 26, new Color32(64, 224, 248, 255), new Color32(28, 134, 172, 255));
            }
            else
            {
                // 2D Retro Hero with shield & sword
                DrawRect(px, w, h, 108, 54, 32, 32, accent);
                DrawRect(px, w, h, 114, 68, 20, 10, new Color32(248, 236, 204, 255));
                DrawRect(px, w, h, 118, 72, 4, 4, new Color32(20, 26, 24, 255));
                DrawRect(px, w, h, 126, 72, 4, 4, new Color32(20, 26, 24, 255));
                DrawRect(px, w, h, 142, 64, 16, 5, new Color32(230, 242, 255, 255));

                // 2D Slime
                DrawRect(px, w, h, 46, 82, 26, 22, new Color32(238, 74, 84, 255));
                DrawRect(px, w, h, 52, 92, 4, 4, new Color32(255, 255, 255, 255));
                DrawRect(px, w, h, 62, 92, 4, 4, new Color32(255, 255, 255, 255));

                // Golden Key
                DrawRect(px, w, h, 52, 34, 12, 12, new Color32(255, 214, 58, 255));
                DrawRect(px, w, h, 64, 38, 14, 4, new Color32(255, 214, 58, 255));

                // Locked Treasure Chest
                DrawRect(px, w, h, 178, 82, 28, 22, new Color32(196, 124, 44, 255));
                DrawRect(px, w, h, 178, 91, 28, 4, new Color32(255, 214, 58, 255));
                DrawRect(px, w, h, 189, 88, 6, 8, new Color32(255, 232, 120, 255));

                // Glowing Exit Portal
                DrawRect(px, w, h, 180, 30, 24, 24, new Color32(58, 216, 242, 255));
                DrawRect(px, w, h, 186, 36, 12, 12, new Color32(210, 250, 255, 255));
            }

            // Crisp cartridge corner accents
            DrawRect(px, w, h, 0, 0, w, 3, accent);
            DrawRect(px, w, h, 0, h - 3, w, 3, accent);

            tex.SetPixels32(px);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }

        private static void DrawCrate(Color32[] px, int w, int h, int x, int y)
        {
            DrawRect(px, w, h, x, y, 28, 28, new Color32(168, 108, 42, 255));
            DrawRect(px, w, h, x + 3, y + 3, 22, 22, new Color32(214, 154, 68, 255));
            DrawRect(px, w, h, x + 8, y + 9, 12, 10, new Color32(255, 228, 56, 255));
        }

        private static void DrawIsoBlock(Color32[] px, int w, int h, int x, int y, int bw, int bh, Color32 topCol, Color32 sideCol)
        {
            DrawRect(px, w, h, x, y, bw, bh, sideCol);
            DrawRect(px, w, h, x, y + bh - (bh / 3), bw, bh / 3, topCol);
        }

        private static void DrawRect(Color32[] px, int w, int h, int rx, int ry, int rw, int rh, Color32 col)
        {
            for (int y = Mathf.Max(0, ry); y < Mathf.Min(h, ry + rh); y++)
                for (int x = Mathf.Max(0, rx); x < Mathf.Min(w, rx + rw); x++)
                    px[y * w + x] = col;
        }

        public static Material CreateUnlitCutoutMaterial(string path, Texture2D tex, Color tint)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Unlit/Transparent Cutout");
            if (shader == null) shader = Shader.Find("Standard");

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = shader;
            }

            mat.SetColor(BaseColorId, tint);
            if (tex != null)
            {
                mat.SetTexture(BaseMapId, tex);
                mat.mainTexture = tex;
            }
            if (mat.HasProperty(AlphaClipId)) mat.SetFloat(AlphaClipId, 1f);
            if (mat.HasProperty(CutoffId)) mat.SetFloat(CutoffId, 0.35f);
            mat.EnableKeyword("_ALPHATEST_ON");
            EditorUtility.SetDirty(mat);
            return mat;
        }

        public static Material CreateLitMaterial(string path, Color color, float smoothness = 0.25f, float metallic = 0f, Color? emission = null, Texture2D map = null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = shader;
            }

            mat.SetColor(BaseColorId, color);
            mat.color = color;
            if (mat.HasProperty(SmoothnessId)) mat.SetFloat(SmoothnessId, smoothness);
            if (mat.HasProperty(MetallicId)) mat.SetFloat(MetallicId, metallic);
            if (map != null)
            {
                mat.SetTexture(BaseMapId, map);
                mat.mainTexture = map;
            }
            if (emission.HasValue && emission.Value.maxColorComponent > 0.001f)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor(EmissionColorId, emission.Value);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        public static Material CreateParticleMaterial(string path, Color tint, bool additive = true)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) shader = Shader.Find("Particles/Standard Unlit");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = shader;
            }

            mat.SetColor(BaseColorId, tint);
            if (mat.HasProperty(SurfaceId)) mat.SetFloat(SurfaceId, 1f);
            if (mat.HasProperty(BlendId)) mat.SetFloat(BlendId, additive ? 2f : 0f);
            if (mat.HasProperty(SrcBlendId)) mat.SetFloat(SrcBlendId, (float)BlendMode.SrcAlpha);
            if (mat.HasProperty(DstBlendId)) mat.SetFloat(DstBlendId, (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            if (mat.HasProperty(ZWriteId)) mat.SetFloat(ZWriteId, 0f);
            mat.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        public static ParticleSystem CreateBurstVfxPrefab(string path, Material mat, Color startColor, int burstCount, float speed, float size, float lifetime, bool gravity)
        {
            var go = new GameObject(Path.GetFileNameWithoutExtension(path));
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = true;
            main.loop = false;
            main.duration = lifetime + 0.1f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.65f, lifetime);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.5f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size);
            main.startColor = startColor;
            main.gravityModifier = gravity ? 1.4f : 0f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)burstCount) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.25f;

            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));

            var rend = go.GetComponent<ParticleSystemRenderer>();
            rend.sharedMaterial = mat;
            rend.renderMode = ParticleSystemRenderMode.Billboard;

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, path);
            UnityEngine.Object.DestroyImmediate(go);
            return saved != null ? saved.GetComponent<ParticleSystem>() : null;
        }

        public static void WriteWav(string path, float durationSeconds, Func<float, float, float> sampleFunc)
        {
            const int sampleRate = 44100;
            int count = Mathf.Max(1, Mathf.RoundToInt(sampleRate * durationSeconds));
            byte[] pcm = new byte[count * 2];

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)sampleRate;
                float s = Mathf.Clamp(sampleFunc(t, durationSeconds), -1f, 1f);
                short v = (short)Mathf.RoundToInt(s * 32767f);
                pcm[i * 2] = (byte)(v & 0xFF);
                pcm[i * 2 + 1] = (byte)((v >> 8) & 0xFF);
            }

            using var fs = new FileStream(path, FileMode.Create, FileAccess.Write);
            using var bw = new BinaryWriter(fs);
            bw.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            bw.Write(36 + pcm.Length);
            bw.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
            bw.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
            bw.Write(16);
            bw.Write((short)1);
            bw.Write((short)1);
            bw.Write(sampleRate);
            bw.Write(sampleRate * 2);
            bw.Write((short)2);
            bw.Write((short)16);
            bw.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            bw.Write(pcm.Length);
            bw.Write(pcm);
        }

        public static float SquareWave(float phase) => Mathf.Sin(phase) >= 0f ? 1f : -1f;
        public static float TriangleWave(float phase) => Mathf.Asin(Mathf.Sin(phase)) * (2f / Mathf.PI);

        public static AudioCueSO CreateAudioCue(string path, AudioClip clip, float minVol = 0.85f, float maxVol = 1f, float minPitch = 0.94f, float maxPitch = 1.06f)
        {
            var cue = GetOrCreateAsset<AudioCueSO>(path);
            cue.clips = clip != null ? new[] { clip } : Array.Empty<AudioClip>();
            cue.volumeRange = new Vector2(minVol, maxVol);
            cue.pitchRange = new Vector2(minPitch, maxPitch);
            cue.spatialBlend = 0.15f;
            EditorUtility.SetDirty(cue);
            return cue;
        }

        public static FeedbackCueSO CreateFeedbackCue(string path, AudioCueSO audio, ParticleSystem vfx, Color color, bool punch, float punchStrength, float shake)
        {
            var cue = GetOrCreateAsset<FeedbackCueSO>(path);
            cue.audioCue = audio;
            cue.particlePrefab = vfx;
            cue.overrideParticleColor = true;
            cue.particleColor = color;
            cue.punchTargetScale = punch;
            cue.punchStrength = punchStrength;
            cue.punchDuration = 0.16f;
            cue.cameraShakeIntensity = shake;
            EditorUtility.SetDirty(cue);
            return cue;
        }

        public static T GetOrCreateAsset<T>(string path) where T : ScriptableObject
        {
            T existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;
            T created = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(created, path);
            return created;
        }

        public static T GetOrCreateIdentified<T>(string path) where T : IdentifiedAsset
        {
            T asset = GetOrCreateAsset<T>(path);
            asset.EnsureId();
            return asset;
        }

        public static GameObject CreatePrimitiveChild(Transform parent, string name, PrimitiveType type, Vector3 localPos, Vector3 localScale, Material mat, bool keepCollider = false)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            if (!keepCollider)
            {
                var col = go.GetComponent<Collider>();
                if (col != null) UnityEngine.Object.DestroyImmediate(col);
            }
            var r = go.GetComponent<MeshRenderer>();
            if (r != null && mat != null) r.sharedMaterial = mat;
            return go;
        }

        public static GameObject CreateFlat2DQuadChild(Transform parent, string name, Material mat, float size = 1.9f, float yOffset = 0.08f)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            var col = go.GetComponent<Collider>();
            if (col != null) UnityEngine.Object.DestroyImmediate(col);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, yOffset, 0f);
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            go.transform.localScale = new Vector3(size, size, 1f);
            var r = go.GetComponent<MeshRenderer>();
            if (r != null)
            {
                r.sharedMaterial = mat;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            return go;
        }

        public static GameObject SavePrefabAndDestroy(GameObject go, string path)
        {
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            UnityEngine.Object.DestroyImmediate(go);
            return prefab;
        }

        public const string SoundbankFolder = "Assets/PocketGrid/AudioLibrary";

        /// <summary>
        /// Generates 12 rich, ready-to-use retro & 3D game SFX WAV clips in Assets/PocketGrid/AudioLibrary
        /// so beginners can audition real waveforms and assign them to any Feedback Cue in 1 click!
        /// </summary>
        public static List<AudioClip> EnsureDefaultSoundbank(bool forceRegenerate = false)
        {
            EnsureFolder(SoundbankFolder);
            bool wroteAny = false;

            void Gen(string fileName, float dur, Func<float, float, float> fn)
            {
                string path = $"{SoundbankFolder}/{fileName}";
                if (forceRegenerate || !File.Exists(path))
                {
                    WriteWav(path, dur, fn);
                    wroteAny = true;
                }
            }

            // 1. Coin Sparkle (bright 2-note chime)
            Gen("SFX_CoinSparkle.wav", 0.24f, (t, d) =>
            {
                float freq = t < 0.075f ? 987.77f : 1318.51f;
                float env = Mathf.Exp(-t * 11f);
                return (SquareWave(2f * Mathf.PI * freq * t) * 0.45f + Mathf.Sin(2f * Mathf.PI * freq * 2f * t) * 0.35f) * env * 0.7f;
            });

            // 2. Power-Up Arpeggio (rising 4-note major chord)
            Gen("SFX_PowerUpArp.wav", 0.44f, (t, d) =>
            {
                float[] notes = { 523.25f, 659.25f, 783.99f, 1046.50f };
                int idx = Mathf.Clamp((int)(t / (d / notes.Length)), 0, notes.Length - 1);
                float env = Mathf.Clamp01(1f - t / d) * Mathf.Clamp01(t * 60f);
                return (TriangleWave(2f * Mathf.PI * notes[idx] * t) * 0.65f + SquareWave(2f * Mathf.PI * notes[idx] * t) * 0.25f) * env * 0.75f;
            });

            // 3. Laser Zap (sci-fi descending pitch)
            Gen("SFX_LaserZap.wav", 0.22f, (t, d) =>
            {
                float n = t / d;
                float freq = Mathf.Lerp(1450f, 190f, n * n);
                float env = (1f - n);
                return SquareWave(2f * Mathf.PI * freq * t * (1f - n * 0.35f)) * env * 0.55f;
            });

            // 4. Heavy Explosion (sub drop + crunch noise)
            Gen("SFX_HeavyExplosion.wav", 0.48f, (t, d) =>
            {
                float n = t / d;
                float sub = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(120f, 34f, n) * t);
                float noise = Mathf.Sin(t * 14231f) * Mathf.Cos(t * 7919f);
                float env = Mathf.Exp(-t * 6.5f);
                return (sub * 0.65f + noise * 0.55f) * env * 0.85f;
            });

            // 5. Jump Boing (bouncy cartoon spring)
            Gen("SFX_JumpBoing.wav", 0.26f, (t, d) =>
            {
                float n = t / d;
                float freq = Mathf.Lerp(210f, 640f, Mathf.Sqrt(n)) + Mathf.Sin(t * 48f) * 28f;
                float env = (1f - n * 0.85f) * Mathf.Clamp01(t * 80f);
                return TriangleWave(2f * Mathf.PI * freq * t) * env * 0.8f;
            });

            // 6. Sword Crit (high metallic slash + punch)
            Gen("SFX_SwordCrit.wav", 0.25f, (t, d) =>
            {
                float n = t / d;
                float ring = Mathf.Sin(2f * Mathf.PI * 1680f * t) * 0.45f + Mathf.Sin(2f * Mathf.PI * 2520f * t) * 0.3f;
                float punch = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(280f, 90f, n) * t) * 0.5f;
                float env = Mathf.Exp(-t * 14f);
                return (ring + punch) * env * 0.8f;
            });

            // 7. Magic Portal (shimmering dual-sine swirl)
            Gen("SFX_MagicPortal.wav", 0.52f, (t, d) =>
            {
                float n = t / d;
                float vib = Mathf.Sin(t * 24f) * 18f;
                float s1 = Mathf.Sin(2f * Mathf.PI * (440f + n * 220f + vib) * t);
                float s2 = Mathf.Sin(2f * Mathf.PI * (659.25f + n * 330f - vib) * t);
                float env = Mathf.Sin(n * Mathf.PI);
                return (s1 * 0.5f + s2 * 0.5f) * env * 0.72f;
            });

            // 8. Chest Fanfare (4-note Zelda-style treasure chord)
            Gen("SFX_ChestFanfare.wav", 0.56f, (t, d) =>
            {
                float[] notes = { 587.33f, 659.25f, 783.99f, 1174.66f };
                int idx = Mathf.Clamp((int)(t / (d / notes.Length)), 0, notes.Length - 1);
                float env = idx == 3 ? Mathf.Exp(-(t - 0.42f) * 5f) : 1f;
                return (TriangleWave(2f * Mathf.PI * notes[idx] * t) * 0.6f + SquareWave(2f * Mathf.PI * notes[idx] * t) * 0.28f) * Mathf.Clamp01(env) * 0.75f;
            });

            // 9. Error Buzz (retro double locked buzz)
            Gen("SFX_ErrorBuzz.wav", 0.28f, (t, d) =>
            {
                bool gap = t > 0.11f && t < 0.15f;
                if (gap) return 0f;
                float freq = t < 0.13f ? 155f : 128f;
                float env = 1f - (t / d) * 0.4f;
                return SquareWave(2f * Mathf.PI * freq * t) * env * 0.48f;
            });

            // 10. UI Click (crisp tactile button pop)
            Gen("SFX_UiClick.wav", 0.07f, (t, d) =>
            {
                float n = t / d;
                float freq = Mathf.Lerp(920f, 420f, n);
                float env = Mathf.Exp(-t * 55f);
                return TriangleWave(2f * Mathf.PI * freq * t) * env * 0.75f;
            });

            // 11. Footstep Stone (soft percussive dungeon step)
            Gen("SFX_FootstepStone.wav", 0.09f, (t, d) =>
            {
                float thud = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(160f, 65f, t / d) * t);
                float grit = Mathf.Sin(t * 9871f) * 0.35f;
                float env = Mathf.Exp(-t * 42f);
                return (thud * 0.7f + grit) * env * 0.65f;
            });

            // 12. Victory Jingle (5-note celebratory fanfare)
            Gen("SFX_VictoryJingle.wav", 0.72f, (t, d) =>
            {
                float[] notes = { 523.25f, 659.25f, 783.99f, 1046.50f, 1318.51f };
                int idx = Mathf.Clamp((int)(t / (d / notes.Length)), 0, notes.Length - 1);
                float env = Mathf.Clamp01(1f - (t / d) * 0.65f) * Mathf.Clamp01(t * 50f);
                return (SquareWave(2f * Mathf.PI * notes[idx] * t) * 0.38f + TriangleWave(2f * Mathf.PI * notes[idx] * t) * 0.55f) * env * 0.75f;
            });

            if (wroteAny)
                AssetDatabase.Refresh();

            return LoadSoundbankClips();
        }

        public static List<AudioClip> LoadSoundbankClips()
        {
            var result = new List<AudioClip>();
            if (!AssetDatabase.IsValidFolder(SoundbankFolder)) return result;

            string[] guids = AssetDatabase.FindAssets("t:AudioClip", new[] { SoundbankFolder });
            for (int i = 0; i < guids.Length; i++)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(guids[i]));
                if (clip != null) result.Add(clip);
            }
            result.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            return result;
        }
    }
}
#endif
