using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Labyrinth
{
    public sealed class LabyrinthDisplay : MonoBehaviour
    {
        public enum Action { None, Primary, Restart }

        static readonly Color Panel = new Color32(18, 22, 24, 250);
        static readonly Color Inset = new Color32(30, 36, 38, 255);
        static readonly Color Ink = new Color32(248, 239, 216, 255);
        static readonly Color Muted = new Color32(195, 186, 166, 255);
        static readonly Color Gold = new Color32(244, 187, 101, 255);
        static readonly Color Teal = new Color32(120, 222, 176, 255);
        static readonly Color Red = new Color32(255, 125, 112, 255);
        static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

        LabyrinthGame game;
        Transform head;
        bool vr;
        float distance;
        Canvas canvas;
        RectTransform menu, hud;
        Image accent, primary, restart, hudBackground, crosshair;
        readonly Image[] aimDots = new Image[2];
        readonly Action[] aimed = new Action[2];
        Text eyebrow, title, summary, instructions, primaryLabel, prompt, lives, time;
        Material worldUI;
        Font font, inscriptionFont;
        AudioSource audioSource;
        AudioClip startSound, damageSound, winSound, loseSound;
#if UNITY_ANDROID && !UNITY_EDITOR
        readonly float[] audioOutputSamples = new float[256];
#endif
        LabyrinthGame.RunState? shownState;
        float damagedAt = float.NegativeInfinity;
        float trackingPromptUntil;

        public void Initialize(LabyrinthGame run, Transform trackedHead, bool headsetMode, float menuDistance)
        {
            game = run;
            head = trackedHead;
            vr = headsetMode;
            distance = menuDistance;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            inscriptionFont = Resources.Load<Font>("LabyrinthFonts/Cinzel-Bold");
            var canvasObject = new GameObject("Labyrinth UI", typeof(RectTransform), typeof(Canvas));
            canvasObject.transform.SetParent(transform, false);
            canvas = canvasObject.GetComponent<Canvas>();
            canvas.sortingOrder = 20;
            var root = (RectTransform)canvas.transform;
            if (vr)
            {
                canvas.renderMode = RenderMode.WorldSpace;
                canvas.worldCamera = head.GetComponent<Camera>();
                root.sizeDelta = new Vector2(960f, 1080f);
                var shader = Resources.Load<Shader>("LabyrinthWorldUI");
                if (shader) worldUI = new Material(shader);
            }
            else
            {
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                var scaler = canvasObject.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(960f, 540f);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
                crosshair = Block(root, "Aim", Center, Vector2.zero, new Vector2(4, 4),
                    new Color(1f, 0.95f, 0.85f, 0.6f));
            }

            BuildMenu(root);
            BuildHud(root);
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0;
            audioSource.volume = 0.6f;
            startSound = Cue("Enter maze", 330f, 440f);
            damageSound = Resources.Load<AudioClip>("LabyrinthAudio/Damage");
            winSound = Cue("Escape", 392f, 494f, 659f);
            loseSound = Cue("Out of lives", 294f, 220f, 147f);
            game.onDamage.AddListener(OnDamage);
            game.onWin.AddListener(OnWin);
            game.onLose.AddListener(OnLose);
            if (vr) PlaceMenu(true);
            Refresh();
        }

        void BuildMenu(RectTransform root)
        {
            menu = Block(root, "Run menu", Center, Vector2.zero, new Vector2(710, 394), Panel).rectTransform;
            accent = Block(menu, "Accent", Center, new Vector2(0, 194), new Vector2(710, 6), Gold);
            eyebrow = Label(menu, "Status", "", 22, Gold, 154, 0, 40, 624, typeface: inscriptionFont);
            title = Label(menu, "Title", "", 61, Ink, 99, 0, 88, 624, FontStyle.Bold, inscriptionFont);
            summary = Label(menu, "Summary", "", 27, Ink, 39, 0, 44, 624);
            Block(menu, "Instructions background", Center, new Vector2(0, -47), new Vector2(624, 100), Inset);
            instructions = Label(menu, "Instructions", "", 23, Ink, -47, 0, 88, 592);
            primary = Block(menu, "Primary action", Center, new Vector2(-161, -124), new Vector2(302, 52), Gold);
            primaryLabel = Label(primary.rectTransform, "Label", "", 24, Panel, 0, 0, 50, 294, FontStyle.Bold);
            restart = Block(menu, "Restart action", Center, new Vector2(161, -124), new Vector2(302, 52), Inset);
            Label(restart.rectTransform, "Label", "Restart", 24, Ink, 0, 0, 50, 294, FontStyle.Bold);
            prompt = Label(menu, "Input hint", "", 20, Muted, -173, 0, 40, 624);
            if (vr)
            {
                for (int i = 0; i < aimDots.Length; i++)
                    aimDots[i] = Block(menu, "Controller aim", Center, Vector2.zero, new Vector2(12, 12), Teal);
            }
        }

        void BuildHud(RectTransform root)
        {
            var anchor = vr ? Center : new Vector2(0.5f, 1f);
            var offset = new Vector2(0, vr ? -470f : -38f);
            hudBackground = Block(root, "Run HUD", anchor, offset, new Vector2(416, 56), Panel);
            hud = hudBackground.rectTransform;
            if (vr) hud.localScale = Vector3.one * 1.5f;
            lives = Label(hud, "Lives", "", 28, Gold, 0, -124, 52, 148, FontStyle.Bold, inscriptionFont);
            Block(hud, "Divider", Center, new Vector2(-44, 0), new Vector2(2, 26), Muted);
            time = Label(hud, "Elapsed time", "", 27, Ink, 0, 22, 52, 120);
            Label(hud, "Pause shortcut", vr ? "X  Pause" : "Esc  Pause", 21, Muted, 0, 142, 52, 125);
        }

        public void PlaceMenu(bool force)
        {
            var root = (RectTransform)canvas.transform;
            var toMenu = root.position - head.position;
            if (!force && Mathf.Abs(toMenu.magnitude - distance) < 0.24f &&
                Vector3.Angle(head.forward, toMenu) < 42f) return;

            var euler = head.eulerAngles;
            var rotation = Quaternion.Euler(Mathf.Clamp(Mathf.DeltaAngle(0, euler.x), -55, 55), euler.y, 0);
            root.SetPositionAndRotation(head.position + rotation * Vector3.forward * distance, rotation);
            root.localScale = Vector3.one * (distance * 0.00116f);
        }

        public Action PointDesktop(Vector2 point)
        {
            aimed[0] = RectTransformUtility.RectangleContainsScreenPoint(primary.rectTransform, point)
                ? Action.Primary
                : (restart.gameObject.activeSelf && RectTransformUtility.RectangleContainsScreenPoint(restart.rectTransform, point)
                    ? Action.Restart : Action.None);
            return aimed[0];
        }

        public Action PointController(Ray? pointer, int hand)
        {
            var dot = aimDots[hand];
            dot.gameObject.SetActive(false);
            aimed[hand] = Action.None;
            if (!pointer.HasValue) return Action.None;

            var ray = pointer.Value;
            var plane = new Plane(-menu.forward, menu.position);
            if (!plane.Raycast(ray, out float reach) || reach > 3f) return Action.None;
            var point = ray.GetPoint(reach);
            var local = menu.InverseTransformPoint(point);
            if (!menu.rect.Contains(local)) return Action.None;

            dot.rectTransform.anchoredPosition = local;
            dot.gameObject.SetActive(true);
            if (primary.rectTransform.rect.Contains(primary.rectTransform.InverseTransformPoint(point)))
                aimed[hand] = Action.Primary;
            else if (restart.gameObject.activeSelf && restart.rectTransform.rect.Contains(restart.rectTransform.InverseTransformPoint(point)))
                aimed[hand] = Action.Restart;
            return aimed[hand];
        }

        public void ShowTrackingPrompt() { trackingPromptUntil = Time.unscaledTime + 3f; }

        public void PlayStartCue() { PlayCue(startSound); }

        public void Refresh()
        {
            if (shownState != game.State)
            {
                SetState();
                shownState = game.State;
            }
            if (game.IsPlaying)
            {
                if (vr)
                {
                    var root = canvas.transform;
                    root.SetPositionAndRotation(head.position + head.forward * distance, head.rotation);
                    root.localScale = Vector3.one * (distance * 0.00116f);
                }
                var elapsed = Clock(game.Elapsed);
                if (time.text != elapsed) time.text = elapsed;
                var health = $"Lives  {game.Lives}";
                if (lives.text != health) lives.text = health;
                float flash = 1f - Mathf.Clamp01((Time.unscaledTime - damagedAt) / 0.55f);
                hudBackground.color = Color.Lerp(Panel, new Color32(115, 35, 32, 255), flash);
                lives.color = Color.Lerp(Gold, Red, flash);
            }
            else
            {
                if (vr)
                    prompt.text = Time.unscaledTime < trackingPromptUntil
                        ? "Wait for headset tracking to resume" : "Aim and press a trigger, or press A to select";
                primary.color = IsAimed(Action.Primary) ? Ink : accent.color;
                restart.color = IsAimed(Action.Restart) ? new Color32(65, 73, 73, 255) : Inset;
            }
            aimed[0] = aimed[1] = Action.None;
        }

        void SetState()
        {
            menu.gameObject.SetActive(!game.IsPlaying);
            hud.gameObject.SetActive(game.IsPlaying);
            if (crosshair) crosshair.gameObject.SetActive(game.IsPlaying);
            if (game.IsPlaying)
            {
                if (shownState != LabyrinthGame.RunState.Paused) damagedAt = float.NegativeInfinity;
                trackingPromptUntil = 0;
                return;
            }

            var result = $"{Clock(game.Elapsed)} elapsed  /  {game.Lives} lives left";
            bool paused = game.State == LabyrinthGame.RunState.Paused;
            restart.gameObject.SetActive(paused);
            primary.rectTransform.anchoredPosition = new Vector2(paused ? -161 : 0, -124);
            accent.color = Gold;
            switch (game.State)
            {
                case LabyrinthGame.RunState.Ready:
                    eyebrow.text = "MAZE ESCAPE";
                    title.text = "Labyrinth";
                    summary.text = "Reach the green exit. Keep clear of red lasers.";
                    primaryLabel.text = "Enter the maze";
                    break;
                case LabyrinthGame.RunState.Paused:
                    eyebrow.text = "RUN ON HOLD";
                    title.text = "Paused";
                    summary.text = result;
                    primaryLabel.text = "Resume";
                    break;
                case LabyrinthGame.RunState.Won:
                    eyebrow.text = "RUN COMPLETE";
                    title.text = "You escaped";
                    summary.text = result;
                    accent.color = Teal;
                    primaryLabel.text = "Play again";
                    break;
                case LabyrinthGame.RunState.Lost:
                    eyebrow.text = "RUN ENDED";
                    title.text = "Out of lives";
                    summary.text = $"{Clock(game.Elapsed)} elapsed";
                    accent.color = Red;
                    primaryLabel.text = "Try again";
                    break;
            }
            eyebrow.color = accent.color;
            instructions.text = vr
                ? "Left stick  Move     /     Right stick  Snap turn\nStand upright to start. Crouch under the orange beam."
                : "WASD  Move    /    Q E  Turn    /    Hold right mouse  Look\nHold Ctrl  Duck under the orange beam";
            prompt.text = paused ? "Enter or Esc  Resume   /   R  Restart" : "Enter  Select";
        }

        bool IsAimed(Action action) { return aimed[0] == action || aimed[1] == action; }

        static string Clock(float seconds)
        {
            int tenths = Mathf.FloorToInt(seconds * 10f);
            return $"{tenths / 600:00}:{tenths / 10 % 60:00}.{tenths % 10}";
        }

        void OnDamage()
        {
            damagedAt = Time.unscaledTime;
            if (damageSound) PlayCue(damageSound);
        }

        void OnWin() { PlayCue(winSound); }
        void OnLose() { StartCoroutine(PlayLossCue()); }

        IEnumerator PlayLossCue()
        {
            if (damageSound) yield return new WaitForSecondsRealtime(damageSound.length);
            if (game.State == LabyrinthGame.RunState.Lost) PlayCue(loseSound);
        }

        void PlayCue(AudioClip cue)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            bool outputWasRunning = AudioSettings.Mobile.audioOutputStarted;
            bool muted = AudioSettings.Mobile.muteState;
            if (!outputWasRunning && !muted)
                AudioSettings.Mobile.StartAudioOutput();

            var config = AudioSettings.GetConfiguration();
            Debug.Log($"[LabyrinthAudio] v{Application.version}, cue={cue.name}, load={cue.loadState}, " +
                $"outputBefore={outputWasRunning}, outputAfter={AudioSettings.Mobile.audioOutputStarted}, " +
                $"muted={muted}, listenerPaused={AudioListener.pause}, listenerVolume={AudioListener.volume:F2}, " +
                $"sampleRate={config.sampleRate}, speakers={config.speakerMode}");
            if (cue == startSound || cue == damageSound)
                StartCoroutine(MeasureAudioOutput(cue.name, AudioSettings.dspTime));
#endif
            audioSource.PlayOneShot(cue);
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        IEnumerator MeasureAudioOutput(string cueName, double initialDspTime)
        {
            float peak = 0f;
            float deadline = Time.realtimeSinceStartup + 0.45f;
            do
            {
                yield return null;
                AudioListener.GetOutputData(audioOutputSamples, 0);
                foreach (float sample in audioOutputSamples)
                    peak = Mathf.Max(peak, Mathf.Abs(sample));
            } while (Time.realtimeSinceStartup < deadline);

            Debug.Log($"[LabyrinthAudio] cue={cueName}, mixerPeak={peak:F4}, " +
                $"dspAdvance={AudioSettings.dspTime - initialDspTime:F3}, output={AudioSettings.Mobile.audioOutputStarted}");
        }
#endif

        static AudioClip Cue(string name, params float[] notes)
        {
            const int rate = 24000;
            const int samplesPerNote = rate / 9;
            var samples = new float[samplesPerNote * notes.Length];
            for (int note = 0; note < notes.Length; note++)
            {
                for (int sample = 0; sample < samplesPerNote; sample++)
                {
                    float t = (float)sample / samplesPerNote;
                    float envelope = Mathf.Min(t * 24f, 1f) * (1f - t) * (1f - t);
                    float phase = 2f * Mathf.PI * notes[note] * sample / rate;
                    samples[note * samplesPerNote + sample] = envelope * (Mathf.Sin(phase) + 0.2f * Mathf.Sin(phase * 2f));
                }
            }
            var clip = AudioClip.Create(name, samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        Image Block(RectTransform parent, string name, Vector2 anchor, Vector2 offset, Vector2 size, Color color)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            Position(image.rectTransform, parent, anchor, offset, size);
            image.color = color;
            image.raycastTarget = false;
            if (worldUI) image.material = worldUI;
            return image;
        }

        Text Label(RectTransform parent, string name, string value, int size, Color color, float y, float x,
            float height, float width, FontStyle style = FontStyle.Normal, Font typeface = null)
        {
            var label = new GameObject(name, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            Position(label.rectTransform, parent, Center, new Vector2(x, y), new Vector2(width, height));
            label.alignment = TextAnchor.MiddleCenter;
            label.font = typeface ? typeface : font;
            label.fontSize = size;
            label.fontStyle = typeface ? FontStyle.Normal : style;
            label.color = color;
            label.text = value;
            label.raycastTarget = false;
            if (worldUI) label.material = worldUI;
            return label;
        }

        static void Position(RectTransform rect, RectTransform parent, Vector2 anchor, Vector2 offset, Vector2 size)
        {
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.anchoredPosition = offset;
            rect.sizeDelta = size;
        }

        void OnDestroy()
        {
            if (game)
            {
                game.onDamage.RemoveListener(OnDamage);
                game.onWin.RemoveListener(OnWin);
                game.onLose.RemoveListener(OnLose);
            }
            if (worldUI) Destroy(worldUI);
            if (winSound) Destroy(winSound);
            if (loseSound) Destroy(loseSound);
        }
    }
}
