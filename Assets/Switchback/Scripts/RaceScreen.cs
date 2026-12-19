using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Switchback
{
    public enum ScreenKind { Title, Race, Results }

    public sealed class RaceScreen : MonoBehaviour
    {
        public static readonly Color Mint = new Color32(103, 236, 190, 255);
        public static readonly Color Amber = new Color32(255, 179, 105, 255);
        private static readonly Color Ink = new Color32(10, 21, 25, 255);
        private static readonly Color Panel = new Color32(19, 37, 42, 255);
        private static readonly Color Border = new Color32(62, 89, 93, 255);
        private static readonly Color Paper = new Color32(239, 240, 221, 255);
        private static readonly Color Grey = new Color32(181, 204, 202, 255);
        private static readonly Color Hud = new Color32(9, 23, 28, 221);
        private static readonly Color Danger = new Color32(247, 92, 92, 255);
        private static readonly Color Clear = new Color32(0, 0, 0, 0);

        [SerializeField] private ScreenKind mode;
        [SerializeField] private Sprite cover;
        [SerializeField] private RaceDirector race;

        private readonly Text[] leaderText = new Text[6];
        private RectTransform frame;
        private RectTransform nitroBar;
        private RectTransform tachBar;
        private RectTransform conditionBar;
        private Image conditionFill;
        private Text conditionLabel;
        private Image boostHalo;
        private Font displayFont;
        private Font monoFont;
        private Text position, lap, speed, gear, raceTime, best, notice, countdown, nitroLabel, timerLimit;
        private Minimap minimap;
        private Button first, resume;
        private GameObject pauseOverlay;
        private int lastPosition = -1;
        private int lastLap = -1;
        private int lastSpeed = -1;
        private float mapTick;

        public void Configure(ScreenKind kind, Sprite picture, RaceDirector owner)
        {
            mode = kind;
            cover = picture;
            race = owner;
        }

        private void Awake()
        {
            Font fallback = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            displayFont = Resources.Load<Font>("TrackFonts/BarlowCondensed-Bold") ?? fallback;
            monoFont = Resources.Load<Font>("TrackFonts/IBMPlexMono-Regular") ?? fallback;

            var canvasRoot = new GameObject("Interface Canvas", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasRoot.transform.SetParent(transform, false);
            canvasRoot.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasRoot.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1366, 768);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            frame = Rect(canvasRoot.transform, "Safe frame", 0, 0, 1366, 768);
            frame.anchorMin = frame.anchorMax = frame.pivot = Vector2.one * .5f;
            frame.anchoredPosition = Vector2.zero;

            switch (mode)
            {
                case ScreenKind.Title: Title(); break;
                case ScreenKind.Race: RaceHud(); break;
                case ScreenKind.Results: Results(); break;
            }
        }

        private void Start() => first?.Select();

        private void Update()
        {
            if (mode != ScreenKind.Race || race.Grid == null)
                return;
            if (pauseOverlay.activeSelf != race.Paused)
            {
                pauseOverlay.SetActive(race.Paused);
                if (race.Paused)
                    resume.Select();
                else
                    EventSystem.current?.SetSelectedGameObject(null);
            }

            RaceDirector.Entry player = race.Player;
            int lapNumber = Mathf.Min(player.Progress.CompletedLaps + 1, race.Track.Laps);
            if (lapNumber != lastLap)
            {
                lastLap = lapNumber;
                lap.text = $"{lapNumber} / {race.Track.Laps}";
            }

            if (lastPosition != race.Position)
            {
                lastPosition = race.Position;
                position.text = $"{lastPosition:00}";
            }

            int km = Mathf.RoundToInt(player.Car.Speed * 3.6f);
            if (km != lastSpeed)
            {
                lastSpeed = km;
                speed.text = $"{km:000}";
                gear.text = player.Car.ForwardSpeed < -.4f ? "R" : $"{Mathf.Clamp(km / 30 + 1, 1, 6)}";
            }

            float nitro = player.Car.Nitro;
            Width(nitroBar, Mathf.Max(0f, nitro * 249f));
            Width(tachBar, Mathf.Clamp01(km / 198f) * 249);
            boostHalo.color = player.Car.Boosting ? new Color(Mint.r, Mint.g, Mint.b, .105f) : Clear;
            nitroLabel.text = player.Car.Boosting ? "NITRO ACTIVE" : $"{nitro * 100f:00}%  NITRO";
            float condition = player.Car.Condition;
            Width(conditionBar, condition * 249f);
            conditionFill.color = condition < .35f ? Danger : condition < .65f ? Amber : Paper;
            conditionLabel.text = $"{condition * 100f:00}%  CAR CONDITION";
            notice.text = race.Hint;
            raceTime.text = Clock(race.OfficialTime);
            best.text = player.Progress.BestLap > 0 ? Clock(player.Progress.BestLap) : "—";
            float remaining = race.TimeLimit - race.TimeElapsed;
            timerLimit.text = remaining < 29.5f && !race.Ended ? $"TIME LEFT {Mathf.Max(0, Mathf.CeilToInt(remaining)):00}s" : string.Empty;
            countdown.text = race.Countdown > 0 ? race.Countdown.ToString() :
                race.StartFlash > 0 ? "GO" : race.Ended ? "FINISH" : string.Empty;

            mapTick -= Time.unscaledDeltaTime;
            if (mapTick > 0)
                return;
            mapTick = .09f;
            minimap.SetVerticesDirty();
            for (int i = 0; i < leaderText.Length; i++)
            {
                RaceDirector.Entry entry = race.Ranking[i];
                leaderText[i].text = $"{i + 1:00}    {Championship.Names[entry.Id]}";
                leaderText[i].color = entry.Id == 0 ? Mint : Grey;
            }
        }

        private void Title()
        {
            Artwork(0f);
            Paint(frame, "Title display line", 74, 82, 409, 1, Border);
            Text(frame, "Series name", "THREE-ROUND ARCADE CHAMPIONSHIP", 75, 104, 505, 26, 15, Mint);
            Text(frame, "Switchback", "SWITCHBACK", 66, 138, 747, 126, 107, Paper, true);
            Text(frame, "Circuit", "CIRCUIT", 66, 234, 680, 121, 107, Paper, true);
            Text(frame, "Game description", "Six drivers. Three circuits.\nRace for the most points.", 75, 368, 505, 65, 22, Paper);
            first = Control(frame, "Start championship", 75, 469, 285, 56, () => Championship.Start(), Mint);
            Control(frame, "Quit", 374, 469, 104, 56, Application.Quit);
            Button level = null;
            level = Control(frame, "Difficulty", 492, 469, 236, 56, () =>
            {
                RaceSettings.Cycle();
                ShowLevel();
            });
            ShowLevel();
            void ShowLevel() => level.GetComponentInChildren<Text>().text = $"Difficulty: {RaceSettings.Level}";
            for (int i = 0; i < Championship.Tracks.Length; i++)
            {
                LapRecording saved = LapRecords.Load(i);
                Text(frame, "Saved best lap", saved == null ? "no record" : Clock(saved.time), 75 + i * 136.5f, 652, 130, 20, 13, Mint);
            }
            Text(frame, "Practice", "PRACTICE A CIRCUIT", 75, 574, 380, 22, 14, Grey);
            Control(frame, "Redline", 75, 603, 125, 45, () => Championship.Start(0, true));
            Control(frame, "Dockside", 211, 603, 127, 45, () => Championship.Start(1, true));
            Control(frame, "Northpass", 348, 603, 130, 45, () => Championship.Start(2, true));
            Text(frame, "Menu key guide", "WASD  /  SPACE DRIFT  /  SHIFT NITRO  /  C CAMERA", 76, 688, 520, 24, 14, Grey);
        }

        private void RaceHud()
        {
            boostHalo = Paint(frame, "Nitro screen edge", 0, 0, 1366, 6, Clear);
            var metrics = Paint(frame, "Race metrics", 26, 23, 494, 105, Hud).rectTransform;
            Paint(metrics, "Metrics accent", 0, 0, 494, 2, Mint);
            Label(metrics, "POSITION", 16, 11, 101);
            position = Text(metrics, "Live position", "00", 16, 31, 80, 66, 54, Paper, true);
            Text(metrics, "Field size", "/ 06", 68, 56, 63, 21, 14, Grey);
            Label(metrics, "LAP", 131, 11, 102);
            lap = Text(metrics, "Live lap", "1 / 2", 131, 34, 108, 55, 37, Paper, true);
            Label(metrics, "RACE TIME", 246, 11, 125);
            raceTime = Text(metrics, "Live race time", "0:00.00", 246, 42, 140, 32, 24, Paper, true);
            Label(metrics, "BEST LAP", 373, 11, 117);
            best = Text(metrics, "Best lap time", "—", 373, 42, 115, 32, 24, Paper, true);

            var standings = Paint(frame, "Standings panel", 1157, 23, 184, 179, Hud).rectTransform;
            Label(standings, "LIVE ORDER", 16, 13, 135);
            for (int i = 0; i < leaderText.Length; i++)
                leaderText[i] = Text(standings, "Driver", "", 15, 41 + i * 20, 158, 20, 14, Grey);

            var map = Paint(frame, "Map panel", 26, 513, 244, 222, Hud).rectTransform;
            Label(map, race.Track.Title.ToUpperInvariant(), 13, 14, 217);
            var mapRect = Rect(map, "Track minimap", 21, 41, 202, 149);
            minimap = mapRect.gameObject.AddComponent<Minimap>();
            minimap.raycastTarget = false;
            minimap.Bind(race);
            Text(map, "Round number", $"ROUND {race.Track.Round + 1} / 3", 14, 194, 191, 19, 13, Mint);

            var dash = Paint(frame, "Dashboard", 1064, 500, 277, 236, Hud).rectTransform;
            Paint(dash, "Dashboard accent", 0, 0, 277, 2, Mint);
            speed = Text(dash, "Speed in kilometers per hour", "000", 12, 7, 174, 95, 80, Paper, true);
            Label(dash, "KM/H", 161, 57, 70);
            Label(dash, "GEAR", 215, 19, 53);
            gear = Text(dash, "Gear", "1", 217, 40, 52, 52, 39, Mint, true);
            Paint(dash, "Speed scale", 13, 105, 249, 4, Border);
            tachBar = Paint(dash, "Speed bar", 13, 105, 0, 4, Paper).rectTransform;
            for (int i = 1; i < 8; i++)
                Paint(dash, "Scale divider", 13 + i * 31, 105, 1, 5, Ink);
            nitroLabel = Text(dash, "Nitro status", "52%  NITRO", 13, 125, 245, 25, 14, Mint);
            Paint(dash, "Nitro track", 13, 156, 249, 10, Border);
            nitroBar = Paint(dash, "Nitro charge", 13, 156, 139, 10, Mint).rectTransform;
            Text(dash, "Nitro binding", "SHIFT TO BOOST", 13, 174, 246, 20, 11, Grey);

            conditionLabel = Text(dash, "Car condition status", "100%  CAR CONDITION", 13, 196, 249, 20, 12, Grey);
            Paint(dash, "Condition track", 13, 218, 249, 6, Border);
            conditionFill = Paint(dash, "Condition bar", 13, 218, 249, 6, Paper);
            conditionBar = conditionFill.rectTransform;

            countdown = Text(frame, "Start and finish banner", "", 372, 172, 622, 164, 133, Mint, true, TextAnchor.MiddleCenter);
            timerLimit = Text(frame, "Time limit", "", 453, 28, 460, 23, 15, Amber, false, TextAnchor.UpperCenter);
            notice = Text(frame, "Race feedback", "", 340, 653, 690, 33, 21, Amber, true, TextAnchor.MiddleCenter);
            Paint(frame, "Control guide", 421, 703, 524, 32, Hud);
            Text(frame, "Controls", "WASD DRIVE   SPACE DRIFT   R RECOVER   C CAMERA   ESC PAUSE", 422, 708, 523, 22, 13,
                Grey, false, TextAnchor.MiddleCenter);
            PausePanel();
        }

        private void Results()
        {
            Artwork(.48f);
            if (!Championship.HasResult)
            {
                Text(frame, "Empty result", "NO RACE RECORDED", 70, 180, 710, 110, 69, Paper, true);
                first = Control(frame, "Main menu", 75, 375, 182, 52, Championship.Menu, Mint);
                return;
            }

            int[] board = Championship.Standings();
            bool overall = Championship.Final && !Championship.Practice;
            bool champion = overall && board[0] == 0;
            string headline = champion ? "SERIES CHAMPION" :
                overall ? "SERIES COMPLETE" :
                Championship.Dnf ? "DID NOT FINISH" : "RACE COMPLETE";
            Text(frame, "Result context", Championship.Practice ? "PRACTICE SESSION" : $"CHAMPIONSHIP  /  ROUND {Championship.Round + 1} OF 3",
                75, 109, 611, 31, 16, Mint);
            Text(frame, "Result title", headline, 67, 148, 760, 115, 77, Paper, true);
            ResultStat("FINISH", Championship.Dnf ? "DNF" : $"P{Championship.Position}", 76);
            ResultStat("RACE TIME", Clock(Championship.Time), 235);
            ResultStat("BEST LAP", Championship.BestLap > 0 ? Clock(Championship.BestLap) : "—", 438);
            if (Championship.NewRecord)
            {
                Paint(frame, "Record badge", 438, 421, 172, 32, Mint);
                Text(frame, "New record", "NEW LAP RECORD", 438, 421, 172, 32, 17, Ink, false, TextAnchor.MiddleCenter);
            }
            if (overall)
                ResultStat("SERIES RANK", $"P{Array.IndexOf(board, 0) + 1}", 646);

            Paint(frame, "Results accent", 74, 406, 536, 1, Border);
            if (Championship.Practice)
                first = Control(frame, "Run again", 75, 445, 175, 50, Championship.Retry, Mint);
            else if (!Championship.Final)
            {
                first = Control(frame, "Next round", 75, 445, 175, 50, Championship.Next, Mint);
                Control(frame, "Retry race", 265, 445, 160, 50, Championship.Retry);
            }
            else
                first = Control(frame, "New championship", 75, 445, 253, 50, () => Championship.Start(), Mint);
            Control(frame, "Main menu", 75, 512, 175, 46, Championship.Menu);

            var panel = Paint(frame, "Result board", 879, 111, 406, 539, new Color32(11, 24, 29, 236)).rectTransform;
            Paint(panel, "Result board accent", 0, 0, 406, 2, Mint);
            Text(panel, "Board title", overall ? "CHAMPIONSHIP TABLE" : "FINISHING ORDER", 23, 22, 347, 54, 34, Paper, true);
            Label(panel, "POS     DRIVER", 24, 83, 226);
            Label(panel, Championship.Practice ? "" : "POINTS", 301, 83, 98);
            int[] rows = overall ? board : Championship.Order;
            for (int place = 0; place < rows.Length; place++)
            {
                int driver = rows[place];
                float y = 116 + place * 58;
                Color shade = driver == 0 ? new Color32(35, 77, 70, 255) :
                    place % 2 == 0 ? new Color32(29, 49, 53, 255) : Panel;
                Paint(panel, "Results row", 19, y, 368, 49, shade);
                Text(panel, "Result placement", $"{place + 1:00}", 29, y + 8, 58, 30, 21, Grey);
                Text(panel, "Driver name", Championship.Names[driver], 103, y + 7, 155, 36, 28, driver == 0 ? Mint : Paper, true);
                if (!Championship.Practice)
                {
                    int points = overall ? Championship.Points(driver) : Championship.Earned(place, driver);
                    Text(panel, "Score", $"{points:00}", 313, y + 8, 62, 29, 21, Grey);
                }
            }
        }

        private void ResultStat(string label, string value, int x)
        {
            Label(frame, label, x, 295, 194);
            Text(frame, "Result " + label, value, x, 324, 205, 69, 53, Paper, true);
        }

        private void PausePanel()
        {
            var shade = Paint(frame, "Pause shade", 0, 0, 1366, 768, new Color(0, .02f, .025f, .77f));
            shade.raycastTarget = true;
            var card = Paint(shade.transform, "Pause panel", 422, 182, 522, 398, Panel).rectTransform;
            Paint(card, "Pause accent", 0, 0, 522, 3, Mint);
            Text(card, "Pause title", "RACE PAUSED", 39, 41, 443, 72, 58, Paper, true);
            Text(card, "Pause detail", "ESC resumes driving.", 41, 122, 420, 29, 16, Grey);
            resume = Control(card, "Resume race", 39, 184, 444, 58, race.Resume, Mint);
            Control(card, "Restart race", 39, 271, 211, 52, race.RestartRace);
            Control(card, "Main menu", 267, 271, 216, 52, Championship.Menu);
            pauseOverlay = shade.gameObject;
            pauseOverlay.SetActive(false);
        }

        private void Artwork(float darkness)
        {
            var holder = Paint(frame, "Cover frame", 0, 0, 1366, 768, Ink).rectTransform;
            holder.gameObject.AddComponent<RectMask2D>();
            var image = Paint(holder, "Switchback cover", 0, 0, 1366, 768, Color.white);
            image.sprite = cover;
            var rect = image.rectTransform;
            rect.pivot = rect.anchorMin = rect.anchorMax = Vector2.one * .5f;
            rect.anchoredPosition = Vector2.zero;
            var fit = image.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = cover.rect.width / cover.rect.height;
            if (darkness > 0)
                Paint(frame, "Cover dim", 0, 0, 1366, 768, new Color(0, .025f, .036f, darkness));
        }

        private void Label(Transform parent, string value, float x, float y, float width) =>
            Text(parent, value, value, x, y, width, 22, 13, Grey);

        private Button Control(Transform parent, string label, float x, float y, float w, float h,
            Action action, Color? primary = null)
        {
            var image = Paint(parent, label, x, y, w, h, Color.white);
            image.raycastTarget = true;
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = primary ?? Panel;
            colors.highlightedColor = primary.HasValue ? Color.Lerp(primary.Value, Color.white, .2f) : Border;
            colors.selectedColor = colors.highlightedColor;
            colors.pressedColor = primary.HasValue ? Color.Lerp(primary.Value, Ink, .32f) : Border;
            colors.fadeDuration = .07f;
            button.colors = colors;
            button.onClick.AddListener(() => action());
            Text(image.transform, "Caption", label, 0, 0, w, h, 16,
                primary.HasValue ? Ink : Paper, false, TextAnchor.MiddleCenter);
            return button;
        }

        private Text Text(Transform parent, string name, string content, float x, float y, float w, float h,
            int size, Color color, bool heavy = false, TextAnchor alignment = TextAnchor.UpperLeft)
        {
            var text = Rect(parent, name, x, y, w, h).gameObject.AddComponent<Text>();
            text.font = heavy ? displayFont : monoFont;
            text.color = color;
            text.fontSize = size;
            text.text = content;
            text.alignment = alignment;
            text.raycastTarget = false;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        private static Image Paint(Transform parent, string name, float x, float y, float w, float h, Color color)
        {
            var image = Rect(parent, name, x, y, w, h).gameObject.AddComponent<Image>();
            image.raycastTarget = false;
            image.color = color;
            return image;
        }

        private static RectTransform Rect(Transform parent, string name, float x, float y, float w, float h)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = r.pivot = Vector2.up;
            r.anchoredPosition = new Vector2(x, -y);
            r.sizeDelta = new Vector2(w, h);
            return r;
        }

        private static void Width(RectTransform rect, float width) => rect.sizeDelta = new Vector2(width, rect.sizeDelta.y);
        private static string Clock(float seconds) => $"{(int)(seconds / 60)}:{seconds % 60:00.00}";
    }
}
