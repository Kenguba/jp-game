using System;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Profiling;
using static FDSGAME.WorldStreaming.StreamingConfig;
namespace FDSGAME.WorldStreaming
{
	public class StreamingTelemetry : MonoBehaviour
	{
		private WorldChunkStreamer _st;
		private Action _toggleWalk;
		private Func<bool> _walkOn;
		private readonly float[] _fms = new float[FrameCap], _sort = new float[FrameCap], _cms = new float[256];
		private int _fw, _fc, _cw, _cc;
		private long _baseMem, _lastGc, _frames, _u10, _u15;
		private double _sumMs, _sumGc, _maxUp;
		private float _sec, _logT, _hudT, _peakBatt = -1f, _peakMem;
		private ThermalLevel _maxTh;
		private bool _crossed, _exported;
		private StreamWriter _csv;
		private string _runId, _csvPath, _jsonPath, _hud = "P1 Init...";
		public void Initialize(WorldChunkStreamer st, Func<bool> walkOn, Action toggleWalk)
		{
			_st = st; _walkOn = walkOn; _toggleWalk = toggleWalk;
			_st.OnChunkCrossed += _ => _crossed = true;
			_baseMem = Profiler.GetTotalAllocatedMemoryLong(); _lastGc = GC.GetTotalMemory(false);
			_runId = DateTime.UtcNow.ToString("yyyyMMdd_HHmmss");
			var dir = Path.Combine(Application.persistentDataPath, TelemetryDir); Directory.CreateDirectory(dir);
			_csvPath = Path.Combine(dir, $"p1_run_{_runId}.csv"); _jsonPath = Path.Combine(dir, $"p1_summary_{_runId}.json");
			_csv = new StreamWriter(_csvPath, false, Encoding.UTF8) { AutoFlush = true };
			_csv.WriteLine("elapsed_s,fps,p99_ms,upload_ms,battery_c,thermal,delta_mb,gc_kb,jobs,chunks,ox,oz");
		}
		private void Update()
		{
			if (_st == null) return;
			var dt = Time.unscaledDeltaTime; var ms = dt * 1000f;
			_sec += dt; _frames++; _sumMs += ms;
			_fms[_fw] = ms; _fw = (_fw + 1) % FrameCap; if (_fc < FrameCap) _fc++;
			if (_crossed) { _crossed = false; _cms[_cw] = ms; _cw = (_cw + 1) % 256; if (_cc < 256) _cc++; }
			var up = _st.Scheduler.LastUploadMs; if (up > _maxUp) _maxUp = up; if (up <= 1.0) _u10++; if (up <= 1.5) _u15++;
			var gc = GC.GetTotalMemory(false); var gcKb = gc > _lastGc ? (gc - _lastGc) / 1024.0 : 0.0; _lastGc = gc; _sumGc += gcKb;
			var dMb = Mathf.Max(0f, (Profiler.GetTotalAllocatedMemoryLong() - _baseMem) / 1048576f); if (dMb > _peakMem) _peakMem = dMb;
			var th = _st.Thermal; if (th.BatteryTempC > _peakBatt) _peakBatt = th.BatteryTempC; if (th.CurrentThermal > _maxTh) _maxTh = th.CurrentThermal;
			if ((_logT += dt) >= PollSec)
			{
				_logT -= PollSec;
				_csv?.WriteLine(string.Format(CultureInfo.InvariantCulture, "{0:F1},{1:F1},{2:F2},{3:F3},{4:F1},{5},{6:F2},{7:F2},{8},{9},{10},{11}",
					_sec, AvgFps(), Pct(_fms, _fc, 0.99f), up, th.BatteryTempC, (int)th.CurrentThermal, dMb, gcKb, _st.Scheduler.ActiveJobs, _st.ActiveChunks, _st.Origin.X, _st.Origin.Z));
			}
			if (!_exported && _sec >= RunDurationSec) { _exported = true; ExportSummary(); }
			if ((_hudT += dt) >= 0.5f)
			{
				_hudT = 0f; var p99 = Pct(_fms, _fc, 0.99f);
				_hud = $"P1 Terrain ({_sec:F0}s/900s) Orig:{_st.Origin}\nFPS:{AvgFps():F1} 1%Low:{(p99 > 0.001f ? 1000f / p99 : 0f):F1} P99:{p99:F1}ms Cross:{_cc}\nUp:{up:F2}ms(Max:{_maxUp:F2}) Jobs:{_st.Scheduler.ActiveJobs}/{th.MaxConcurrentJobs}\nTh:{th.CurrentThermal} Batt:{th.BatteryTempC:F1}C Mem:+{dMb:F1}MB GC:{(_sumGc / _frames):F2}KB";
			}
		}
		public void ExportSummary()
		{
			_csv?.Flush();
			var p99 = Pct(_fms, _fc, 0.99f); var f = Math.Max(1L, _frames);
			File.WriteAllText(_jsonPath, string.Format(CultureInfo.InvariantCulture,
				"{{\"runId\":\"{0}\",\"elapsedSec\":{1:F1},\"frames\":{2},\"avgFps\":{3:F2},\"low1Fps\":{4:F2},\"p99Ms\":{5:F2},\"crossings\":{6},\"crossP99Ms\":{7:F2},\"uploadMaxMs\":{8:F3},\"uploadLeq10Pct\":{9:F2},\"uploadLeq15Pct\":{10:F2},\"peakBatteryC\":{11:F1},\"maxThermal\":{12},\"peakDeltaMb\":{13:F2},\"avgGcKb\":{14:F3},\"csv\":\"{15}\"}}\n",
				_runId, _sec, _frames, AvgFps(), p99 > 0.001f ? 1000f / p99 : 0f, p99, _cc, _cc > 0 ? Pct(_cms, _cc, 0.99f) : 0f, _maxUp,
				_u10 * 100.0 / f, _u15 * 100.0 / f, _peakBatt, (int)_maxTh, _peakMem, _sumGc / f, _csvPath.Replace("\\", "/")), Encoding.UTF8);
		}
		private double AvgFps() => _sumMs > 0 ? _frames * 1000.0 / _sumMs : 0.0;
		private float Pct(float[] s, int n, float p) { if (n <= 0) return 0f; Array.Copy(s, _sort, n); Array.Sort(_sort, 0, n); return _sort[Mathf.Clamp(Mathf.CeilToInt(n * p) - 1, 0, n - 1)]; }
		private void OnGUI()
		{
			GUI.Box(new Rect(12, 12, 440, 100), _hud);
			if (GUI.Button(new Rect(12, 118, 130, 48), "Export Log")) ExportSummary();
			if (GUI.Button(new Rect(150, 118, 140, 48), _walkOn != null && _walkOn() ? "AutoWalk:ON" : "AutoWalk:OFF")) _toggleWalk?.Invoke();
		}
		private void OnApplicationPause(bool p) { if (p) ExportSummary(); }
		private void OnDestroy() { if (_csv != null) { ExportSummary(); _csv.Dispose(); _csv = null; } }
	}
}
