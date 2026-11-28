using FlameAndBlame.Thermal;
using UnityEngine;

namespace FlameAndBlame.Gameplay
{
    /// <summary>
    /// Self-guided thermal camera course for the playable demo. Numbered test spots (stations) are shown as markers on
    /// screen; standing near one puts "what to do / what to notice" into the shared MissionGuide card. Nothing is faked:
    /// every station is ordinary thermal bodies, the guide only explains them.
    /// </summary>
    public class ThermalStationGuide : MonoBehaviour
    {
        [System.Serializable]
        public class Station
        {
            public Transform anchor;
            public string title, key, text;
            public float radius = 3.5f;
            [HideInInspector] public bool visited;
        }

        [SerializeField] Transform player;
        [SerializeField] Station[] stations;
        [SerializeField] string intro = "Press C to take out the thermal camera, hold RMB to look through it. " +
                                        "Walk into the burning house: numbered spots show what the camera can (and can't) do.";

        ThermalCameraController _tic;
        GUIStyle _num, _lbl;
        Station _current;

        void OnEnable() { MissionGuide.Override = Step; MissionGuide.ShowIdeas = false; }
        void OnDisable() { MissionGuide.HideCard = false; if (MissionGuide.Override == (MissionGuide.StepProvider)Step) MissionGuide.Override = null; }

        void Start() { if (player) _tic = player.GetComponent<ThermalCameraController>(); }

        Station Nearest(out float dist)
        {
            Station best = null; dist = float.MaxValue;
            if (!player || stations == null) return null;
            foreach (var s in stations)
            {
                if (!s.anchor) continue;
                Vector3 d = s.anchor.position - player.position; d.y = 0f;
                float m = d.magnitude;
                if (m < dist) { dist = m; best = s; }
            }
            return best;
        }

        // ------------------------------------------------------------ quick tutorial, then free exploration
        // Each step completes on the real action (nothing to click through). Once done, only the spot hints remain.
        int _tut;
        Vector3 _startPos;
        ThermalCameraController.TicMode _startMode;
        ThermalCameraController.RangeMode _startRange;
        float _tutDoneAt = -1f;

        static readonly (string title, string key, string text)[] Tutorial =
        {
            ("MOVE", "WASD", "Walk with WASD, look around with the mouse. Shift = run."),
            ("TAKE OUT THE THERMAL CAMERA", "C", "Press C. The camera hangs at your chest – press C again any time to put it away."),
            ("LOOK THROUGH IT", "RMB", "Hold the right mouse button to raise the camera. The big number top-left is the temperature in the small centre box."),
            ("CHANGE THE PALETTE", "X", "While looking (RMB), press X: FIRE → BLACK HOT → IRONBOW. Same heat, different colours."),
            ("CHANGE THE RANGE", "WHEEL", "Scroll the mouse wheel: AUTO → HIGH → LOW → MANUAL. In MANUAL, [ ] move and - = widen the window."),
            ("MARK A HOT SPOT", "MMB", "Aim at something warm and click the middle mouse button: a temperature tag stays in the world."),
        };

        bool TutorialStepDone(int i)
        {
            if (!_tic) return true;
            switch (i)
            {
                case 0: { var kb = UnityEngine.InputSystem.Keyboard.current; return kb != null && (kb.wKey.isPressed || kb.aKey.isPressed || kb.sKey.isPressed || kb.dKey.isPressed); }
                case 1: return _tic.Equipped;
                case 2: return _tic.Aiming;
                case 3: return _tic.Mode != _startMode;
                case 4: return _tic.Range != _startRange;
                default: return FindFirstObjectByType<ThermalPing>() != null;
            }
        }

        bool Step(out string title, out string key, out string text, out Vector3? arrow, out string arrowLabel)
        {
            arrow = null; arrowLabel = null;
            if (_tut == 0 && _startPos == Vector3.zero && player) { _startPos = player.position; if (_tic) { _startMode = _tic.Mode; _startRange = _tic.Range; } }

            // tutorial
            while (_tut < Tutorial.Length && TutorialStepDone(_tut))
            {
                _tut++;
                if (_tic && _tut == 3) _startMode = _tic.Mode;   // palette counts only once the camera is up
                if (_tic && _tut == 4) _startRange = _tic.Range;
            }
            if (_tut < Tutorial.Length)
            {
                MissionGuide.StepLabel = "";
                (title, key, text) = Tutorial[_tut];
                return true;
            }
            if (_tutDoneAt < 0f) _tutDoneAt = Time.time;

            // free exploration: hint of the spot you're standing at
            var near = Nearest(out float dist);
            if (near != null && dist <= near.radius)
            {
                near.visited = true;
                _current = near;
                MissionGuide.StepLabel = "THERMAL CAMERA";
                title = near.title; key = near.key; text = near.text;
                return true;
            }
            _current = null;
            MissionGuide.StepLabel = Time.time - _tutDoneAt < 6f ? "TUTORIAL COMPLETE" : "THERMAL CAMERA";
            title = "EXPLORE THE HOUSE"; key = "RMB";
            text = "Go inside. Each orange number is a test spot – stand next to it and the hint appears here. Any order, as long as you like.";
            return true;
        }

        // centred quick tutorial (bottom-centre, below the thermal image so it never covers it); no world markers
        GUIStyle _tTitle, _tText, _tSmall;

        void OnGUI()
        {
            bool tutorial = _tut < Tutorial.Length;
            MissionGuide.HideCard = tutorial;
            if (!tutorial)
            {
                if (_tutDoneAt > 0f && Time.time - _tutDoneAt < 3f) DrawPanel("TUTORIAL COMPLETE", "", "Now go into the house and try everything. Hints appear in the top-left corner.", Tutorial.Length, Mathf.Clamp01((3f - (Time.time - _tutDoneAt)) / 0.5f));
                return;
            }
            var (title, key, text) = Tutorial[_tut];
            DrawPanel(title, key, text, _tut, 1f);
        }

        void DrawPanel(string title, string key, string text, int done, float alpha)
        {
            if (_tTitle == null)
            {
                _tTitle = new GUIStyle(GUI.skin.label) { fontSize = 26, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft, normal = { textColor = Color.white } };
                _tText = new GUIStyle(GUI.skin.label) { fontSize = 17, wordWrap = true, alignment = TextAnchor.UpperLeft, normal = { textColor = new Color(1, 1, 1, 0.9f) } };
                _tSmall = new GUIStyle(GUI.skin.label) { fontSize = 13, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft, normal = { textColor = new Color(1, 1, 1, 0.55f) } };
            }
            var old = GUI.color;
            float W = Screen.width, H = Screen.height, w = Mathf.Min(760f, W - 40f), h = 150f;
            var r = new Rect((W - w) * 0.5f, H - h - 34f, w, h);
            GUI.color = new Color(1, 1, 1, alpha);
            HudStyle.Panel(r, HudStyle.Accent);
            GUI.Label(new Rect(r.x + 22, r.y + 10, 300, 20), done < Tutorial.Length ? $"QUICK TUTORIAL · {done + 1} / {Tutorial.Length}" : "QUICK TUTORIAL", _tSmall);
            // progress pips
            for (int i = 0; i < Tutorial.Length; i++)
            {
                GUI.color = new Color(1, 1, 1, alpha) * (i < done ? HudStyle.Good : i == done ? HudStyle.Accent : new Color(1, 1, 1, 0.25f));
                GUI.DrawTexture(new Rect(r.xMax - 22 - (Tutorial.Length - i) * 22, r.y + 16, 16, 6), Texture2D.whiteTexture);
            }
            GUI.color = new Color(1, 1, 1, alpha);
            float tx = r.x + 22;
            if (!string.IsNullOrEmpty(key))
            {
                var kr = new Rect(tx, r.y + 40, Mathf.Max(54, key.Length * 15 + 20), 38);
                GUI.color = new Color(1, 1, 1, alpha); GUI.DrawTexture(kr, Texture2D.whiteTexture);
                var ks = new GUIStyle(_tTitle) { alignment = TextAnchor.MiddleCenter, fontSize = 20, normal = { textColor = Color.black } };
                GUI.Label(kr, key, ks);
                tx = kr.xMax + 16;
            }
            GUI.Label(new Rect(tx, r.y + 40, r.xMax - tx - 20, 38), title, _tTitle);
            GUI.Label(new Rect(r.x + 22, r.y + 88, w - 44, h - 92), text, _tText);
            GUI.color = old;
        }

        public void Configure(Transform p, Station[] s) { player = p; stations = s; }
    }
}
