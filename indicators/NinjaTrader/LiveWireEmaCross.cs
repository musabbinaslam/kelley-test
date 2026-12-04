// UNVERIFIED ON WINDOWS until compiled inside NinjaTrader 8 and tested on Playback.
// VERIFY sources used while authoring (docs, not local machine headers):
// - Draw.ArrowUp / ArrowDown signatures: helpGuides draw_arrowup.htm
// - State.Realtime vs Historical; Playback enters Realtime: helpGuides state.htm / playback
// - Core.Globals.GeneralOptions.TimeZoneInfo: application_timezoneinfo.htm
// - ChartControl.Dispatcher.InvokeAsync + Freeze() brushes: multi-threading / working_with_brushes
#region Using declarations
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.IO;
using System.Windows.Media;
using System.Xml.Serialization;
using LiveWire.Core;
using NinjaTrader.Cbi;
using NinjaTrader.Data;
using NinjaTrader.Gui;
using NinjaTrader.Gui.Chart;
using NinjaTrader.Gui.Tools;
using NinjaTrader.NinjaScript;
using NinjaTrader.NinjaScript.DrawingTools;
#endregion

namespace NinjaTrader.NinjaScript.Indicators
{
	/// <summary>
	/// Plots EMA 20/50, draws bar-close crossover arrows, POSTs live signals to LiveWire API.
	/// Remote appearance is polled in the background and applied on the chart thread.
	/// </summary>
	public class LiveWireEmaCross : Indicator
	{
		private EMA _ema20;
		private EMA _ema50;
		private SignalSender _sender;
		private ConfigPoller _poller;
		private NinjaTraderAppearanceConfig _appliedConfig;
		private int _appliedVersion = -1;
		private DateTime _lastSentBarUtc = DateTime.MinValue;
		private readonly object _logGate = new object();
		private readonly List<string> _arrowTags = new List<string>();

		#region Properties
		[NinjaScriptProperty]
		[Display(Name = "API base URL", Order = 1, GroupName = "LiveWire")]
		public string ApiBaseUrl { get; set; }

		[NinjaScriptProperty]
		[Display(Name = "API key", Order = 2, GroupName = "LiveWire")]
		public string ApiKey { get; set; }

		[NinjaScriptProperty]
		[Display(Name = "Send signals", Order = 3, GroupName = "LiveWire")]
		public bool SendSignals { get; set; }

		[NinjaScriptProperty]
		[Display(Name = "Remote config enabled", Order = 4, GroupName = "LiveWire")]
		public bool RemoteConfigEnabled { get; set; }
		#endregion

		protected override void OnStateChange()
		{
			if (State == State.SetDefaults)
			{
				Description = "LiveWire EMA 20/50 crossover with HTTP signal + remote appearance";
				Name = "LiveWireEmaCross";
				Calculate = Calculate.OnBarClose; // closed bar [0], previous [1]
				IsOverlay = true;
				DisplayInDataBox = true;
				DrawOnPricePanel = true;
				IsSuspendedWhileInactive = true;

				ApiBaseUrl = "http://127.0.0.1:5241";
				ApiKey = "";
				SendSignals = true;
				RemoteConfigEnabled = true;

				AddPlot(Brushes.DodgerBlue, "EMA20");
				AddPlot(Brushes.Orange, "EMA50");
			}
			else if (State == State.DataLoaded)
			{
				_ema20 = EMA(20);
				_ema50 = EMA(50);
				_appliedConfig = NinjaTraderAppearanceConfig.CreateDefaults();
				ApplyAppearance(_appliedConfig, false);

				string baseUrl = (ApiBaseUrl ?? string.Empty).TrimEnd('/');
				Action<string> log = SafePrint;

				if (SendSignals && !string.IsNullOrWhiteSpace(baseUrl))
				{
					_sender = new SignalSender(
						baseUrl + "/api/v1/signals",
						ApiKey ?? string.Empty,
						new HttpWebRequestPoster(),
						log);
				}

				if (RemoteConfigEnabled && !string.IsNullOrWhiteSpace(baseUrl))
				{
					string cacheDir = Path.Combine(NinjaTrader.Core.Globals.UserDataDir, "LiveWire");
					Directory.CreateDirectory(cacheDir);
					string cachePath = Path.Combine(cacheDir, "ninjatrader-config-cache.json");
					_poller = new ConfigPoller(
						baseUrl + "/api/v1/config/ninjatrader",
						ApiKey ?? string.Empty,
						cachePath,
						new HttpWebRequestPoster(),
						log,
						ConfigPoller.DefaultPollSeconds);
				}
			}
			else if (State == State.Terminated)
			{
				if (_sender != null)
				{
					_sender.Dispose();
					_sender = null;
				}

				if (_poller != null)
				{
					_poller.Dispose();
					_poller = null;
				}
			}
		}

		protected override void OnBarUpdate()
		{
			if (CurrentBar < 1)
				return;

			// Apply remote config on the chart/data thread (never from the poller thread).
			TryApplyRemoteConfig();

			Values[0][0] = _ema20[0];
			Values[1][0] = _ema50[0];

			int closedBarCount = CurrentBar + 1;
			CrossDirection cross = CrossoverDetector.Evaluate(
				_ema20[1], _ema50[1],
				_ema20[0], _ema50[0],
				closedBarCount);

			if (cross == CrossDirection.None)
				return;

			bool showArrows = _appliedConfig == null || _appliedConfig.ShowArrows;
			if (showArrows)
				DrawCrossArrow(cross);

			// Draw on history; HTTP only while Realtime (includes Playback Market Replay).
			// VERIFY on machine: Playback Connection enters State.Realtime for replayed ticks.
			if (State != State.Realtime)
				return;

			if (!SendSignals || _sender == null)
				return;

			DateTime barTimeUtc = ToUtc(Time[0]);
			if (barTimeUtc <= _lastSentBarUtc)
				return;

			var payload = new SignalPayload
			{
				Platform = "NinjaTrader",
				Symbol = Instrument != null ? Instrument.FullName : string.Empty,
				Timeframe = FormatTimeframe(),
				Direction = SignalPayload.DirectionFromCross(cross),
				Price = Close[0],
				Ema20 = _ema20[0],
				Ema50 = _ema50[0],
				BarTimeUtc = barTimeUtc,
				SentAtUtc = DateTime.UtcNow,
				IndicatorVersion = "1.0.0"
			};

			_sender.Enqueue(payload);
			_lastSentBarUtc = barTimeUtc;
		}

		private void TryApplyRemoteConfig()
		{
			if (_poller == null)
				return;

			NinjaTraderAppearanceConfig snapshot = _poller.Current;
			if (snapshot == null || snapshot.Version == _appliedVersion)
				return;

			// Plots/brushes: apply here on the OnBarUpdate thread. If ChartControl requires UI
			// thread for ForceRefresh, dispatch that part only.
			ApplyAppearance(snapshot, true);
			_appliedConfig = NinjaTraderAppearanceConfig.Clone(snapshot);
			_appliedVersion = snapshot.Version;

			if (ChartControl != null)
			{
				ChartControl.Dispatcher.InvokeAsync(() =>
				{
					ForceRefresh();
				});
			}
		}

		private void ApplyAppearance(NinjaTraderAppearanceConfig cfg, bool recolourArrows)
		{
			if (cfg == null)
				return;

			Brush ema20 = BrushFromHex(cfg.Ema20Color, Brushes.DodgerBlue);
			Brush ema50 = BrushFromHex(cfg.Ema50Color, Brushes.Orange);
			Plots[0].Brush = ema20;
			Plots[1].Brush = ema50;
			Plots[0].Width = cfg.LineThickness;
			Plots[1].Width = cfg.LineThickness;

			if (!recolourArrows)
				return;

			if (!cfg.ShowArrows)
			{
				for (int i = 0; i < _arrowTags.Count; i++)
					RemoveDrawObject(_arrowTags[i]);
				_arrowTags.Clear();
				return;
			}

			// Existing arrows keep their tags; future draws use new colours.
			// Recolouring every historical arrow would require redraw — future bars use new brushes.
		}

		private void DrawCrossArrow(CrossDirection cross)
		{
			Brush bull = BrushFromHex(
				_appliedConfig != null ? _appliedConfig.BullishArrowColor : "#00C853",
				Brushes.LimeGreen);
			Brush bear = BrushFromHex(
				_appliedConfig != null ? _appliedConfig.BearishArrowColor : "#D50000",
				Brushes.Red);

			if (cross == CrossDirection.Bullish)
			{
				string tag = "LW_UP_" + CurrentBar;
				Draw.ArrowUp(this, tag, false, 0, Low[0] - TickSize, bull);
				TrackTag(tag);
			}
			else if (cross == CrossDirection.Bearish)
			{
				string tag = "LW_DN_" + CurrentBar;
				Draw.ArrowDown(this, tag, false, 0, High[0] + TickSize, bear);
				TrackTag(tag);
			}
		}

		private void TrackTag(string tag)
		{
			if (!_arrowTags.Contains(tag))
				_arrowTags.Add(tag);
		}

		private static Brush BrushFromHex(string hex, Brush fallback)
		{
			try
			{
				if (string.IsNullOrWhiteSpace(hex))
					return fallback;

				string h = hex.Trim();
				if (h.StartsWith("#", StringComparison.Ordinal))
					h = h.Substring(1);
				if (h.Length != 6)
					return fallback;

				byte r = Convert.ToByte(h.Substring(0, 2), 16);
				byte g = Convert.ToByte(h.Substring(2, 2), 16);
				byte b = Convert.ToByte(h.Substring(4, 2), 16);
				var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
				brush.Freeze(); // required for custom brushes off / across threads
				return brush;
			}
			catch
			{
				return fallback;
			}
		}

		/// <summary>
		/// Time[0] is in the application time zone (Tools > Options > General > Time zone).
		/// Convert to UTC for the wire contract. Document: NT bar timestamps are typically the
		/// bar open time for time-based bars — acceptable because dedupe key includes platform.
		/// </summary>
		private static DateTime ToUtc(DateTime chartTime)
		{
			try
			{
				TimeZoneInfo appTz = Core.Globals.GeneralOptions.TimeZoneInfo;
				return TimeZoneInfo.ConvertTime(chartTime, appTz, TimeZoneInfo.Utc);
			}
			catch
			{
				return DateTime.SpecifyKind(chartTime, DateTimeKind.Utc);
			}
		}

		private string FormatTimeframe()
		{
			if (BarsPeriod == null)
				return "1m";

			int v = BarsPeriod.Value;
			switch (BarsPeriod.BarsPeriodType)
			{
				case BarsPeriodType.Second: return TimeframeFormat.Format(v, 's') ?? (v + "s");
				case BarsPeriodType.Minute: return TimeframeFormat.Format(v, 'm') ?? (v + "m");
				case BarsPeriodType.Day: return TimeframeFormat.Format(v, 'D') ?? (v + "D");
				case BarsPeriodType.Week: return TimeframeFormat.Format(v, 'W') ?? (v + "W");
				case BarsPeriodType.Tick: return TimeframeFormat.Format(v, 't') ?? (v + "t");
				case BarsPeriodType.Volume: return TimeframeFormat.Format(v, 'v') ?? (v + "v");
				case BarsPeriodType.Range: return TimeframeFormat.Format(v, 'r') ?? (v + "r");
				default: return v + "m";
			}
		}

		private void SafePrint(string message)
		{
			try
			{
				lock (_logGate)
				{
					Print(message);
				}
			}
			catch
			{
				// Never throw into platform from background log callbacks.
			}
		}
	}
}
