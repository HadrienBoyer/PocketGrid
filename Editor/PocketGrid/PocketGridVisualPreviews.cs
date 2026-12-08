#if UNITY_EDITOR
using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace PocketGrid.Editor
{
    /// <summary>
    /// Interactive miniature 3D viewport tile ("case 3D") for inspecting 3D props,
    /// characters, and live simulated ParticleSystem VFX right inside UI Toolkit —
    /// replacing plain text ObjectFields with a real draggable 3D preview!
    /// </summary>
    public sealed class Interactive3DPreviewTile : VisualElement
    {
        private readonly string badgeText;
        private readonly Type acceptedType;
        private readonly Action<UnityEngine.Object> onAssetChanged;

        private readonly Label nameLabel;
        private readonly IMGUIContainer viewport;
        private readonly Button burstBtn;

        private PreviewRenderUtility previewUtility;
        private UnityEngine.Object targetAsset;
        private GameObject previewInstance;
        private ParticleSystem[] previewParticles;
        private Bounds previewBounds = new Bounds(Vector3.zero, Vector3.one);

        private Vector2 orbitAngles = new Vector2(-28f, 22f);
        private float particleSimTime;
        private bool autoSpin = true;
        private bool isDragging;
        private Vector2 lastPointerPos;
        private int pickerControlId;
        private IVisualElementScheduledItem animSchedule;

        public Interactive3DPreviewTile(
            string badge,
            UnityEngine.Object initialAsset,
            Type assetType,
            Action<UnityEngine.Object> onChanged,
            float viewportHeight = 124f)
        {
            badgeText = badge;
            acceptedType = assetType ?? typeof(GameObject);
            onAssetChanged = onChanged;

            AddToClassList("pg-preview-tile");

            // Header bar: badge + micro actions
            var header = new VisualElement();
            header.AddToClassList("pg-preview-tile-header");

            header.Add(StudioBrand.Label(badgeText, "pg-preview-badge", StudioBrand.Mono));

            var btnRow = new VisualElement();
            btnRow.style.flexDirection = FlexDirection.Row;
            btnRow.style.alignItems = Align.Center;

            burstBtn = new Button(ReplayParticles)
            {
                text = "▶ Burst",
                tooltip = "Replay this 3D particle burst"
            };
            burstBtn.AddToClassList("pg-preview-mini-btn");
            burstBtn.style.display = DisplayStyle.None;
            btnRow.Add(burstBtn);

            var spinBtn = new Button(() =>
            {
                autoSpin = !autoSpin;
                viewport?.MarkDirtyRepaint();
            })
            {
                text = "↻",
                tooltip = "Toggle gentle 360° turntable spin (or drag inside the 3D box!)"
            };
            spinBtn.AddToClassList("pg-preview-mini-btn");
            btnRow.Add(spinBtn);

            var pickBtn = new Button(OpenObjectPicker)
            {
                text = "Pick",
                tooltip = $"Choose a different {acceptedType.Name} (or drag & drop one onto this 3D box!)"
            };
            pickBtn.AddToClassList("pg-preview-mini-btn");
            btnRow.Add(pickBtn);

            header.Add(btnRow);
            Add(header);

            // Live 3D viewport via PreviewRenderUtility
            viewport = new IMGUIContainer(OnRender3DGUI);
            viewport.AddToClassList("pg-preview-3d-viewport");
            viewport.style.height = viewportHeight;
            Add(viewport);

            // Footer: asset name + orbit hint
            var footer = new VisualElement();
            footer.AddToClassList("pg-preview-tile-footer");
            nameLabel = StudioBrand.Label("None (Drag or Pick)", "pg-preview-name", StudioBrand.Mono);
            footer.Add(nameLabel);
            Add(footer);

            // Drag-to-orbit camera controls
            viewport.RegisterCallback<PointerDownEvent>(evt =>
            {
                if (evt.button != 0) return;
                isDragging = true;
                autoSpin = false;
                lastPointerPos = evt.position;
                viewport.CapturePointer(evt.pointerId);
                evt.StopPropagation();
            });
            viewport.RegisterCallback<PointerMoveEvent>(evt =>
            {
                if (!isDragging) return;
                Vector2 delta = (Vector2)evt.position - lastPointerPos;
                lastPointerPos = evt.position;
                orbitAngles.x += delta.x * 0.85f;
                orbitAngles.y = Mathf.Clamp(orbitAngles.y + delta.y * 0.65f, -65f, 75f);
                viewport.MarkDirtyRepaint();
                evt.StopPropagation();
            });
            viewport.RegisterCallback<PointerUpEvent>(evt =>
            {
                if (!isDragging) return;
                isDragging = false;
                if (viewport.HasPointerCapture(evt.pointerId))
                    viewport.ReleasePointer(evt.pointerId);
            });

            // Drag & Drop new 3D asset / particle prefab directly onto the tile
            RegisterCallback<DragUpdatedEvent>(evt =>
            {
                if (ExtractDroppedAsset() != null)
                {
                    DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
                    AddToClassList("pg-preview-tile-drop");
                    evt.StopPropagation();
                }
            });
            RegisterCallback<DragLeaveEvent>(_ => RemoveFromClassList("pg-preview-tile-drop"));
            RegisterCallback<DragPerformEvent>(evt =>
            {
                RemoveFromClassList("pg-preview-tile-drop");
                var dropped = ExtractDroppedAsset();
                if (dropped != null)
                {
                    DragAndDrop.AcceptDrag();
                    SetAsset(dropped, notify: true);
                    evt.StopPropagation();
                }
            });

            RegisterCallback<AttachToPanelEvent>(_ => StartAnimationLoop());
            RegisterCallback<DetachFromPanelEvent>(_ => CleanupResources());

            SetAsset(initialAsset, notify: false);
        }

        public void SetAsset(UnityEngine.Object asset, bool notify)
        {
            targetAsset = asset;
            nameLabel.text = asset != null ? asset.name : "Empty — Drop or Pick";
            RebuildPreviewInstance();
            viewport.MarkDirtyRepaint();
            if (notify) onAssetChanged?.Invoke(asset);
        }

        private UnityEngine.Object ExtractDroppedAsset()
        {
            var refs = DragAndDrop.objectReferences;
            if (refs == null || refs.Length == 0) return null;
            foreach (var obj in refs)
            {
                if (obj == null) continue;
                if (acceptedType.IsAssignableFrom(obj.GetType())) return obj;
                if (acceptedType == typeof(ParticleSystem) && obj is GameObject go && go.GetComponentInChildren<ParticleSystem>() != null)
                    return go.GetComponentInChildren<ParticleSystem>();
            }
            return null;
        }

        private void OpenObjectPicker()
        {
            pickerControlId = GUIUtility.GetControlID(FocusType.Passive) + 9173;
            EditorGUIUtility.ShowObjectPicker<UnityEngine.Object>(targetAsset, false, "", pickerControlId);
        }

        private void ReplayParticles()
        {
            particleSimTime = 0f;
            if (previewParticles != null)
            {
                for (int i = 0; i < previewParticles.Length; i++)
                {
                    if (previewParticles[i] == null) continue;
                    previewParticles[i].Clear(true);
                    previewParticles[i].Simulate(0.05f, true, true);
                }
            }
            viewport.MarkDirtyRepaint();
        }

        private void StartAnimationLoop()
        {
            animSchedule?.Pause();
            animSchedule = schedule.Execute(() =>
            {
                bool needsRepaint = false;
                if (previewParticles != null && previewParticles.Length > 0)
                {
                    particleSimTime += 0.045f;
                    if (particleSimTime > 1.8f)
                    {
                        particleSimTime = 0f;
                        for (int i = 0; i < previewParticles.Length; i++)
                            previewParticles[i]?.Clear(true);
                    }
                    for (int i = 0; i < previewParticles.Length; i++)
                        previewParticles[i]?.Simulate(particleSimTime, true, true);
                    needsRepaint = true;
                }

                if (autoSpin && previewInstance != null && !isDragging)
                {
                    orbitAngles.x = (orbitAngles.x + 1.15f) % 360f;
                    needsRepaint = true;
                }

                if (needsRepaint) viewport.MarkDirtyRepaint();
            }).Every(45);
        }

        private void EnsurePreviewUtility()
        {
            if (previewUtility != null) return;
            previewUtility = new PreviewRenderUtility();
            previewUtility.cameraFieldOfView = 32f;
            previewUtility.camera.clearFlags = CameraClearFlags.SolidColor;
            previewUtility.camera.backgroundColor = new Color(0.075f, 0.11f, 0.095f, 1f);
            previewUtility.camera.nearClipPlane = 0.05f;
            previewUtility.camera.farClipPlane = 100f;

            previewUtility.lights[0].intensity = 1.35f;
            previewUtility.lights[0].transform.rotation = Quaternion.Euler(42f, 38f, 0f);
            previewUtility.lights[0].color = new Color(1f, 0.96f, 0.90f);

            previewUtility.lights[1].intensity = 0.65f;
            previewUtility.lights[1].transform.rotation = Quaternion.Euler(-20f, -130f, 0f);
            previewUtility.lights[1].color = new Color(0.65f, 0.85f, 1f);

            previewUtility.ambientColor = new Color(0.32f, 0.36f, 0.34f, 1f);
        }

        private void RebuildPreviewInstance()
        {
            if (previewInstance != null)
            {
                UnityEngine.Object.DestroyImmediate(previewInstance);
                previewInstance = null;
            }
            previewParticles = null;
            burstBtn.style.display = DisplayStyle.None;

            GameObject sourceGo = targetAsset as GameObject;
            if (sourceGo == null && targetAsset is Component comp)
                sourceGo = comp.gameObject;
            if (sourceGo == null) return;

            EnsurePreviewUtility();

            previewInstance = UnityEngine.Object.Instantiate(sourceGo);
            previewInstance.hideFlags = HideFlags.HideAndDontSave;
            previewInstance.transform.position = Vector3.zero;
            previewInstance.transform.rotation = Quaternion.identity;

            // Disable gameplay scripts inside preview scene so nothing executes
            foreach (var mb in previewInstance.GetComponentsInChildren<MonoBehaviour>(true))
                if (mb != null) mb.enabled = false;

            previewUtility.AddSingleGO(previewInstance);

            previewParticles = previewInstance.GetComponentsInChildren<ParticleSystem>(true);
            if (previewParticles != null && previewParticles.Length > 0)
            {
                burstBtn.style.display = DisplayStyle.Flex;
                particleSimTime = 0.35f;
                for (int i = 0; i < previewParticles.Length; i++)
                    previewParticles[i].Simulate(particleSimTime, true, true);
                previewBounds = new Bounds(Vector3.zero, new Vector3(2.2f, 2.2f, 2.2f));
            }
            else
            {
                var renderers = previewInstance.GetComponentsInChildren<Renderer>(true);
                if (renderers.Length > 0)
                {
                    previewBounds = renderers[0].bounds;
                    for (int i = 1; i < renderers.Length; i++)
                        previewBounds.Encapsulate(renderers[i].bounds);
                }
                else
                {
                    previewBounds = new Bounds(Vector3.zero, Vector3.one);
                }
            }
        }

        private void OnRender3DGUI()
        {
            // Listen for Unity Object Picker selection
            if (pickerControlId != 0 && Event.current.commandName == "ObjectSelectorUpdated" &&
                EditorGUIUtility.GetObjectPickerControlID() == pickerControlId)
            {
                var picked = EditorGUIUtility.GetObjectPickerObject();
                if (picked == null || acceptedType.IsAssignableFrom(picked.GetType()))
                {
                    SetAsset(picked, notify: true);
                }
                else if (acceptedType == typeof(ParticleSystem) && picked is GameObject go &&
                         go.GetComponentInChildren<ParticleSystem>() != null)
                {
                    SetAsset(go.GetComponentInChildren<ParticleSystem>(), notify: true);
                }
            }

            Rect r = viewport.contentRect;
            if (r.width < 8f || r.height < 8f) return;

            if (previewInstance == null)
            {
                EditorGUI.DrawRect(r, new Color(0.08f, 0.11f, 0.10f, 1f));
                var style = new GUIStyle(EditorStyles.centeredGreyMiniLabel)
                {
                    wordWrap = true,
                    normal = { textColor = new Color(0.65f, 0.74f, 0.69f) }
                };
                GUI.Label(r, "Drag 3D Prefab / VFX here\nor click Pick", style);
                return;
            }

            if (Event.current.type != EventType.Repaint) return;

            EnsurePreviewUtility();

            float radius = Mathf.Max(0.45f, previewBounds.extents.magnitude);
            float dist = radius * 3.1f;
            Quaternion rot = Quaternion.Euler(orbitAngles.y, orbitAngles.x, 0f);
            Vector3 camPos = previewBounds.center + rot * (Vector3.back * dist);

            previewUtility.camera.transform.position = camPos;
            previewUtility.camera.transform.LookAt(previewBounds.center);

            previewUtility.BeginPreview(r, GUIStyle.none);
            previewUtility.camera.Render();
            Texture tex = previewUtility.EndPreview();
            GUI.DrawTexture(r, tex, ScaleMode.StretchToFill, false);
        }

        private void CleanupResources()
        {
            animSchedule?.Pause();
            if (previewInstance != null)
            {
                UnityEngine.Object.DestroyImmediate(previewInstance);
                previewInstance = null;
            }
            if (previewUtility != null)
            {
                previewUtility.Cleanup();
                previewUtility = null;
            }
        }
    }

    /// <summary>
    /// Crisp 2D Sprite / Texture / 2D Prefab visual preview tile ("case 2D")
    /// replacing plain ObjectFields with a real visual swatch + Drag & Drop + Pick!
    /// </summary>
    public sealed class SpriteTexturePreviewTile : VisualElement
    {
        private readonly Type acceptedType;
        private readonly Action<UnityEngine.Object> onAssetChanged;
        private readonly Image previewImage;
        private readonly Label emptyLabel;
        private readonly Label nameLabel;
        private readonly IMGUIContainer pickerListener;

        private UnityEngine.Object targetAsset;
        private int pickerControlId;

        public SpriteTexturePreviewTile(
            string badge,
            UnityEngine.Object initialAsset,
            Type assetType,
            Action<UnityEngine.Object> onChanged,
            float previewHeight = 124f)
        {
            acceptedType = assetType ?? typeof(GameObject);
            onAssetChanged = onChanged;

            AddToClassList("pg-preview-tile");

            var header = new VisualElement();
            header.AddToClassList("pg-preview-tile-header");
            var badgeLbl = StudioBrand.Label(badge, "pg-preview-badge", StudioBrand.Mono);
            badgeLbl.AddToClassList("pg-preview-badge-2d");
            header.Add(badgeLbl);

            var pickBtn = new Button(OpenObjectPicker)
            {
                text = "Pick",
                tooltip = "Choose a 2D Prefab / Sprite / Texture (or drag & drop onto this box!)"
            };
            pickBtn.AddToClassList("pg-preview-mini-btn");
            header.Add(pickBtn);
            Add(header);

            var stage = new VisualElement();
            stage.AddToClassList("pg-preview-2d-stage");
            stage.style.height = previewHeight;

            previewImage = new Image { scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore };
            previewImage.style.width = Length.Percent(84);
            previewImage.style.height = Length.Percent(84);
            stage.Add(previewImage);

            emptyLabel = StudioBrand.Label("Drag 2D Sprite / Prefab here", "pg-beginner-hint");
            emptyLabel.style.unityTextAlign = TextAnchor.MiddleCenter;
            stage.Add(emptyLabel);

            // Invisible 1px IMGUI listener for ObjectPicker command events
            pickerListener = new IMGUIContainer(() =>
            {
                if (pickerControlId != 0 && Event.current.commandName == "ObjectSelectorUpdated" &&
                    EditorGUIUtility.GetObjectPickerControlID() == pickerControlId)
                {
                    var picked = EditorGUIUtility.GetObjectPickerObject();
                    if (picked == null || acceptedType.IsAssignableFrom(picked.GetType()))
                        SetAsset(picked, notify: true);
                }
            });
            pickerListener.style.position = Position.Absolute;
            pickerListener.style.width = 1;
            pickerListener.style.height = 1;
            stage.Add(pickerListener);

            Add(stage);

            var footer = new VisualElement();
            footer.AddToClassList("pg-preview-tile-footer");
            nameLabel = StudioBrand.Label("Empty — Drop or Pick", "pg-preview-name", StudioBrand.Mono);
            footer.Add(nameLabel);
            Add(footer);

            RegisterCallback<DragUpdatedEvent>(evt =>
            {
                if (ExtractDroppedAsset() != null)
                {
                    DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
                    AddToClassList("pg-preview-tile-drop");
                    evt.StopPropagation();
                }
            });
            RegisterCallback<DragLeaveEvent>(_ => RemoveFromClassList("pg-preview-tile-drop"));
            RegisterCallback<DragPerformEvent>(evt =>
            {
                RemoveFromClassList("pg-preview-tile-drop");
                var dropped = ExtractDroppedAsset();
                if (dropped != null)
                {
                    DragAndDrop.AcceptDrag();
                    SetAsset(dropped, notify: true);
                    evt.StopPropagation();
                }
            });

            SetAsset(initialAsset, notify: false);
        }

        public void SetAsset(UnityEngine.Object asset, bool notify)
        {
            targetAsset = asset;
            nameLabel.text = asset != null ? asset.name : "Empty — Drop or Pick";
            Texture tex = ExtractPreviewTexture(asset);
            previewImage.image = tex;
            previewImage.style.display = tex != null ? DisplayStyle.Flex : DisplayStyle.None;
            emptyLabel.style.display = tex == null ? DisplayStyle.Flex : DisplayStyle.None;

            if (asset != null && tex == null)
            {
                // AssetPreview can load asynchronously; retry shortly
                schedule.Execute(() =>
                {
                    Texture delayed = ExtractPreviewTexture(targetAsset);
                    if (delayed != null)
                    {
                        previewImage.image = delayed;
                        previewImage.style.display = DisplayStyle.Flex;
                        emptyLabel.style.display = DisplayStyle.None;
                    }
                }).ExecuteLater(180);
            }

            if (notify) onAssetChanged?.Invoke(asset);
        }

        private UnityEngine.Object ExtractDroppedAsset()
        {
            var refs = DragAndDrop.objectReferences;
            if (refs == null || refs.Length == 0) return null;
            foreach (var obj in refs)
            {
                if (obj != null && acceptedType.IsAssignableFrom(obj.GetType())) return obj;
            }
            return null;
        }

        private void OpenObjectPicker()
        {
            pickerControlId = GUIUtility.GetControlID(FocusType.Passive) + 8123;
            EditorGUIUtility.ShowObjectPicker<UnityEngine.Object>(targetAsset, false, "", pickerControlId);
        }

        private static Texture ExtractPreviewTexture(UnityEngine.Object asset)
        {
            if (asset == null) return null;
            if (asset is Texture2D t2d) return t2d;
            if (asset is Sprite sp) return sp.texture;
            if (asset is GameObject go)
            {
                var sr = go.GetComponentInChildren<SpriteRenderer>(true);
                if (sr != null && sr.sprite != null && sr.sprite.texture != null)
                    return sr.sprite.texture;

                var mr = go.GetComponentInChildren<MeshRenderer>(true);
                if (mr != null && mr.sharedMaterial != null)
                {
                    if (mr.sharedMaterial.HasProperty("_BaseMap") && mr.sharedMaterial.GetTexture("_BaseMap") != null)
                        return mr.sharedMaterial.GetTexture("_BaseMap");
                    if (mr.sharedMaterial.mainTexture != null)
                        return mr.sharedMaterial.mainTexture;
                }
            }
            return AssetPreview.GetAssetPreview(asset) ?? AssetPreview.GetMiniThumbnail(asset);
        }
    }

    /// <summary>
    /// Live AudioClip Waveform Preview Tile ("ondes audio") replacing a bare Play/Pause button!
    /// Draws real audio peaks with Painter2D, animates a sweeping playhead while playing,
    /// and supports click-to-play + Drag & Drop / Pick to swap the AudioClip.
    /// </summary>
    public sealed class AudioWaveformPreviewTile : VisualElement
    {
        private const int BarCount = 68;
        private readonly Action<AudioClip> onClipChanged;
        private readonly VisualElement waveCanvas;
        private readonly Button playBtn;
        private readonly Label metaLabel;
        private readonly IMGUIContainer pickerListener;

        private AudioClip clip;
        private float[] peaks = new float[BarCount];
        private bool isPlaying;
        private double playStartTime;
        private int pickerControlId;
        private IVisualElementScheduledItem playheadSchedule;

        public AudioWaveformPreviewTile(string badge, AudioClip initialClip, Action<AudioClip> onChanged)
        {
            onClipChanged = onChanged;
            AddToClassList("pg-preview-tile");
            AddToClassList("pg-audio-tile");

            var header = new VisualElement();
            header.AddToClassList("pg-preview-tile-header");
            var audioBadge = StudioBrand.Label(badge, "pg-preview-badge", StudioBrand.Mono);
            audioBadge.AddToClassList("pg-preview-badge-audio");
            header.Add(audioBadge);

            var btnRow = new VisualElement();
            btnRow.style.flexDirection = FlexDirection.Row;
            btnRow.style.alignItems = Align.Center;

            playBtn = new Button(TogglePlay)
            {
                text = "▶ Play",
                tooltip = "Play or stop this AudioClip (or click directly on the waveform!)"
            };
            playBtn.AddToClassList("pg-preview-mini-btn");
            playBtn.AddToClassList("pg-preview-mini-play");
            btnRow.Add(playBtn);

            if (onClipChanged != null)
            {
                var pickBtn = new Button(OpenObjectPicker)
                {
                    text = "Pick",
                    tooltip = "Choose a different AudioClip (or drag & drop one onto the waveform!)"
                };
                pickBtn.AddToClassList("pg-preview-mini-btn");
                btnRow.Add(pickBtn);
            }

            header.Add(btnRow);
            Add(header);

            waveCanvas = new VisualElement();
            waveCanvas.AddToClassList("pg-waveform-canvas");
            waveCanvas.generateVisualContent += OnDrawWaveform;
            waveCanvas.RegisterCallback<PointerDownEvent>(evt =>
            {
                if (evt.button == 0)
                {
                    TogglePlay();
                    evt.StopPropagation();
                }
            });

            pickerListener = new IMGUIContainer(() =>
            {
                if (pickerControlId != 0 && Event.current.commandName == "ObjectSelectorUpdated" &&
                    EditorGUIUtility.GetObjectPickerControlID() == pickerControlId)
                {
                    var picked = EditorGUIUtility.GetObjectPickerObject() as AudioClip;
                    SetClip(picked, notify: true);
                }
            });
            pickerListener.style.position = Position.Absolute;
            pickerListener.style.width = 1;
            pickerListener.style.height = 1;
            waveCanvas.Add(pickerListener);

            Add(waveCanvas);

            var footer = new VisualElement();
            footer.AddToClassList("pg-preview-tile-footer");
            metaLabel = StudioBrand.Label("No AudioClip", "pg-preview-name", StudioBrand.Mono);
            footer.Add(metaLabel);
            Add(footer);

            if (onClipChanged != null)
            {
                RegisterCallback<DragUpdatedEvent>(evt =>
                {
                    if (ExtractDroppedClip() != null)
                    {
                        DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
                        AddToClassList("pg-preview-tile-drop");
                        evt.StopPropagation();
                    }
                });
                RegisterCallback<DragLeaveEvent>(_ => RemoveFromClassList("pg-preview-tile-drop"));
                RegisterCallback<DragPerformEvent>(evt =>
                {
                    RemoveFromClassList("pg-preview-tile-drop");
                    var dropped = ExtractDroppedClip();
                    if (dropped != null)
                    {
                        DragAndDrop.AcceptDrag();
                        SetClip(dropped, notify: true);
                        evt.StopPropagation();
                    }
                });
            }

            RegisterCallback<DetachFromPanelEvent>(_ => StopPlay());

            SetClip(initialClip, notify: false);
        }

        public void SetClip(AudioClip newClip, bool notify)
        {
            StopPlay();
            clip = newClip;
            SamplePeaks();
            metaLabel.text = clip != null
                ? $"{clip.name}  ·  {clip.length:0.00}s"
                : "Empty — Drop AudioClip or Pick";
            waveCanvas.MarkDirtyRepaint();
            if (notify) onClipChanged?.Invoke(clip);
        }

        private AudioClip ExtractDroppedClip()
        {
            var refs = DragAndDrop.objectReferences;
            if (refs == null) return null;
            foreach (var o in refs)
                if (o is AudioClip ac) return ac;
            return null;
        }

        private void OpenObjectPicker()
        {
            pickerControlId = GUIUtility.GetControlID(FocusType.Passive) + 7241;
            EditorGUIUtility.ShowObjectPicker<AudioClip>(clip, false, "", pickerControlId);
        }

        private void TogglePlay()
        {
            if (clip == null) return;
            if (isPlaying)
            {
                StopPlay();
                return;
            }

            PocketGridCartridgeService.PreviewAudioClip(clip);
            isPlaying = true;
            playStartTime = EditorApplication.timeSinceStartup;
            playBtn.text = "■ Stop";

            playheadSchedule?.Pause();
            playheadSchedule = schedule.Execute(() =>
            {
                if (!isPlaying || clip == null) return;
                double elapsed = EditorApplication.timeSinceStartup - playStartTime;
                if (elapsed >= Math.Max(0.08, clip.length))
                {
                    StopPlay();
                    return;
                }
                waveCanvas.MarkDirtyRepaint();
            }).Every(28);
        }

        private void StopPlay()
        {
            if (isPlaying)
            {
                StopAllPreviewClips();
            }
            isPlaying = false;
            playheadSchedule?.Pause();
            if (playBtn != null) playBtn.text = "▶ Play";
            waveCanvas?.MarkDirtyRepaint();
        }

        private static void StopAllPreviewClips()
        {
            try
            {
                Assembly unityEditorAssembly = typeof(AudioImporter).Assembly;
                Type audioUtilClass = unityEditorAssembly.GetType("UnityEditor.AudioUtil");
                MethodInfo stopAll = audioUtilClass?.GetMethod("StopAllPreviewClips", BindingFlags.Static | BindingFlags.Public);
                stopAll?.Invoke(null, null);
            }
            catch
            {
                // Ignore if Unity internal AudioUtil changes
            }
        }

        private void SamplePeaks()
        {
            Array.Clear(peaks, 0, peaks.Length);
            if (clip == null || clip.samples <= 0) return;

            try
            {
                int totalSamples = clip.samples * clip.channels;
                float[] data = new float[totalSamples];
                if (!clip.GetData(data, 0)) return;

                int step = Mathf.Max(1, totalSamples / BarCount);
                float maxPeak = 0.001f;
                for (int i = 0; i < BarCount; i++)
                {
                    int start = i * step;
                    int end = Mathf.Min(totalSamples, start + step);
                    float peak = 0f;
                    for (int s = start; s < end; s += Mathf.Max(1, clip.channels))
                    {
                        float v = Mathf.Abs(data[s]);
                        if (v > peak) peak = v;
                    }
                    peaks[i] = peak;
                    if (peak > maxPeak) maxPeak = peak;
                }

                // Normalize so quiet chiptune clips still look vivid
                for (int i = 0; i < BarCount; i++)
                    peaks[i] = Mathf.Clamp01(peaks[i] / maxPeak);
            }
            catch
            {
                // Fallback synthetic wave if clip is streaming/compressed
                for (int i = 0; i < BarCount; i++)
                    peaks[i] = 0.25f + 0.5f * Mathf.Abs(Mathf.Sin(i * 0.42f));
            }
        }

        private void OnDrawWaveform(MeshGenerationContext mgc)
        {
            var painter = mgc.painter2D;
            float w = waveCanvas.layout.width;
            float h = waveCanvas.layout.height;
            if (w <= 4f || h <= 4f) return;

            float midY = h * 0.5f;

            // Subtle center axis line
            painter.strokeColor = new Color(0.24f, 0.34f, 0.29f, 0.8f);
            painter.lineWidth = 1f;
            painter.BeginPath();
            painter.MoveTo(new Vector2(6f, midY));
            painter.LineTo(new Vector2(w - 6f, midY));
            painter.Stroke();

            if (clip == null) return;

            float playhead01 = isPlaying && clip.length > 0.01f
                ? Mathf.Clamp01((float)((EditorApplication.timeSinceStartup - playStartTime) / clip.length))
                : -1f;

            float padX = 8f;
            float usableW = Mathf.Max(10f, w - padX * 2f);
            float barSlot = usableW / BarCount;
            float barW = Mathf.Max(1.8f, barSlot * 0.68f);

            Color activeCol = new Color(1f, 0.72f, 0.28f, 1f);
            Color idleCol = new Color(0.32f, 0.86f, 0.58f, 0.92f);

            for (int i = 0; i < BarCount; i++)
            {
                float normX = (float)i / BarCount;
                float amp = Mathf.Max(0.08f, peaks[i]);
                float halfH = amp * (h * 0.42f);
                float x = padX + i * barSlot;

                painter.fillColor = (playhead01 >= 0f && normX <= playhead01) ? activeCol : idleCol;
                painter.BeginPath();
                painter.MoveTo(new Vector2(x, midY - halfH));
                painter.LineTo(new Vector2(x + barW, midY - halfH));
                painter.LineTo(new Vector2(x + barW, midY + halfH));
                painter.LineTo(new Vector2(x, midY + halfH));
                painter.ClosePath();
                painter.Fill();
            }

            // Sweeping playhead needle
            if (playhead01 >= 0f)
            {
                float px = padX + playhead01 * usableW;
                painter.strokeColor = new Color(1f, 0.95f, 0.70f, 1f);
                painter.lineWidth = 2.2f;
                painter.BeginPath();
                painter.MoveTo(new Vector2(px, 4f));
                painter.LineTo(new Vector2(px, h - 4f));
                painter.Stroke();
            }
        }
    }
}
#endif
