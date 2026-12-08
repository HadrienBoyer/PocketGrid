#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using TappyTale.GameEditor.Data;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace TappyTale.PocketGrid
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
                        if (x % 24 == 0 || y % 24 == 0) col = gridLine;
                        if (x < 18 || x > w - 19 || y < 14 || y > h - 15) col = isBanana ? new Color32(42, 92, 52, 255) : new Color32(58, 66, 78, 255);
                    }
                    else
                    {
                        // Isometric diamond floor pattern
                        int dx = x - w / 2;
                        int dy = y - h / 2;
                        int isoX = dx + dy * 2;
                        int isoY = dy * 2 - dx;
                        if (Mathf.Abs(isoX) < 150 && Mathf.Abs(isoY) < 150)
                        {
                            bool checker = (((isoX + 400) / 28) + ((isoY + 400) / 28)) % 2 == 0;
                            col = checker ? new Color32(52, 62, 72, 255) : new Color32(42, 50, 60, 255);
                        }
                    }
                    px[y * w + x] = col;
                }
            }

            // Draw chunky central emblem blocks
            DrawRect(px, w, h, 114, 58, 28, 28, accent);
            DrawRect(px, w, h, 120, 64, 16, 16, new Color32(255, 255, 255, 255));
            DrawRect(px, w, h, 64, 82, 22, 22, isBanana ? new Color32(255, 222, 56, 255) : new Color32(236, 78, 86, 255));
            DrawRect(px, w, h, 174, 82, 22, 22, new Color32(255, 200, 52, 255));
            DrawRect(px, w, h, 174, 34, 22, 22, new Color32(68, 222, 240, 255));

            tex.SetPixels32(px);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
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
    }
}
#endif
