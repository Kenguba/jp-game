using System;
using UnityEngine;
using static FDSGAME.WorldStreaming.StreamingConfig;
namespace FDSGAME.WorldStreaming
{
	// P1: Android PowerManager + BatteryManager polling + frame EMA. P5: ADPF swaps in via this interface.
	public interface IThermalBudgetProvider : IDisposable
	{
		ThermalLevel CurrentThermal { get; }
		float BatteryTempC { get; }
		float FrameEmaMs { get; }
		int MaxConcurrentJobs { get; }
		double CurrentUploadBudgetMs { get; }
		void Tick(float dt);
	}
	public sealed class AndroidThermalBudgetProvider : IThermalBudgetProvider
	{
		private float _poll, _ema = 16.67f, _battC = -1f;
		private ThermalLevel _os = ThermalLevel.None;
#if UNITY_ANDROID && !UNITY_EDITOR
		private AndroidJavaObject _act, _pm, _bf;
#endif
		public ThermalLevel CurrentThermal => _os;
		public float BatteryTempC => _battC;
		public float FrameEmaMs => _ema;
		public int MaxConcurrentJobs
		{
			get
			{
				var l = Effective();
				return l >= ThermalLevel.Moderate ? MaxJobsMod : (l == ThermalLevel.Light ? MaxJobsLight : MaxJobsNone);
			}
		}
		public double CurrentUploadBudgetMs => Effective() >= ThermalLevel.Moderate ? ThrottledUploadMs : UploadBudgetMs;
		public AndroidThermalBudgetProvider()
		{
#if UNITY_ANDROID && !UNITY_EDITOR
			try
			{
				using (var up = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
					_act = up.GetStatic<AndroidJavaObject>("currentActivity");
				if (_act != null)
				{
					_pm = _act.Call<AndroidJavaObject>("getSystemService", "power");
					_bf = new AndroidJavaObject("android.content.IntentFilter", "android.intent.action.BATTERY_CHANGED");
				}
			}
			catch { }
#endif
			Poll();
		}
		public void Tick(float dt)
		{
			_ema += (Mathf.Clamp(dt * 1000f, 1f, 250f) - _ema) * EmaAlpha;
			_poll += dt;
			if (_poll >= PollSec) { _poll -= PollSec; Poll(); }
		}
		private ThermalLevel Effective()
		{
			var l = _os;
			if (_ema >= EmaModMs && l < ThermalLevel.Moderate) l = ThermalLevel.Moderate;
			else if (_ema >= EmaLightMs && l < ThermalLevel.Light) l = ThermalLevel.Light;
			return l;
		}
		private void Poll()
		{
#if UNITY_ANDROID && !UNITY_EDITOR
			try
			{
				if (_pm != null)
				{
					var r = _pm.Call<int>("getCurrentThermalStatus");
					_os = r <= 0 ? ThermalLevel.None : (r == 1 ? ThermalLevel.Light : (r == 2 ? ThermalLevel.Moderate : ThermalLevel.Severe));
				}
			}
			catch { }
			try
			{
				if (_act != null && _bf != null)
					using (var it = _act.Call<AndroidJavaObject>("registerReceiver", null, _bf))
					{
						var t = it != null ? it.Call<int>("getIntExtra", "temperature", -1) : -1;
						if (t >= 0) _battC = t / 10f;
					}
			}
			catch { }
#endif
		}
		public void Dispose()
		{
#if UNITY_ANDROID && !UNITY_EDITOR
			_bf?.Dispose(); _pm?.Dispose(); _act?.Dispose();
			_bf = _pm = _act = null;
#endif
		}
	}
}
