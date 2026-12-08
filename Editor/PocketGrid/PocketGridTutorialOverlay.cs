#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace PocketGrid.Editor
{
    /// <summary>
    /// Full-window interactive beginner walkthrough overlay with dimmed spotlight cutouts,
    /// BIG curved Painter2D arrows, plain-English module explanations, and a finale
    /// showcasing the first two games (2D & 3D Dungeon) and why sharing 1 grid is so cool!
    /// </summary>
    public sealed class PocketGridTutorialOverlay : VisualElement
    {
        public sealed class TutorialStep
        {
            public string Badge;
            public string Title;
            public string Body;
            public string Tip;
            public string ArrowCaption;
            public PocketGridTab? RequiredTab;
            public Func<VisualElement> TargetProvider;
            public bool IsTwoGamesShowcase;
        }

        private readonly List<TutorialStep> steps = new List<TutorialStep>();
        private readonly VisualElement backdropCanvas;
        private readonly VisualElement cardHost;

        private Action<PocketGridTab> onSwitchTab;
        private Action onPlay2D;
        private Action onPlay3D;
        private Action onCompleted;

        private int currentIndex;
        private bool isVisible;
        private Rect targetRect;
        private bool hasTargetRect;
        private float pulsePhase;
        private IVisualElementScheduledItem pulseSchedule;

        public bool IsOpen => isVisible;

        public PocketGridTutorialOverlay()
        {
            AddToClassList("pg-tutorial-overlay");
            style.position = Position.Absolute;
            style.left = 0;
            style.top = 0;
            style.right = 0;
            style.bottom = 0;
            style.display = DisplayStyle.None;

            backdropCanvas = new VisualElement();
            backdropCanvas.style.position = Position.Absolute;
            backdropCanvas.style.left = 0;
            backdropCanvas.style.top = 0;
            backdropCanvas.style.right = 0;
            backdropCanvas.style.bottom = 0;
            backdropCanvas.pickingMode = PickingMode.Position;
            backdropCanvas.generateVisualContent += OnDrawSpotlightAndArrow;
            Add(backdropCanvas);

            cardHost = new VisualElement();
            cardHost.AddToClassList("pg-tutorial-card");
            cardHost.style.position = Position.Absolute;
            Add(cardHost);

            RegisterCallback<GeometryChangedEvent>(_ =>
            {
                if (isVisible) RefreshTargetAndLayout();
            });
        }

        public void Configure(
            IEnumerable<TutorialStep> tutorialSteps,
            Action<PocketGridTab> switchTabCallback,
            Action play2DCallback,
            Action play3DCallback,
            Action completedCallback)
        {
            steps.Clear();
            steps.AddRange(tutorialSteps);
            onSwitchTab = switchTabCallback;
            onPlay2D = play2DCallback;
            onPlay3D = play3DCallback;
            onCompleted = completedCallback;
        }

        public void Start(int startIndex = 0)
        {
            if (steps.Count == 0) return;
            currentIndex = Mathf.Clamp(startIndex, 0, steps.Count - 1);
            isVisible = true;
            style.display = DisplayStyle.Flex;

            pulseSchedule?.Pause();
            pulseSchedule = schedule.Execute(() =>
            {
                if (!isVisible) return;
                pulsePhase += 0.14f;
                backdropCanvas.MarkDirtyRepaint();
            }).Every(45);

            ApplyCurrentStep();
        }

        public void Close(bool markCompleted)
        {
            isVisible = false;
            style.display = DisplayStyle.None;
            pulseSchedule?.Pause();
            if (markCompleted)
            {
                PocketGridPreferences.TutorialCompleted = true;
                onCompleted?.Invoke();
            }
        }

        private void ApplyCurrentStep()
        {
            if (!isVisible || currentIndex < 0 || currentIndex >= steps.Count) return;

            var step = steps[currentIndex];
            if (step.RequiredTab.HasValue)
            {
                onSwitchTab?.Invoke(step.RequiredTab.Value);
            }

            RebuildCard(step);

            // Wait one layout tick so newly switched tab elements have live worldBounds
            schedule.Execute(RefreshTargetAndLayout).ExecuteLater(25);
            schedule.Execute(RefreshTargetAndLayout).ExecuteLater(90);
        }

        private void RebuildCard(TutorialStep step)
        {
            cardHost.Clear();

            // Header row: step counter + close
            var topRow = new VisualElement();
            topRow.style.flexDirection = FlexDirection.Row;
            topRow.style.alignItems = Align.Center;
            topRow.style.justifyContent = Justify.SpaceBetween;
            topRow.style.marginBottom = 6;

            var badgeRow = new VisualElement();
            badgeRow.style.flexDirection = FlexDirection.Row;
            badgeRow.style.alignItems = Align.Center;

            badgeRow.Add(StudioBrand.Label($"STEP {currentIndex + 1} / {steps.Count}", "pg-tutorial-step-pill", StudioBrand.Mono));
            if (!string.IsNullOrEmpty(step.Badge))
            {
                var cat = StudioBrand.Label(step.Badge, "pg-tooltip-badge", StudioBrand.Mono);
                cat.style.marginLeft = 6;
                cat.style.marginBottom = 0;
                badgeRow.Add(cat);
            }
            topRow.Add(badgeRow);

            var skipBtn = new Button(() => Close(markCompleted: true))
            {
                text = "Skip Tour ✕",
                tooltip = "Close the walkthrough (you can replay it anytime from the top bar!)"
            };
            skipBtn.AddToClassList("pg-tutorial-skip-btn");
            topRow.Add(skipBtn);
            cardHost.Add(topRow);

            // Title & plain-English body
            cardHost.Add(StudioBrand.Label(step.Title, "pg-tutorial-title", StudioBrand.Heading));
            cardHost.Add(StudioBrand.Label(step.Body, "pg-tutorial-body"));

            // Optional arrow callout caption
            if (!string.IsNullOrEmpty(step.ArrowCaption))
            {
                var arrowBadge = StudioBrand.Label("➜  " + step.ArrowCaption, "pg-tutorial-arrow-caption", StudioBrand.Mono);
                cardHost.Add(arrowBadge);
            }

            // Optional plain-English tip box
            if (!string.IsNullOrEmpty(step.Tip))
            {
                var tipBox = new VisualElement();
                tipBox.AddToClassList("pg-tutorial-tip-box");
                tipBox.Add(StudioBrand.Label(step.Tip, "pg-tutorial-tip-text"));
                cardHost.Add(tipBox);
            }

            // Special finale showcase: First Two Games (2D & 3D) and why it's so cool!
            if (step.IsTwoGamesShowcase)
            {
                var showcase = new VisualElement();
                showcase.AddToClassList("pg-tutorial-showcase");

                showcase.Add(StudioBrand.Label(
                    "WHY THIS IS SO COOL (THE 2D ↔ 3D MAGIC)",
                    "pg-free-badge",
                    StudioBrand.Mono));

                showcase.Add(StudioBrand.Label(
                    "• Game 1 (2D Dungeon) = Crisp retro Zelda-style top-down pixel art.\n" +
                    "• Game 2 (3D Remix) = Dynamic 3D dungeon with flickering torches & heavy camera shakes.\n" +
                    "• THE MAGIC: Both games read the EXACT SAME single grid! Paint 1 wall or move 1 Slime in '1. Map', and BOTH games update automatically!",
                    "pg-tutorial-body"));

                var launchRow = new VisualElement();
                launchRow.AddToClassList("ttgs-row");
                launchRow.style.marginTop = 6;

                var btn2D = new Button(() =>
                {
                    Close(markCompleted: true);
                    onPlay2D?.Invoke();
                }) { text = "▶ Try Game 1: Play 2D!" };
                btn2D.AddToClassList("pg-play-btn");
                btn2D.style.marginLeft = 0;
                launchRow.Add(btn2D);

                var btn3D = new Button(() =>
                {
                    Close(markCompleted: true);
                    onPlay3D?.Invoke();
                }) { text = "▶ Try Game 2: Play 3D Remix!" };
                btn3D.AddToClassList("pg-play-3d-btn");
                launchRow.Add(btn3D);

                showcase.Add(launchRow);
                cardHost.Add(showcase);
            }

            // Progress dots
            var dotsRow = new VisualElement();
            dotsRow.AddToClassList("pg-tutorial-dots");
            for (int i = 0; i < steps.Count; i++)
            {
                int capturedIdx = i;
                var dot = new Button(() =>
                {
                    currentIndex = capturedIdx;
                    ApplyCurrentStep();
                }) { tooltip = $"Jump to Step {i + 1}: {steps[i].Title}" };
                dot.AddToClassList("pg-tutorial-dot");
                if (i == currentIndex) dot.AddToClassList("pg-tutorial-dot-active");
                else if (i < currentIndex) dot.AddToClassList("pg-tutorial-dot-done");
                dotsRow.Add(dot);
            }
            cardHost.Add(dotsRow);

            // Footer navigation buttons
            var navRow = new VisualElement();
            navRow.style.flexDirection = FlexDirection.Row;
            navRow.style.alignItems = Align.Center;
            navRow.style.justifyContent = Justify.SpaceBetween;
            navRow.style.marginTop = 8;

            var leftBtns = new VisualElement();
            leftBtns.style.flexDirection = FlexDirection.Row;
            leftBtns.style.alignItems = Align.Center;

            if (currentIndex > 0)
            {
                leftBtns.Add(StudioBrand.Button("← Back", () =>
                {
                    currentIndex = Mathf.Max(0, currentIndex - 1);
                    ApplyCurrentStep();
                }, false));
            }
            else
            {
                var helpLink = StudioBrand.Button("Discord / Email Help", PocketGridSupportWindow.Open, false,
                    "PocketGrid Lite is free forever <3 — reach out anytime!");
                helpLink.AddToClassList("pg-link-btn");
                leftBtns.Add(helpLink);
            }

            navRow.Add(leftBtns);

            bool isLast = currentIndex >= steps.Count - 1;
            var nextBtn = StudioBrand.Button(
                isLast ? "Finish Tour & Start Creating!" : "Next Step →",
                () =>
                {
                    if (isLast) Close(markCompleted: true);
                    else
                    {
                        currentIndex++;
                        ApplyCurrentStep();
                    }
                },
                primary: true);
            navRow.Add(nextBtn);
            cardHost.Add(navRow);

            // Always show subtle contact reassurance at the bottom of Step 1 and the last step
            if (currentIndex == 0 || isLast)
            {
                var contactFooter = new VisualElement();
                contactFooter.style.marginTop = 10;
                contactFooter.style.paddingTop = 8;
                contactFooter.style.borderTopWidth = 1;
                contactFooter.style.borderTopColor = new Color(0.22f, 0.30f, 0.26f);

                contactFooter.Add(StudioBrand.Label(
                    "PocketGrid Lite is FREE FOREVER <3  ·  Free personal help with a PocketGrid license:",
                    "pg-beginner-hint"));
                contactFooter.Add(PocketGridSupport.BuildCompactContactStrip(includeCopyButton: false));
                cardHost.Add(contactFooter);
            }
        }

        private void RefreshTargetAndLayout()
        {
            if (!isVisible || currentIndex < 0 || currentIndex >= steps.Count) return;

            var step = steps[currentIndex];
            VisualElement target = step.TargetProvider?.Invoke();

            Rect hostBounds = layout;
            if (hostBounds.width <= 10f || hostBounds.height <= 10f)
                hostBounds = worldBound;

            hasTargetRect = false;
            if (target != null && target.panel != null)
            {
                Rect wb = target.worldBound;
                if (wb.width > 2f && wb.height > 2f)
                {
                    Rect local = this.WorldToLocal(wb);
                    const float pad = 6f;
                    targetRect = new Rect(
                        Mathf.Clamp(local.x - pad, 4f, Mathf.Max(4f, hostBounds.width - 8f)),
                        Mathf.Clamp(local.y - pad, 4f, Mathf.Max(4f, hostBounds.height - 8f)),
                        Mathf.Min(local.width + pad * 2f, hostBounds.width - 8f),
                        Mathf.Min(local.height + pad * 2f, hostBounds.height - 8f));
                    hasTargetRect = true;
                }
            }

            PositionTooltipCard(hostBounds, step.IsTwoGamesShowcase);
            backdropCanvas.MarkDirtyRepaint();
        }

        private void PositionTooltipCard(Rect hostBounds, bool wideCard)
        {
            float cardW = wideCard ? Mathf.Min(500f, hostBounds.width - 32f) : Mathf.Min(430f, hostBounds.width - 32f);
            cardHost.style.width = cardW;

            float estH = cardHost.layout.height > 40f ? cardHost.layout.height : (wideCard ? 380f : 270f);
            const float margin = 20f;
            const float arrowGap = 54f;

            float x;
            float y;

            if (!hasTargetRect)
            {
                x = (hostBounds.width - cardW) * 0.5f;
                y = (hostBounds.height - estH) * 0.5f;
            }
            else
            {
                float spaceBelow = hostBounds.height - targetRect.yMax;
                float spaceRight = hostBounds.width - targetRect.xMax;
                float spaceLeft = targetRect.xMin;
                float spaceAbove = targetRect.yMin;

                if (spaceBelow >= estH + arrowGap)
                {
                    // Place below target
                    x = targetRect.center.x - cardW * 0.5f;
                    y = targetRect.yMax + arrowGap;
                }
                else if (spaceRight >= cardW + arrowGap)
                {
                    // Place to the right of target
                    x = targetRect.xMax + arrowGap;
                    y = targetRect.center.y - estH * 0.5f;
                }
                else if (spaceLeft >= cardW + arrowGap)
                {
                    // Place to the left of target
                    x = targetRect.xMin - cardW - arrowGap;
                    y = targetRect.center.y - estH * 0.5f;
                }
                else if (spaceAbove >= estH + arrowGap)
                {
                    // Place above target
                    x = targetRect.center.x - cardW * 0.5f;
                    y = targetRect.yMin - estH - arrowGap;
                }
                else
                {
                    // Fallback: place in the corner furthest from target center
                    x = targetRect.center.x < hostBounds.width * 0.5f
                        ? hostBounds.width - cardW - margin
                        : margin;
                    y = targetRect.center.y < hostBounds.height * 0.5f
                        ? hostBounds.height - estH - margin
                        : margin + 52f;
                }
            }

            x = Mathf.Clamp(x, margin, Mathf.Max(margin, hostBounds.width - cardW - margin));
            y = Mathf.Clamp(y, margin, Mathf.Max(margin, hostBounds.height - estH - margin));

            cardHost.style.left = x;
            cardHost.style.top = y;
        }

        private void OnDrawSpotlightAndArrow(MeshGenerationContext mgc)
        {
            if (!isVisible) return;
            var painter = mgc.painter2D;
            float w = backdropCanvas.layout.width;
            float h = backdropCanvas.layout.height;
            if (w <= 1f || h <= 1f) return;

            Color scrim = new Color(0.04f, 0.06f, 0.05f, 0.72f);

            if (!hasTargetRect)
            {
                FillRect(painter, new Rect(0, 0, w, h), scrim);
                return;
            }

            // Draw 4 scrim bands around the spotlight hole so the highlighted element shines through
            FillRect(painter, new Rect(0, 0, w, targetRect.yMin), scrim);
            FillRect(painter, new Rect(0, targetRect.yMax, w, Mathf.Max(0f, h - targetRect.yMax)), scrim);
            FillRect(painter, new Rect(0, targetRect.yMin, targetRect.xMin, targetRect.height), scrim);
            FillRect(painter, new Rect(targetRect.xMax, targetRect.yMin, Mathf.Max(0f, w - targetRect.xMax), targetRect.height), scrim);

            // Animated glow around spotlight
            float pulse = 0.5f + 0.5f * Mathf.Sin(pulsePhase);
            Color outerGlow = new Color(0.95f, 0.42f, 0.25f, 0.35f + 0.25f * pulse);
            StrokeRect(painter, ExpandRect(targetRect, 4f + pulse * 3f), outerGlow, 6f);
            StrokeRect(painter, targetRect, new Color(1f, 0.82f, 0.40f, 1f), 3f);

            // Draw BIG curved arrow from the tooltip card to the highlighted target!
            Rect cardRect = cardHost.layout;
            if (cardRect.width > 10f && cardRect.height > 10f)
            {
                DrawBigCurvedArrow(painter, cardRect, targetRect, pulse);
            }
        }

        private static void DrawBigCurvedArrow(Painter2D painter, Rect fromCard, Rect toTarget, float pulse)
        {
            Vector2 fromCenter = fromCard.center;
            Vector2 toCenter = toTarget.center;
            Vector2 delta = toCenter - fromCenter;
            if (delta.sqrMagnitude < 4f) return;

            // Pick clean anchor points on the closest edges of card and target
            Vector2 start;
            Vector2 end;

            if (Mathf.Abs(delta.y) >= Mathf.Abs(delta.x) * 0.65f)
            {
                // Primarily vertical arrow
                bool targetIsAbove = toCenter.y < fromCenter.y;
                start = new Vector2(
                    Mathf.Clamp(toCenter.x, fromCard.xMin + 36f, fromCard.xMax - 36f),
                    targetIsAbove ? fromCard.yMin - 2f : fromCard.yMax + 2f);
                end = new Vector2(
                    Mathf.Clamp(start.x, toTarget.xMin + 18f, toTarget.xMax - 18f),
                    targetIsAbove ? toTarget.yMax + 10f : toTarget.yMin - 10f);
            }
            else
            {
                // Primarily horizontal arrow
                bool targetIsLeft = toCenter.x < fromCenter.x;
                start = new Vector2(
                    targetIsLeft ? fromCard.xMin - 2f : fromCard.xMax + 2f,
                    Mathf.Clamp(toCenter.y, fromCard.yMin + 36f, fromCard.yMax - 36f));
                end = new Vector2(
                    targetIsLeft ? toTarget.xMax + 10f : toTarget.xMin - 10f,
                    Mathf.Clamp(start.y, toTarget.yMin + 18f, toTarget.yMax - 18f));
            }

            Vector2 dir = end - start;
            float dist = dir.magnitude;
            if (dist < 16f) return;
            Vector2 dirNorm = dir / dist;

            // Slight bounce animation toward the target
            end += dirNorm * ((pulse - 0.5f) * 6f);

            // Gentle curve control point
            Vector2 mid = (start + end) * 0.5f;
            Vector2 perp = new Vector2(-dirNorm.y, dirNorm.x);
            float curveOffset = Mathf.Clamp(dist * 0.16f, 12f, 44f);
            if (start.x > end.x) curveOffset = -curveOffset;
            Vector2 ctrl = mid + perp * curveOffset;

            // Pull shaft end slightly back so the big arrowhead sits cleanly at `end`
            Vector2 tipDir = (end - ctrl).normalized;
            Vector2 shaftEnd = end - tipDir * 14f;

            painter.lineCap = LineCap.Round;
            painter.lineJoin = LineJoin.Round;

            // Dark outer outline for maximum readability on any background
            painter.strokeColor = new Color(0.06f, 0.09f, 0.08f, 0.95f);
            painter.lineWidth = 12f;
            painter.BeginPath();
            painter.MoveTo(start);
            painter.QuadraticCurveTo(ctrl, shaftEnd);
            painter.Stroke();

            // Bright Gold-Mandarin arrow shaft
            painter.strokeColor = new Color(1f, 0.78f, 0.30f, 1f);
            painter.lineWidth = 6.5f;
            painter.BeginPath();
            painter.MoveTo(start);
            painter.QuadraticCurveTo(ctrl, shaftEnd);
            painter.Stroke();

            // BIG filled arrowhead triangle
            Vector2 tipPerp = new Vector2(-tipDir.y, tipDir.x);
            Vector2 baseCenter = end - tipDir * 24f;
            Vector2 leftWing = baseCenter + tipPerp * 14f;
            Vector2 rightWing = baseCenter - tipPerp * 14f;

            painter.fillColor = new Color(1f, 0.78f, 0.30f, 1f);
            painter.strokeColor = new Color(0.06f, 0.09f, 0.08f, 0.95f);
            painter.lineWidth = 3f;
            painter.BeginPath();
            painter.MoveTo(end);
            painter.LineTo(leftWing);
            painter.LineTo(rightWing);
            painter.ClosePath();
            painter.Fill();
            painter.Stroke();
        }

        private static void FillRect(Painter2D painter, Rect r, Color color)
        {
            if (r.width <= 0.5f || r.height <= 0.5f) return;
            painter.fillColor = color;
            painter.BeginPath();
            painter.MoveTo(new Vector2(r.xMin, r.yMin));
            painter.LineTo(new Vector2(r.xMax, r.yMin));
            painter.LineTo(new Vector2(r.xMax, r.yMax));
            painter.LineTo(new Vector2(r.xMin, r.yMax));
            painter.ClosePath();
            painter.Fill();
        }

        private static void StrokeRect(Painter2D painter, Rect r, Color color, float width)
        {
            if (r.width <= 0.5f || r.height <= 0.5f) return;
            painter.strokeColor = color;
            painter.lineWidth = width;
            painter.BeginPath();
            painter.MoveTo(new Vector2(r.xMin, r.yMin));
            painter.LineTo(new Vector2(r.xMax, r.yMin));
            painter.LineTo(new Vector2(r.xMax, r.yMax));
            painter.LineTo(new Vector2(r.xMin, r.yMax));
            painter.ClosePath();
            painter.Stroke();
        }

        private static Rect ExpandRect(Rect r, float amount)
        {
            return new Rect(r.x - amount, r.y - amount, r.width + amount * 2f, r.height + amount * 2f);
        }
    }
}
#endif
