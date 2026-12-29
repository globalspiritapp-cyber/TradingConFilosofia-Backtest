#region Using declarations
using System;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.IO;
using System.Text;
using NinjaTrader.Data;
using NinjaTrader.NinjaScript;
#endregion

namespace NinjaTrader.NinjaScript.Indicators
{
    // Trading con Filosofia Replay: exporta las velas historicas cargadas.
    // Una sola exportacion por carga. No envia ordenes ni usa Internet.
    public class TCFExportarCSV : Indicator
    {
        private bool exported;

        [NinjaScriptProperty]
        [Display(Name = "Carpeta de destino", GroupName = "Exportacion", Order = 0)]
        public string OutputFolder { get; set; }

        protected override void OnStateChange()
        {
            if (State == State.SetDefaults)
            {
                Description = "Exporta OHLCV al formato CSV de Trading con Filosofia Replay.";
                Name = "TCFExportarCSV";
                Calculate = Calculate.OnBarClose;
                IsOverlay = true;
                IsSuspendedWhileInactive = false;
                OutputFolder = Path.Combine(NinjaTrader.Core.Globals.UserDataDir, "TCF_Exports");
            }
            else if (State == State.DataLoaded)
            {
                exported = false;
            }
            else if ((State == State.Transition || State == State.Realtime) && !exported)
            {
                exported = true;
                ExportHistory();
            }
        }

        protected override void OnBarUpdate()
        {
            // No es una estrategia. Solo exporta al terminar de cargar el historico.
        }

        private void ExportHistory()
        {
            string tempPath = null;
            try
            {
                if (Bars == null || Bars.Count < 2)
                {
                    Print("TCFExportarCSV: no hay suficientes velas cargadas.");
                    return;
                }
                CultureInfo ci = CultureInfo.InvariantCulture;
                TimeZoneInfo sourceZone = NinjaTrader.Core.Globals.GeneralOptions.TimeZoneInfo;
                TimeZoneInfo madrid = TimeZoneInfo.FindSystemTimeZoneById("Romance Standard Time");
                string folder = string.IsNullOrWhiteSpace(OutputFolder)
                    ? Path.Combine(NinjaTrader.Core.Globals.UserDataDir, "TCF_Exports")
                    : Environment.ExpandEnvironmentVariables(OutputFolder.Trim());
                Directory.CreateDirectory(folder);

                string symbol = Instrument.FullName;
                foreach (char c in Path.GetInvalidFileNameChars()) symbol = symbol.Replace(c, '_');
                string stem = symbol.Replace(' ', '_') + "_" + BarsPeriod.BarsPeriodType + BarsPeriod.Value
                    + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss_fff", ci);
                string filePath = Path.Combine(folder, stem + ".csv");
                tempPath = filePath + ".tmp";
                DateTime lastUtc = DateTime.MinValue;
                int written = 0, skipped = 0;
                // La ultima barra puede seguir formandose; se omite de forma conservadora.
                int count = Bars.Count - 1;
                using (StreamWriter output = new StreamWriter(tempPath, false, new UTF8Encoding(false)))
                {
                    output.WriteLine("TimeSpain,Open,High,Low,Close,Volume");
                    for (int i = 0; i < count; i++)
                    {
                        DateTime raw = DateTime.SpecifyKind(Bars.GetTime(i), DateTimeKind.Unspecified);
                        DateTime utc;
                        if (!TryResolveUtc(raw, sourceZone, lastUtc, out utc))
                        {
                            skipped++;
                            continue;
                        }
                        double o = Bars.GetOpen(i), h = Bars.GetHigh(i), l = Bars.GetLow(i), close = Bars.GetClose(i);
                        if (double.IsNaN(o) || double.IsNaN(h) || double.IsNaN(l) || double.IsNaN(close)
                            || double.IsInfinity(o) || double.IsInfinity(h) || double.IsInfinity(l) || double.IsInfinity(close)
                            || l <= 0 || l > Math.Min(o, close) || h < Math.Max(o, close))
                        {
                            skipped++;
                            continue;
                        }
                        DateTimeOffset timeSpain = TimeZoneInfo.ConvertTime(new DateTimeOffset(utc, TimeSpan.Zero), madrid);
                        output.WriteLine(string.Join(",", new string[] {
                            timeSpain.ToString("yyyy-MM-dd HH:mm:ss zzz", ci),
                            o.ToString("G17", ci), h.ToString("G17", ci),
                            l.ToString("G17", ci), close.ToString("G17", ci),
                            Bars.GetVolume(i).ToString(ci)
                        }));
                        lastUtc = utc;
                        written++;
                    }
                }
                if (written == 0) throw new InvalidOperationException("No se encontraron velas validas.");
                File.Move(tempPath, filePath);
                Print("TCFExportarCSV: " + written + " velas exportadas; " + skipped
                    + " omitidas (fecha duplicada/invalida o precio invalido). Archivo: " + filePath);
            }
            catch (Exception ex)
            {
                try { if (tempPath != null && File.Exists(tempPath)) File.Delete(tempPath); } catch { }
                Print("TCFExportarCSV: error: " + ex.Message);
            }
        }

        // Resuelve la hora repetida del cambio de horario manteniendo el orden UTC.
        private static bool TryResolveUtc(DateTime local, TimeZoneInfo zone, DateTime previousUtc, out DateTime utc)
        {
            utc = DateTime.MinValue;
            if (zone.IsInvalidTime(local)) return false;
            if (zone.IsAmbiguousTime(local))
            {
                TimeSpan[] offsets = zone.GetAmbiguousTimeOffsets(local);
                foreach (TimeSpan offset in offsets)
                {
                    DateTime candidate = new DateTimeOffset(local, offset).UtcDateTime;
                    if (candidate > previousUtc && (utc == DateTime.MinValue || candidate < utc))
                        utc = candidate;
                }
                return utc != DateTime.MinValue;
            }
            utc = TimeZoneInfo.ConvertTimeToUtc(local, zone);
            return utc > previousUtc;
        }
    }
}
