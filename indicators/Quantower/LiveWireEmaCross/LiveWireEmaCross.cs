// UNVERIFIED ON WINDOWS until built against your Quantower Algo Indicator template and tested on chart/replay.
// VERIFY sources used while authoring (public docs, not local machine headers):
// - Simple indicator / OnUpdate reasons: help.quantower.com/.../simple-indicator + SMA example
// - Built-in EMA + AddIndicator: help.quantower.com/.../built-in-indicators
// - SetMarker arrows: help.quantower.com/.../using-markers-with-indicators
// - Indicator API (Symbol, HistoricalData, Time, OnClear): api.quantower.com Indicator / Period / HistoryAggregationTime
// - UpdateReason.HistoricalBar | NewTick | NewBar: Quantower SMA example comment block
using System;
using System.Diagnostics;
using System.Drawing;
using LiveWire.Core;
using TradingPlatform.BusinessLayer;

namespace LiveWireEmaCross
{
	/// <summary>
	/// Plots EMA 20/50, marks bar-close crossovers, POSTs live signals to LiveWire API.
	/// Remote appearance config is not required for Quantower (spec).
	/// </summary>
	public class LiveWireEmaCross : Indicator
	{
		private Indicator _ema20;
		private Indicator _ema50;
		private SignalSender _sender;
		private DateTime _lastSentBarUtc = DateTime.MinValue;
		private readonly object _logGate = new object();

		[InputParameter("API base URL", 10)]
		public string ApiBaseUrl = "http://127.0.0.1:5241";

		[InputParameter("API key", 20)]
		public string ApiKey = "";

		[InputParameter("Send signals", 30)]
		public bool SendSignals = true;

		public override string ShortName => "LW EMA Cross";

		public LiveWireEmaCross()
			: base()
		{
			Name = "LiveWireEmaCross";
			Description = "LiveWire EMA 20/50 crossover with HTTP signal (no remote appearance)";

			AddLineSeries("EMA20", Color.DodgerBlue, 1, LineStyle.Solid);
			AddLineSeries("EMA50", Color.Orange, 1, LineStyle.Solid);

			SeparateWindow = false;
		}

		protected override void OnInit()
		{
			_ema20 = Core.Indicators.BuiltIn.EMA(20, PriceType.Close);
			_ema50 = Core.Indicators.BuiltIn.EMA(50, PriceType.Close);
			AddIndicator(_ema20);
			AddIndicator(_ema50);

			if (_sender != null)
			{
				_sender.Dispose();
				_sender = null;
			}

			_lastSentBarUtc = DateTime.MinValue;

			if (!SendSignals)
				return;

			string baseUrl = (ApiBaseUrl ?? string.Empty).TrimEnd('/');
			if (string.IsNullOrWhiteSpace(baseUrl))
				return;

			_sender = new SignalSender(
				baseUrl + "/api/v1/signals",
				ApiKey ?? string.Empty,
				new HttpWebRequestPoster(),
				SafeLog);
		}

		protected override void OnUpdate(UpdateArgs args)
		{
			if (_ema20 == null || _ema50 == null || Count < 1)
				return;

			// Always plot current bar (forming on NewTick is fine — lines only).
			SetValue(_ema20.GetValue(), 0);
			SetValue(_ema50.GetValue(), 1);

			// Bar-close confirmation only. NewTick = forming bar → never evaluate crosses.
			// Official SMA example: HistoricalBar = history load; NewTick = realtime; NewBar = new bar start.
			if (args.Reason != UpdateReason.HistoricalBar && args.Reason != UpdateReason.NewBar)
				return;

			int closedOffset;
			int prevOffset;
			int closedBarCount;

			if (args.Reason == UpdateReason.HistoricalBar)
			{
				// VERIFY on machine: HistoricalBar processes the closed bar at offset 0.
				closedOffset = 0;
				prevOffset = 1;
				closedBarCount = Count;
			}
			else
			{
				// VERIFY on machine: NewBar means a new bar started; just-closed is offset 1.
				closedOffset = 1;
				prevOffset = 2;
				closedBarCount = Count - 1;
			}

			if (Count <= prevOffset || closedBarCount < 1)
				return;

			CrossDirection cross = CrossoverDetector.Evaluate(
				_ema20.GetValue(prevOffset),
				_ema50.GetValue(prevOffset),
				_ema20.GetValue(closedOffset),
				_ema50.GetValue(closedOffset),
				closedBarCount);

			if (cross == CrossDirection.None)
				return;

			DrawCrossMarker(cross, closedOffset);

			// Draw on history; HTTP only on live/replay NewBar (not HistoricalBar reload).
			if (args.Reason != UpdateReason.NewBar)
				return;

			if (!SendSignals || _sender == null)
				return;

			DateTime barTimeUtc = ToUtc(Time(closedOffset));
			if (barTimeUtc <= _lastSentBarUtc)
				return;

			var payload = new SignalPayload
			{
				Platform = "Quantower",
				Symbol = Symbol != null ? Symbol.Name : string.Empty,
				Timeframe = FormatTimeframe(),
				Direction = SignalPayload.DirectionFromCross(cross),
				Price = Close(closedOffset),
				Ema20 = _ema20.GetValue(closedOffset),
				Ema50 = _ema50.GetValue(closedOffset),
				BarTimeUtc = barTimeUtc,
				SentAtUtc = DateTime.UtcNow,
				IndicatorVersion = "1.0.0"
			};

			_sender.Enqueue(payload);
			_lastSentBarUtc = barTimeUtc;
		}

		protected override void OnClear()
		{
			if (_sender != null)
			{
				_sender.Dispose();
				_sender = null;
			}

			_ema20 = null;
			_ema50 = null;
			_lastSentBarUtc = DateTime.MinValue;
		}

		private void DrawCrossMarker(CrossDirection cross, int offset)
		{
			if (LinesSeries == null || LinesSeries.Length == 0)
				return;

			if (cross == CrossDirection.Bullish)
			{
				LinesSeries[0].SetMarker(
					offset,
					new IndicatorLineMarker(Color.LimeGreen, bottomIcon: IndicatorLineMarkerIconType.UpArrow));
			}
			else if (cross == CrossDirection.Bearish)
			{
				LinesSeries[0].SetMarker(
					offset,
					new IndicatorLineMarker(Color.Red, upperIcon: IndicatorLineMarkerIconType.DownArrow));
			}
		}

		/// <summary>
		/// Quantower history docs often use UTC DateTimes. If Kind is Unspecified, treat as UTC.
		/// VERIFY on machine against Time(offset) Kind for your chart timezone settings.
		/// </summary>
		private static DateTime ToUtc(DateTime chartTime)
		{
			if (chartTime.Kind == DateTimeKind.Utc)
				return chartTime;
			if (chartTime.Kind == DateTimeKind.Local)
				return chartTime.ToUniversalTime();
			return DateTime.SpecifyKind(chartTime, DateTimeKind.Utc);
		}

		private string FormatTimeframe()
		{
			try
			{
				if (HistoricalData == null || HistoricalData.Aggregation == null)
					return "1m";

				HistoryAggregationTime timeAgg = HistoricalData.Aggregation as HistoryAggregationTime;
				if (timeAgg != null)
					return FormatPeriod(timeAgg.Period);

				HistoryAggregationTick tickAgg = HistoricalData.Aggregation as HistoryAggregationTick;
				if (tickAgg != null)
				{
					// VERIFY: property name for tick count on HistoryAggregationTick (ctor takes ticksCount).
					return TimeframeFormat.Format(1, 't') ?? "1t";
				}
			}
			catch
			{
				// Fall through.
			}

			return "1m";
		}

		private static string FormatPeriod(Period period)
		{
			int n = period.PeriodMultiplier;
			if (n <= 0)
				n = 1;

			switch (period.BasePeriod)
			{
				case BasePeriod.Tick:
					return TimeframeFormat.Format(n, 't') ?? (n + "t");
				case BasePeriod.Second:
					return TimeframeFormat.Format(n, 's') ?? (n + "s");
				case BasePeriod.Minute:
					return TimeframeFormat.Format(n, 'm') ?? (n + "m");
				case BasePeriod.Hour:
					return TimeframeFormat.Format(n, 'h') ?? (n + "h");
				case BasePeriod.Day:
					return TimeframeFormat.Format(n, 'D') ?? (n + "D");
				case BasePeriod.Week:
					return TimeframeFormat.Format(n, 'W') ?? (n + "W");
				case BasePeriod.Month:
					// Wire contract has no Month unit — approximate as days (VERIFY acceptable for demo).
					return TimeframeFormat.Format(n * 30, 'D') ?? (n * 30 + "D");
				case BasePeriod.Year:
					return TimeframeFormat.Format(n * 365, 'D') ?? (n * 365 + "D");
				default:
					return TimeframeFormat.Format(n, 'm') ?? (n + "m");
			}
		}

		private void SafeLog(string message)
		{
			try
			{
				lock (_logGate)
				{
					Debug.WriteLine(message);
				}
			}
			catch
			{
				// Never throw into platform from background log callbacks.
			}
		}
	}
}
