#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace PocketGrid.Editor
{
    /// <summary>
    /// Centralized creator contacts & beginner support UI for PocketGrid.
    /// Update DiscordUrl / SupportEmail below to point directly to your live channels.
    /// </summary>
    public static class PocketGridSupport
    {
        // =========================================================================
        // CREATOR CONTACTS — Update these links with your live Discord & Email
        // =========================================================================
        public const string CreatorName = "Hadrien Boyer";
        public const string DiscordUrl = "https://discord.gg/pocketgrid";
        public const string SupportEmail = "contact@tappytale.com";
        public const string GitHubUrl = "https://github.com/HadrienBoyer/PocketGrid";
        public const string GitHubIssuesUrl = "https://github.com/HadrienBoyer/PocketGrid/issues";

        public const string FreeForeverBadge = "POCKETGRID LITE IS FREE FOREVER <3";
        public const string SupportHeadline = "Stuck? Confused by a Unity word? Ask Me Directly!";
        public const string SupportPitch =
            "Game engines have a LOT of weird words — you are NOT supposed to know them all! " +
            "PocketGrid Lite will remain FREE FOREVER <3, and I provide FREE personal help with a PocketGrid license. " +
            "Reach out anytime on Discord or by Email — no question is too small!";

        public static void OpenDiscord()
        {
            Application.OpenURL(DiscordUrl);
        }

        public static void OpenEmail(string subject = "PocketGrid Help Request")
        {
            string encodedSubject = System.Uri.EscapeDataString(subject);
            Application.OpenURL($"mailto:{SupportEmail}?subject={encodedSubject}");
        }

        public static void CopyEmailToClipboard()
        {
            EditorGUIUtility.systemCopyBuffer = SupportEmail;
        }

        public static void OpenGitHub()
        {
            Application.OpenURL(GitHubUrl);
        }

        public static void OpenBugReport()
        {
            Application.OpenURL(GitHubIssuesUrl);
        }

        /// <summary>
        /// Compact horizontal strip of contact buttons — ideal for footers, sidebars, and tutorial cards.
        /// </summary>
        public static VisualElement BuildCompactContactStrip(bool includeCopyButton = true)
        {
            var row = new VisualElement();
            row.AddToClassList("pg-contact-strip");

            var discordBtn = new Button(OpenDiscord)
            {
                text = "Discord Community",
                tooltip = $"Join our Discord for quick, friendly beginner help ({DiscordUrl})"
            };
            discordBtn.AddToClassList("pg-discord-btn");
            row.Add(discordBtn);

            var mailBtn = new Button(() => OpenEmail())
            {
                text = "Email Me",
                tooltip = $"Send an email to {SupportEmail} — free personal help with a PocketGrid license!"
            };
            mailBtn.AddToClassList("pg-mail-btn");
            row.Add(mailBtn);

            if (includeCopyButton)
            {
                Button copyBtn = null;
                copyBtn = new Button(() =>
                {
                    CopyEmailToClipboard();
                    if (copyBtn != null)
                    {
                        copyBtn.text = "Email Copied!";
                        copyBtn.schedule.Execute(() => copyBtn.text = "Copy Email").ExecuteLater(2000);
                    }
                })
                {
                    text = "Copy Email",
                    tooltip = $"Copy {SupportEmail} to your clipboard"
                };
                copyBtn.AddToClassList("pg-link-btn");
                row.Add(copyBtn);
            }

            var ghBtn = new Button(OpenGitHub)
            {
                text = "GitHub",
                tooltip = $"Visit {GitHubUrl} for updates, docs, and bug reports"
            };
            ghBtn.AddToClassList("pg-link-btn");
            row.Add(ghBtn);

            return row;
        }

        /// <summary>
        /// Warm full-width support & contacts card for the Hub, Guide, and Settings screens.
        /// </summary>
        public static VisualElement BuildSupportBannerCard()
        {
            var card = new VisualElement();
            card.AddToClassList("pg-support-banner");

            var topRow = new VisualElement();
            topRow.AddToClassList("ttgs-row");
            topRow.style.marginBottom = 6;

            var freeBadge = StudioBrand.Label(FreeForeverBadge, "pg-free-badge", StudioBrand.Mono);
            topRow.Add(freeBadge);

            var licenseBadge = StudioBrand.Label("FREE HELP WITH A POCKETGRID LICENSE", "pg-tooltip-badge", StudioBrand.Mono);
            licenseBadge.style.marginLeft = 6;
            licenseBadge.style.marginBottom = 0;
            topRow.Add(licenseBadge);

            card.Add(topRow);
            card.Add(StudioBrand.Label(SupportHeadline, "pg-card-title", StudioBrand.Heading));
            card.Add(StudioBrand.Label(SupportPitch, "pg-help-body"));

            var directInfo = StudioBrand.Label(
                $"Discord: {DiscordUrl}   ·   Email: {SupportEmail}   ·   GitHub: HadrienBoyer/PocketGrid",
                "pg-contact-meta",
                StudioBrand.Mono);
            card.Add(directInfo);

            card.Add(BuildCompactContactStrip(includeCopyButton: true));
            return card;
        }
    }

    /// <summary>
    /// Dedicated Help & Contacts window so beginners can always reach Discord, Email, Glossary, or Tour in 1 click.
    /// </summary>
    public sealed class PocketGridSupportWindow : EditorWindow
    {
        [MenuItem("Tools/PocketGrid/Help & Contacts (Discord / Email)", false, 45)]
        public static void Open()
        {
            var win = GetWindow<PocketGridSupportWindow>();
            win.titleContent = new GUIContent("PocketGrid Help & Contacts", StudioBrand.Mark);
            win.minSize = new Vector2(540, 440);
            win.Rebuild();
            win.Show();
        }

        public void CreateGUI() => Rebuild();

        private void Rebuild()
        {
            var root = rootVisualElement;
            root.Clear();
            PocketGridStyleUtility.Apply(root);

            root.Add(StudioBrand.Header("Help & Creator Contacts", "POCKETGRID LITE IS FREE FOREVER <3  ·  FRIENDLY HUMAN SUPPORT"));

            var scroll = new ScrollView();
            scroll.AddToClassList("pg-hub-scroll");

            scroll.Add(PocketGridSupport.BuildSupportBannerCard());

            var quickCard = new VisualElement();
            quickCard.AddToClassList("pg-card");
            quickCard.Add(StudioBrand.Label("Need Instant Answers Right Inside Unity?", "pg-card-title", StudioBrand.Heading));
            quickCard.Add(StudioBrand.Label(
                "Before waiting for a reply, try our built-in plain-English Glossary, 30-second Recipes, or replay the Big-Arrow Walkthrough!",
                "pg-help-body"));

            var row = new VisualElement();
            row.AddToClassList("ttgs-row");
            row.Add(StudioBrand.Button("Replay Big-Arrow Walkthrough", () =>
            {
                PocketGridStudioWindow.StartBeginnerTour();
            }, true));
            row.Add(StudioBrand.Button("Open Plain-English Glossary", () =>
            {
                PocketGridGuideWindow.OpenTopic("glossary");
            }, false));
            row.Add(StudioBrand.Button("Beginner Safety Settings", () =>
            {
                PocketGridSettingsWindow.Open();
            }, false));
            row.Add(StudioBrand.Button("Report a Bug on GitHub", PocketGridSupport.OpenBugReport, false));

            quickCard.Add(row);
            scroll.Add(quickCard);

            var tipsCard = new VisualElement();
            tipsCard.AddToClassList("pg-card");
            tipsCard.Add(StudioBrand.Label("How to Get the Fastest Help on Discord or Email", "pg-card-title", StudioBrand.Heading));
            tipsCard.Add(StudioBrand.Label(
                "1. Tell me what you wanted to happen (e.g., \"I wanted my Slime to move faster\").\n" +
                "2. Tell me what happened instead (a quick screenshot is awesome!).\n" +
                "3. Mention if you have a PocketGrid license for priority 1-on-1 free help — or ask in the free Lite community channel anytime!",
                "pg-help-body"));
            scroll.Add(tipsCard);

            root.Add(scroll);
        }
    }
}
#endif
