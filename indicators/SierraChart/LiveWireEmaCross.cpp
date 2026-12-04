// UNVERIFIED ON WINDOWS until compiled against your ACS_Source/sierrachart.h and tested on 1m + tick replay.
// VERIFY sources used while authoring (public ACSIL docs, not local machine headers):
// - sc.ExponentialMovAvg, MakeHTTPPOSTRequest, ChartIsDownloadingHistoricalData,
//   ConvertDateTimeFromChartTimeZone(TIMEZONE_UTC), GetBarPeriodParameters, GetChartSymbol,
//   GetPersistentSCDateTime:
//   https://www.sierrachart.com/index.php?page=doc/ACSIL_Members_Functions.html
// - sc.IsFullRecalculation, AutoLoop/UpdateStartIndex, BaseDateTimeIn, Subgraph DrawStyle:
//   https://www.sierrachart.com/index.php?page=doc/ACSIL_Members_Variables_And_Arrays.html
//   https://www.sierrachart.com/index.php?page=doc/ACSIL_Members_scSubgraph.html
// - Looping / closed-bar indexing:
//   https://www.sierrachart.com/index.php?page=doc/ACS_ArraysAndLooping.html
// Ground truth on your PC: C:\SierraChart\ACS_Source\sierrachart.h (+ examples). Adjust names if the header differs.

#include "sierrachart.h"

#include <cstdio>
#include <cstring>

SCDLLName("LiveWire EMA Cross")

namespace
{
	const int kWarmupBars = 50;
	const int kPersistLastSent = 1;

	enum CrossDir
	{
		CrossNone = 0,
		CrossBullish = 1,
		CrossBearish = 2
	};

	// Mirrors LiveWire.Core.CrossoverDetector (native study cannot reference the C# library).
	CrossDir EvaluateCross(float ema20Prev, float ema50Prev, float ema20Curr, float ema50Curr, int closedBarCount)
	{
		if (closedBarCount < kWarmupBars)
			return CrossNone;

		if (ema20Prev <= ema50Prev && ema20Curr > ema50Curr)
			return CrossBullish;

		if (ema20Prev >= ema50Prev && ema20Curr < ema50Curr)
			return CrossBearish;

		return CrossNone;
	}

	void AppendEscapedJson(SCString& out, const char* text)
	{
		if (text == nullptr)
			return;

		for (const char* p = text; *p != '\0'; ++p)
		{
			const char c = *p;
			if (c == '\\' || c == '"')
			{
				out += '\\';
				out += c;
			}
			else if (c == '\n')
			{
				out += '\\';
				out += 'n';
			}
			else if (c == '\r')
			{
				out += '\\';
				out += 'r';
			}
			else if (c == '\t')
			{
				out += '\\';
				out += 't';
			}
			else
			{
				out += c;
			}
		}
	}

	void AppendNumber(SCString& out, double value)
	{
		// Invariant digit formatting (no thousands separators). VERIFY precision on machine.
		char buf[64];
		sprintf_s(buf, "%.8g", value);
		out += buf;
	}

	SCString FormatIso8601Z(const SCDateTime& utc)
	{
		// VERIFY: SCDateTime getters (GetYear/GetMonth/...) match your sierrachart.h / SCDateTime.h.
		char buf[40];
		sprintf_s(
			buf,
			"%04d-%02d-%02dT%02d:%02d:%02dZ",
			utc.GetYear(),
			utc.GetMonth(),
			utc.GetDay(),
			utc.GetHour(),
			utc.GetMinute(),
			utc.GetSecond());
		return SCString(buf);
	}

	SCString FormatTimeframe(SCStudyInterfaceRef sc)
	{
		n_ACSIL::s_BarPeriod barPeriod;
		sc.GetBarPeriodParameters(barPeriod);

		if (barPeriod.ChartDataType == INTRADAY_DATA)
		{
			const int p1 = barPeriod.IntradayChartBarPeriodParameter1;
			switch (barPeriod.IntradayChartBarPeriodType)
			{
			case IBPT_DAYS_MINS_SECS:
			{
				if (p1 <= 0)
					return SCString("1m");
				if (p1 % 86400 == 0)
				{
					char b[32];
					sprintf_s(b, "%dD", p1 / 86400);
					return SCString(b);
				}
				if (p1 % 3600 == 0)
				{
					char b[32];
					sprintf_s(b, "%dh", p1 / 3600);
					return SCString(b);
				}
				if (p1 % 60 == 0)
				{
					char b[32];
					sprintf_s(b, "%dm", p1 / 60);
					return SCString(b);
				}
				{
					char b[32];
					sprintf_s(b, "%ds", p1);
					return SCString(b);
				}
			}
			case IBPT_NUM_TRADES_PER_BAR:
			{
				char b[32];
				sprintf_s(b, "%dt", p1 > 0 ? p1 : 1);
				return SCString(b);
			}
			case IBPT_VOLUME_PER_BAR:
			{
				char b[32];
				sprintf_s(b, "%dv", p1 > 0 ? p1 : 1);
				return SCString(b);
			}
			case IBPT_RANGE_IN_TICKS_STANDARD:
			case IBPT_RANGE_IN_TICKS_NEWBAR_ON_RANGEMET:
			case IBPT_RANGE_IN_TICKS_TRUE:
			case IBPT_RANGE_IN_TICKS_FILL_GAPS:
			case IBPT_RANGE_IN_TICKS_OPEN_EQUAL_CLOSE:
			case IBPT_RANGE_IN_TICKS_NEW_BAR_ON_RANGE_MET_OPEN_EQUALS_PRIOR_CLOSE:
			{
				char b[32];
				sprintf_s(b, "%dr", p1 > 0 ? p1 : 1);
				return SCString(b);
			}
			default:
			{
				char b[32];
				sprintf_s(b, "%dt", p1 > 0 ? p1 : 1);
				return SCString(b);
			}
			}
		}

		if (barPeriod.ChartDataType == DAILY_DATA)
		{
			switch (barPeriod.HistoricalChartBarPeriodType)
			{
			case HISTORICAL_CHART_PERIOD_WEEKLY:
				return SCString("1W");
			case HISTORICAL_CHART_PERIOD_MONTHLY:
				return SCString("30D");
			case HISTORICAL_CHART_PERIOD_YEARLY:
				return SCString("365D");
			case HISTORICAL_CHART_PERIOD_DAYS:
			default:
			{
				const int days = barPeriod.HistoricalChartDaysPerBar > 0
					? barPeriod.HistoricalChartDaysPerBar
					: 1;
				char b[32];
				sprintf_s(b, "%dD", days);
				return SCString(b);
			}
			}
		}

		return SCString("1m");
	}

	SCString BuildSignalJson(
		SCStudyInterfaceRef sc,
		int barIndex,
		CrossDir cross,
		float ema20,
		float ema50)
	{
		const SCString symbol = sc.GetChartSymbol(sc.ChartNumber);
		const SCString timeframe = FormatTimeframe(sc);

		// VERIFY ConvertDateTimeFromChartTimeZone + TIMEZONE_UTC against your header.
		const SCDateTime barUtc = sc.ConvertDateTimeFromChartTimeZone(
			sc.BaseDateTimeIn[barIndex],
			TIMEZONE_UTC);
		const SCString barTimeUtc = FormatIso8601Z(barUtc);

		// CurrentSystemDateTime is local computer time; AdjustDateTimeToGMT uses the
		// Sierra Chart time-zone setting (VERIFY it matches your OS TZ for sentAtUtc).
		const SCDateTime nowUtc = sc.AdjustDateTimeToGMT(sc.CurrentSystemDateTime);
		const SCString sentAtUtc = FormatIso8601Z(nowUtc);

		const char* direction = (cross == CrossBullish) ? "bullish" : "bearish";
		const float price = sc.Close[barIndex];

		SCString json;
		json += "{";
		json += "\"platform\":\"SierraChart\",";
		json += "\"symbol\":\"";
		AppendEscapedJson(json, symbol.GetChars());
		json += "\",";
		json += "\"timeframe\":\"";
		AppendEscapedJson(json, timeframe.GetChars());
		json += "\",";
		json += "\"direction\":\"";
		json += direction;
		json += "\",";
		json += "\"price\":";
		AppendNumber(json, price);
		json += ",\"ema20\":";
		AppendNumber(json, ema20);
		json += ",\"ema50\":";
		AppendNumber(json, ema50);
		json += ",\"barTimeUtc\":\"";
		AppendEscapedJson(json, barTimeUtc.GetChars());
		json += "\",";
		json += "\"sentAtUtc\":\"";
		AppendEscapedJson(json, sentAtUtc.GetChars());
		json += "\",";
		json += "\"indicatorVersion\":\"1.0.0\"";
		json += "}";
		return json;
	}
}

/*==========================================================================*/
SCSFExport scsf_LiveWireEmaCross(SCStudyInterfaceRef sc)
{
	SCSubgraphRef Subgraph_Ema20 = sc.Subgraph[0];
	SCSubgraphRef Subgraph_Ema50 = sc.Subgraph[1];
	SCSubgraphRef Subgraph_ArrowUp = sc.Subgraph[2];
	SCSubgraphRef Subgraph_ArrowDown = sc.Subgraph[3];

	SCInputRef Input_ApiBaseUrl = sc.Input[0];
	SCInputRef Input_ApiKey = sc.Input[1];
	SCInputRef Input_SendSignals = sc.Input[2];

	if (sc.SetDefaults)
	{
		sc.GraphName = "LiveWire EMA Cross";
		sc.StudyDescription = "EMA 20/50 crossover arrows with LiveWire HTTP signals (ACSIL).";
		sc.AutoLoop = 0; // manual looping — only touch UpdateStartIndex..ArraySize-1
		sc.GraphRegion = 0;
		sc.MaintainAdditionalChartDataArrays = 0;

		Subgraph_Ema20.Name = "EMA20";
		Subgraph_Ema20.DrawStyle = DRAWSTYLE_LINE;
		Subgraph_Ema20.PrimaryColor = RGB(30, 144, 255);
		Subgraph_Ema20.LineWidth = 1;
		Subgraph_Ema20.DrawZeros = false;

		Subgraph_Ema50.Name = "EMA50";
		Subgraph_Ema50.DrawStyle = DRAWSTYLE_LINE;
		Subgraph_Ema50.PrimaryColor = RGB(255, 165, 0);
		Subgraph_Ema50.LineWidth = 1;
		Subgraph_Ema50.DrawZeros = false;

		Subgraph_ArrowUp.Name = "Bullish cross";
		Subgraph_ArrowUp.DrawStyle = DRAWSTYLE_ARROW_UP;
		Subgraph_ArrowUp.PrimaryColor = RGB(0, 200, 83);
		Subgraph_ArrowUp.LineWidth = 2;
		Subgraph_ArrowUp.DrawZeros = false;

		Subgraph_ArrowDown.Name = "Bearish cross";
		Subgraph_ArrowDown.DrawStyle = DRAWSTYLE_ARROW_DOWN;
		Subgraph_ArrowDown.PrimaryColor = RGB(213, 0, 0);
		Subgraph_ArrowDown.LineWidth = 2;
		Subgraph_ArrowDown.DrawZeros = false;

		Input_ApiBaseUrl.Name = "API base URL";
		Input_ApiBaseUrl.SetString("http://127.0.0.1:5241");

		Input_ApiKey.Name = "API key";
		Input_ApiKey.SetString("");

		Input_SendSignals.Name = "Send signals";
		Input_SendSignals.SetYesNo(1);

		return;
	}

	if (sc.ArraySize < 2)
		return;

	// Log HTTP completion (async). VERIFY body/headers arrived intact on the server.
	if (sc.HTTPResponse.GetLength() > 0)
	{
		// VERIFY SCString comparison / GetChars against your header.
		const char* http = sc.HTTPResponse.GetChars();
		if (http != nullptr
			&& (strcmp(http, "ERROR") == 0 || strcmp(http, "HTTP_REQUEST_ERROR") == 0))
		{
			sc.AddMessageToLog("LiveWire: HTTP request failed (see ACSIL HTTPResponse).", 1);
		}
	}

	// Call once per study invocation (ACSIL guidance for ChartIsDownloadingHistoricalData).
	const int isDownloading = sc.ChartIsDownloadingHistoricalData(sc.ChartNumber);
	const bool allowSend =
		Input_SendSignals.GetYesNo()
		&& !sc.IsFullRecalculation
		&& isDownloading == 0;

	SCDateTime& lastSentBarUtc = sc.GetPersistentSCDateTime(kPersistLastSent);

	const int lastIndex = sc.ArraySize - 1;
	const int lastClosedIndex = sc.ArraySize - 2;

	for (int i = sc.UpdateStartIndex; i <= lastIndex; ++i)
	{
		// Manual-loop EMA signatures require Index (VERIFY against sierrachart.h).
		sc.ExponentialMovAvg(sc.BaseDataIn[SC_LAST], Subgraph_Ema20, i, 20);
		sc.ExponentialMovAvg(sc.BaseDataIn[SC_LAST], Subgraph_Ema50, i, 50);

		Subgraph_ArrowUp[i] = 0.0f;
		Subgraph_ArrowDown[i] = 0.0f;

		// Forming bar: plot EMAs only — never evaluate crosses (bar-close rule).
		if (i > lastClosedIndex)
			continue;

		if (i < 1)
			continue;

		const int closedBarCount = i + 1;
		const CrossDir cross = EvaluateCross(
			Subgraph_Ema20[i - 1],
			Subgraph_Ema50[i - 1],
			Subgraph_Ema20[i],
			Subgraph_Ema50[i],
			closedBarCount);

		if (cross == CrossNone)
			continue;

		if (cross == CrossBullish)
			Subgraph_ArrowUp[i] = sc.Low[i];
		else
			Subgraph_ArrowDown[i] = sc.High[i];

		// Live-only: send only for the bar that just closed on a non-recalc / non-download pass.
		if (!allowSend || i != lastClosedIndex)
			continue;

		const SCDateTime barUtc = sc.ConvertDateTimeFromChartTimeZone(
			sc.BaseDateTimeIn[i],
			TIMEZONE_UTC);
		if (barUtc <= lastSentBarUtc)
			continue;

		SCString baseUrl = Input_ApiBaseUrl.GetString();
		if (baseUrl.GetLength() == 0)
		{
			sc.AddMessageToLog("LiveWire: API base URL is empty; signal not sent.", 1);
			continue;
		}

		// Trailing slash is fine; servers accept //api.
		SCString url = baseUrl;
		url += "/api/v1/signals";

		const SCString body = BuildSignalJson(
			sc,
			i,
			cross,
			Subgraph_Ema20[i],
			Subgraph_Ema50[i]);

		n_ACSIL::s_HTTPHeader headers[2];
		headers[0].Name = "Content-Type";
		headers[0].Value = "application/json";
		headers[1].Name = "X-Api-Key";
		headers[1].Value = Input_ApiKey.GetString();

		// Async. VERIFY custom headers + raw JSON body on LiveWire.Web ingest logs.
		// If Content-Type/body are mangled, fall back to WinHTTP on a worker thread (documented in README).
		if (!sc.MakeHTTPPOSTRequest(url, body, headers, 2))
		{
			sc.AddMessageToLog("LiveWire: MakeHTTPPOSTRequest failed to start.", 1);
			continue;
		}

		lastSentBarUtc = barUtc;
	}
}
