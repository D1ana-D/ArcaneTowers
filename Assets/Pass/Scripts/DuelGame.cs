using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace ATBridge
{
    public interface IStage
    {
        void Pic(string sprite, double x, double y, double w, double h, bool flip, double alpha);
        void Box(double x, double y, double w, double h, string hex, double alpha, double radius);
        void Oval(double x, double y, double w, double h, string hex, double alpha);
        void Label(string text, double x, double y, int size, string hex);
        void Cue(string key);
    }

    [DisallowMultipleComponent]
    public sealed class DuelGame : MonoBehaviour, IStage
    {
        readonly Match game = new Match();
        readonly Dictionary<string, Texture2D> sprites = new Dictionary<string, Texture2D>();
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        readonly Dictionary<string, Color> colors = new Dictionary<string, Color>();
        readonly Dictionary<string, float> played = new Dictionary<string, float>();
        AudioSource music, sounds;
        GUIStyle label;
        Font face;
        Texture2D circle;
        float scale, left, top;
        double accumulated;
        bool running;

        void Awake()
        {
            Camera view = gameObject.AddComponent<Camera>();
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = new Color(0.035f, 0.062f, 0.09f);
            view.cullingMask = 0;
            gameObject.AddComponent<AudioListener>();
            music = gameObject.AddComponent<AudioSource>();
            sounds = gameObject.AddComponent<AudioSource>();
            foreach (var tex in Resources.LoadAll<Texture2D>("ATDuel")) sprites[tex.name] = tex;
            foreach (var clip in Resources.LoadAll<AudioClip>("ATDuel")) clips[clip.name] = clip;
            face = Resources.Load<Font>("ATDuel/DejaVuSans-Bold");
            music.loop = true;
            music.volume = 0.32f;
            if (clips.TryGetValue("music", out var theme)) music.clip = theme;
            circle = new Texture2D(96, 96, TextureFormat.RGBA32, false);
            for (int j = 0; j < 96; j++)
                for (int i = 0; i < 96; i++)
                {
                    float d = new Vector2(i - 47.5f, j - 47.5f).magnitude;
                    circle.SetPixel(i, j, new Color(1, 1, 1, Mathf.Clamp01(47.5f - d)));
                }
            circle.Apply(false, true);
            game.g = this;
            game.Reset(false);
        }

        void Fit()
        {
            scale = Mathf.Max(0.001f, Mathf.Min(Screen.width / 1600f, Screen.height / 900f));
            left = (Screen.width - 1600 * scale) * 0.5f;
            top = (Screen.height - 900 * scale) * 0.5f;
        }

        void Pointer(float x, float y, bool click, bool cancel)
        {
            game.mouseX = (x - left) / scale;
            game.mouseY = (Screen.height - y - top) / scale;
            if (click) game.Click(game.mouseX, game.mouseY);
            if (cancel) game.selected = -1;
        }

        void Controls()
        {
#if ENABLE_INPUT_SYSTEM
            var mouse = Mouse.current;
            if (mouse != null)
            {
                Vector2 p = mouse.position.ReadValue();
                Pointer(p.x, p.y, mouse.leftButton.wasPressedThisFrame, mouse.rightButton.wasPressedThisFrame);
            }
            var keys = Keyboard.current;
            if (keys == null) return;
            if (keys.digit1Key.wasPressedThisFrame) game.Key("1");
            if (keys.digit2Key.wasPressedThisFrame) game.Key("2");
            if (keys.digit3Key.wasPressedThisFrame) game.Key("3");
            if (keys.digit4Key.wasPressedThisFrame) game.Key("4");
            if (keys.enterKey.wasPressedThisFrame) game.Key("enter");
            if (keys.spaceKey.wasPressedThisFrame) game.Key("space");
            if (keys.escapeKey.wasPressedThisFrame) game.Key("esc");
            if (keys.mKey.wasPressedThisFrame) game.Key("m");
#else
            Vector3 p = Input.mousePosition;
            Pointer(p.x, p.y, Input.GetMouseButtonDown(0), Input.GetMouseButtonDown(1));
            if (Input.GetKeyDown(KeyCode.Alpha1)) game.Key("1");
            if (Input.GetKeyDown(KeyCode.Alpha2)) game.Key("2");
            if (Input.GetKeyDown(KeyCode.Alpha3)) game.Key("3");
            if (Input.GetKeyDown(KeyCode.Alpha4)) game.Key("4");
            if (Input.GetKeyDown(KeyCode.Return)) game.Key("enter");
            if (Input.GetKeyDown(KeyCode.Space)) game.Key("space");
            if (Input.GetKeyDown(KeyCode.Escape)) game.Key("esc");
            if (Input.GetKeyDown(KeyCode.M)) game.Key("m");
#endif
        }

        void Update()
        {
            Fit();
            Controls();
            if (game.state == Match.Playing)
            {
                accumulated += Mathf.Min(Time.unscaledDeltaTime, 0.25f);
                while (accumulated >= 1.0 / Match.Hz)
                {
                    game.Step();
                    accumulated -= 1.0 / Match.Hz;
                }
            }
            else accumulated = 0;
            sounds.mute = game.muted;
            music.mute = game.muted;
            music.pitch = game.Seconds() <= 60 ? 1.1f : 1f;
            bool active = game.state == Match.Playing;
            if (active != running)
            {
                if (active && music.clip != null) music.Play();
                else music.Stop();
                running = active;
            }
        }

        public void Cue(string key)
        {
            if (game.muted || !clips.TryGetValue(key, out var clip)) return;
            if (played.TryGetValue(key, out float last) && Time.unscaledTime - last < 0.06f) return;
            played[key] = Time.unscaledTime;
            sounds.PlayOneShot(clip, 0.62f);
        }

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            Fit();
            if (label == null)
            {
                label = new GUIStyle(GUI.skin.label);
                label.alignment = TextAnchor.MiddleCenter;
                label.padding = new RectOffset(0, 0, 0, 0);
                label.wordWrap = false;
                if (face != null) label.font = face;
            }
            Color old = GUI.color;
            GUI.color = Color.white;
            game.Draw();
            GUI.color = old;
        }

        Color Tint(string hex, double opacity)
        {
            if (!colors.TryGetValue(hex, out Color c))
            {
                ColorUtility.TryParseHtmlString("#" + hex, out c);
                colors[hex] = c;
            }
            c.a = Mathf.Clamp01((float)opacity);
            return c;
        }

        Rect Area(double x, double y, double w, double h)
        {
            return new Rect(left + (float)x * scale, top + (float)y * scale, (float)w * scale, (float)h * scale);
        }

        public void Pic(string sprite, double x, double y, double w, double h, bool flip, double alpha)
        {
            if (!sprites.TryGetValue(sprite, out Texture2D tex)) return;
            if (w <= 0) w = h * tex.width / tex.height;
            GUI.color = new Color(1, 1, 1, (float)alpha);
            Rect uv = flip ? new Rect(1, 0, -1, 1) : new Rect(0, 0, 1, 1);
            GUI.DrawTextureWithTexCoords(Area(x - w / 2, y - h / 2, w, h), tex, uv, true);
            GUI.color = Color.white;
        }

        public void Box(double x, double y, double w, double h, string hex, double alpha, double radius)
        {
            if (w <= 0 || h <= 0) return;
            var rect = Area(x, y, w, h);
            float r = Mathf.Min((float)radius * scale, Mathf.Min(rect.width, rect.height) / 2);
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, Tint(hex, alpha), 0, r);
        }

        public void Oval(double x, double y, double w, double h, string hex, double alpha)
        {
            GUI.color = Tint(hex, alpha);
            GUI.DrawTexture(Area(x - w / 2, y - h / 2, w, h), circle);
            GUI.color = Color.white;
        }

        public void Label(string text, double x, double y, int size, string hex)
        {
            label.fontSize = Mathf.Max(1, Mathf.RoundToInt(scale * size));
            label.normal.textColor = Tint(hex, 1);
            GUI.Label(Area(x - 400, y - size, 800, size * 2), text, label);
        }

        void OnApplicationFocus(bool focused)
        {
            if (!focused && game.state == Match.Playing) game.Key("space");
        }

        void OnDestroy()
        {
            if (circle != null) Destroy(circle);
        }
    }
}
