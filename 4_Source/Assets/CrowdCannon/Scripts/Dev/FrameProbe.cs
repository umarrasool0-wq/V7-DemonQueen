#if UNITY_EDITOR
using Unity.Profiling;
using UnityEngine;

namespace CrowdCannon
{
    /// <summary>
    /// Development only: plays the game like a player (holds, steers to meet enemies, releases the
    /// Champion) and records how long every frame took, then logs the result as [Probe] lines.
    /// Crowd Cannon > Measure Play Mode adds it; nothing in the scene uses it.
    /// </summary>
    public class FrameProbe : MonoBehaviour
    {
        public static bool Done;
        public float maxSeconds = 45f;

        readonly float[] dts = new float[8000];
        readonly int[] levelOf = new int[8000];
        int frames;
        float t;
        float releaseAt;
        bool holding;
        int errors;
        float levelStart;
        int lastLevel = -1;
        CrowdGame game;
        static readonly string[] MarkerNames =
        {
            "PlayerLoop", "EditorLoop", "Update.ScriptRunBehaviourUpdate", "Camera.Render", "Shadows.RenderShadowMap",
            "PostLateUpdate.PlayerUpdateCanvases", "Font.RebuildFontTexture", "Font.CacheFontForText", "GC.Collect",
            "PostLateUpdate.UpdateAllRenderers", "PreLateUpdate.ParticleSystemBeginUpdateAll", "PostLateUpdate.UpdateAudio",
            "Shader.CreateGPUProgram", "Shader.Parse", "Loading.ReadObject", "Instantiate", "GameObject.Activate", "GameObject.Deactivate",
            "Gfx.WaitForPresentOnGfxThread", "Mesh.UploadMeshData", "Texture.AwakeFromLoad", "AudioClip.LoadAudioData",
            "Initialization", "EarlyUpdate", "FixedUpdate", "PreUpdate", "Update", "PreLateUpdate", "PostLateUpdate",
            "PreLateUpdate.ScriptRunBehaviourLateUpdate", "PostLateUpdate.FinishFrameRendering", "Update.ScriptRunDelayedDynamicFrameRate",
            "EarlyUpdate.UpdateCanvasRectTransform", "PostLateUpdate.UpdateAudio", "AudioManager.Update", "AudioClip.Load", "AudioSource.Play",
            "CreateGPUProgram", "Shader.CompileGPUProgram", "ParticleSystem.Play", "Canvas.SendWillRenderCanvases", "Canvas.BuildBatch", "Text.OnPopulateMesh"
        };
        ProfilerRecorder[] rec;
        double[] markerSum;
        readonly System.Text.StringBuilder hitches = new System.Text.StringBuilder();
        int hitchCount;
        string lastError = "";

        void OnEnable()
        {
            Application.logMessageReceived += OnLog; Done = false; Application.runInBackground = true;
            rec = new ProfilerRecorder[MarkerNames.Length];
            markerSum = new double[MarkerNames.Length];
            for (int m = 0; m < MarkerNames.Length; m++) rec[m] = ProfilerRecorder.StartNew(ProfilerCategory.Internal, MarkerNames[m]);
        }
        void OnDisable()
        {
            Application.logMessageReceived -= OnLog;
            if (rec != null) foreach (ProfilerRecorder r in rec) r.Dispose();
        }

        /// <summary>Last frame's time in ms for marker m (0 if the marker isn't recorded).</summary>
        double Ms(int m) { return rec[m].Valid ? rec[m].LastValue / 1e6 : 0; }

        string Breakdown()
        {
            System.Text.StringBuilder b = new System.Text.StringBuilder();
            for (int m = 0; m < MarkerNames.Length; m++)
            {
                double v = Ms(m);
                if (v >= 2) b.Append(" ").Append(MarkerNames[m]).Append("=").Append(v.ToString("0"));
            }
            return b.ToString();
        }
        void OnLog(string msg, string stack, LogType type) { if (type == LogType.Error || type == LogType.Exception) { errors++; lastError = msg.Length > 60 ? msg.Substring(0, 60) : msg; } }

        void Update()
        {
            if (Done) return;
            if (game == null) game = FindObjectOfType<CrowdGame>();
            if (game == null) return;
            float dt = Time.unscaledDeltaTime;
            t += dt;
            if (t > 1f && frames < dts.Length) { dts[frames] = dt; levelOf[frames] = game.LevelIndex; frames++; for (int m = 0; m < MarkerNames.Length; m++) markerSum[m] += Ms(m); }
            if (t > 1f && dt > 0.03f && hitchCount < 40)
            {
                hitchCount++;
                hitches.Append("\n  t ").Append(t.ToString("0.00")).Append(" s: ").Append((dt * 1000f).ToString("0")).Append(" ms, errors so far ").Append(errors)
                    .Append(", mobs ").Append(game.crowd.ActiveCount).Append(", enemies ").Append(game.enemies.ActiveCount).Append(", state ").Append(game.State)
                    .Append(" |").Append(Breakdown());
            }
            if (game.LevelIndex != lastLevel) { lastLevel = game.LevelIndex; levelStart = t; }

            // Stops on round 3 (the boss): touching it there would open the store.
            bool over = game.State == CrowdGame.GameState.Lost || (game.LevelIndex >= 2 && t - levelStart > 5f);
            if (over || t > maxSeconds) { Finish(); return; }
            if (game.LevelIndex >= 2) return;
            if (game.Transitioning || game.State == CrowdGame.GameState.Won) { if (holding) { game.PointerUp(); holding = false; } return; }
            if (t < 1.5f) return;
            if (!holding) { game.PointerDown(new Vector2(200f, 200f)); holding = true; }

            float home = game.LevelIndex == 0 ? 2.2f : (t - levelStart < 2.5f ? 0f : -2.4f);
            float aim = home, lowest = 9f;
            Crowd e = game.enemies;
            for (int k = 0; k < e.ActiveCount; k++)
            {
                if (e.IsDyingAt(k)) continue;
                Vector2 p = e.PositionAt(k);
                if (p.y < lowest) { lowest = p.y; aim = p.x; }
            }
            game.cannon.SetTargetX(aim);
            if (game.cannon.Charged && t > releaseAt) { game.PointerUp(); holding = false; releaseAt = t + 0.3f; }
        }

        void Finish()
        {
            Done = true;
            if (holding) game.PointerUp();
            for (int level = -1; level < 3; level++) Report(level);
            Debug.Log("[Probe] hitches:" + hitches);
            System.Text.StringBuilder avg = new System.Text.StringBuilder("[Probe] average ms per frame:");
            for (int m = 0; m < MarkerNames.Length; m++) if (rec[m].Valid) avg.Append(" ").Append(MarkerNames[m]).Append("=").Append((markerSum[m] / Mathf.Max(1, frames)).ToString("0.00"));
            avg.Append("; not found:");
            for (int m = 0; m < MarkerNames.Length; m++) if (!rec[m].Valid) avg.Append(" ").Append(MarkerNames[m]);
            Debug.Log(avg.ToString());
            Debug.Log("[Probe] errors logged during play: " + errors + ", reached level " + game.LevelIndex + ", state " + game.State
                + ", screen " + Screen.width + "x" + Screen.height + ", vSync " + QualitySettings.vSyncCount + ", targetFrameRate " + Application.targetFrameRate);
        }

        void Report(int level)
        {
            int n = 0;
            float sum = 0f, worst = 0f;
            int over20 = 0, over33 = 0, over50 = 0;
            float[] sorted = new float[frames];
            for (int i = 0; i < frames; i++)
            {
                if (level >= 0 && levelOf[i] != level) continue;
                float d = dts[i] * 1000f;
                sorted[n++] = d;
                sum += d;
                worst = Mathf.Max(worst, d);
                if (d > 20f) over20++;
                if (d > 33f) over33++;
                if (d > 50f) over50++;
            }
            if (n == 0) return;
            System.Array.Sort(sorted, 0, n);
            Debug.Log("[Probe] " + (level < 0 ? "all" : "round " + (level + 1)) + ": " + n + " frames, avg " + (sum / n).ToString("0.0") + " ms (" + (1000f * n / sum).ToString("0") + " fps), median "
                + sorted[n / 2].ToString("0.0") + ", p95 " + sorted[(int)(n * 0.95f)].ToString("0.0") + ", p99 " + sorted[(int)(n * 0.99f)].ToString("0.0")
                + ", worst " + worst.ToString("0.0") + " ms; frames over 20 ms " + over20 + ", over 33 ms " + over33 + ", over 50 ms " + over50);
        }
    }
}
#endif
