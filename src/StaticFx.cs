using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace AuraRippleColor
{
    internal enum BlinkMode
    {
        Steady = 0,
        Breath = 1,
        SlowBlink = 2,
        FastBlink = 3,
        Heartbeat = 4
    }

    internal sealed class BlinkModeDef
    {
        public BlinkMode Mode;
        public string Id;
        public string Zh;
        public string En;

        public string Name(bool zh) { return zh ? Zh : En; }
    }

    internal static class BlinkCatalog
    {
        public static readonly BlinkModeDef[] All = new BlinkModeDef[]
        {
            new BlinkModeDef { Mode = BlinkMode.Steady, Id = "steady", Zh = "常亮", En = "Steady" },
            new BlinkModeDef { Mode = BlinkMode.Breath, Id = "breath", Zh = "呼吸", En = "Breath" },
            new BlinkModeDef { Mode = BlinkMode.SlowBlink, Id = "slow", Zh = "慢闪", En = "Slow" },
            new BlinkModeDef { Mode = BlinkMode.FastBlink, Id = "fast", Zh = "快闪", En = "Fast" },
            new BlinkModeDef { Mode = BlinkMode.Heartbeat, Id = "heartbeat", Zh = "心跳", En = "Heart" }
        };

        public static BlinkModeDef Get(BlinkMode mode)
        {
            for (int i = 0; i < All.Length; i++) { if (All[i].Mode == mode) return All[i]; }
            return All[0];
        }

        public static int IndexOf(BlinkMode mode)
        {
            for (int i = 0; i < All.Length; i++) { if (All[i].Mode == mode) return i; }
            return 0;
        }
    }

    internal sealed class StaticIconDef
    {
        public string Id;
        public string Zh;
        public string En;
        public string DefaultColorHex;
        public string[] Rows; // 5 rows x 5 columns of '0'/'1'

        public Color DefaultColor { get { return ColorTranslator.FromHtml(DefaultColorHex); } }
        public string Name(bool zh) { return zh ? Zh : En; }
    }

    internal static class StaticIconCatalog
    {
        public static readonly StaticIconDef[] All = new StaticIconDef[]
        {
            new StaticIconDef { Id = "heart", Zh = "心形", En = "Heart", DefaultColorHex = "#FF3399",
                Rows = new string[] { "01010", "11111", "11111", "01110", "00100" } },
            new StaticIconDef { Id = "smile", Zh = "笑脸", En = "Smile", DefaultColorHex = "#FFC24A",
                Rows = new string[] { "01010", "01010", "00000", "10001", "01110" } },
            new StaticIconDef { Id = "star", Zh = "星星", En = "Star", DefaultColorHex = "#FFD24A",
                Rows = new string[] { "00100", "00100", "11111", "01110", "01010" } },
            new StaticIconDef { Id = "moon", Zh = "月亮", En = "Moon", DefaultColorHex = "#7FD8FF",
                Rows = new string[] { "01110", "11000", "11000", "11000", "01110" } },
            new StaticIconDef { Id = "check", Zh = "对勾", En = "Check", DefaultColorHex = "#51FFB0",
                Rows = new string[] { "00001", "00010", "00100", "10100", "01000" } },
            new StaticIconDef { Id = "cross", Zh = "叉号", En = "Cross", DefaultColorHex = "#FF3B4E",
                Rows = new string[] { "10001", "01010", "00100", "01010", "10001" } },
            new StaticIconDef { Id = "arrow", Zh = "箭头", En = "Arrow", DefaultColorHex = "#00E5FF",
                Rows = new string[] { "00100", "01110", "11111", "00100", "00100" } },
            new StaticIconDef { Id = "bolt", Zh = "闪电", En = "Bolt", DefaultColorHex = "#B366FF",
                Rows = new string[] { "00110", "01100", "11110", "00110", "01100" } },
            new StaticIconDef { Id = "note", Zh = "音符", En = "Note", DefaultColorHex = "#7DF9FF",
                Rows = new string[] { "00110", "00101", "00100", "01100", "11100" } },
            new StaticIconDef { Id = "crown", Zh = "王冠", En = "Crown", DefaultColorHex = "#FFB020",
                Rows = new string[] { "10101", "11111", "11111", "01110", "01110" } },
            new StaticIconDef { Id = "ghost", Zh = "幽灵", En = "Ghost", DefaultColorHex = "#B9E6FF",
                Rows = new string[] { "01110", "11111", "10101", "11111", "11011" } },
            new StaticIconDef { Id = "gem", Zh = "钻石", En = "Gem", DefaultColorHex = "#66F0FF",
                Rows = new string[] { "00100", "01010", "10001", "01010", "00100" } }
        };
    }

    /// <summary>A static icon resolved to actual LEDs of the active profile.</summary>
    internal sealed class StaticPattern
    {
        public StaticIconDef Def;
        public readonly List<LayoutLed> Leds = new List<LayoutLed>();
        public readonly HashSet<string> KeyNames = new HashSet<string>();
        public readonly List<int> LedKeys = new List<int>();
    }

    internal static class StaticIconMapper
    {
        /// <summary>
        /// Maps a 5x5 logical pixel grid onto the first five main key rows of the keyboard,
        /// choosing the key in each row nearest to a fixed physical column grid.
        /// </summary>
        public static string[,] BuildCellMap(DeviceLayout layout)
        {
            SortedDictionary<int, List<LayoutLed>> groups = new SortedDictionary<int, List<LayoutLed>>();
            for (int i = 0; i < layout.Leds.Count; i++)
            {
                LayoutLed led = layout.Leds[i];
                if (!led.IsKey) continue;
                int key = (int)Math.Round(led.Py * 10.0);
                List<LayoutLed> list;
                if (!groups.TryGetValue(key, out list)) { list = new List<LayoutLed>(); groups[key] = list; }
                list.Add(led);
            }
            List<List<LayoutLed>> rows = new List<List<LayoutLed>>();
            foreach (KeyValuePair<int, List<LayoutLed>> kv in groups)
            {
                if (kv.Value.Count < 8) continue;
                List<LayoutLed> row = kv.Value;
                row.Sort(delegate(LayoutLed a, LayoutLed b) { return a.Px.CompareTo(b.Px); });
                rows.Add(row);
            }
            if (rows.Count == 0) return new string[5, 5];
            if (rows.Count > 5) rows = rows.GetRange(0, 5);

            // typical key pitch = median of small adjacent gaps
            List<double> diffs = new List<double>();
            for (int r = 0; r < rows.Count; r++)
            {
                for (int i = 1; i < rows[r].Count; i++)
                {
                    double d = rows[r][i].Px - rows[r][i - 1].Px;
                    if (d > 0.5 && d < 2.4) diffs.Add(d);
                }
            }
            diffs.Sort();
            double pitch = diffs.Count > 0 ? diffs[diffs.Count / 2] : 1.9;
            double centerX = 0.0;
            for (int r = 0; r < rows.Count; r++)
            {
                centerX += (rows[r][0].Px + rows[r][rows[r].Count - 1].Px) / 2.0;
            }
            centerX /= rows.Count;

            string[,] map = new string[5, 5];
            for (int r = 0; r < 5; r++)
            {
                List<LayoutLed> row = rows[Math.Min(r, rows.Count - 1)];
                HashSet<string> used = new HashSet<string>();
                for (int c = 0; c < 5; c++)
                {
                    double target = centerX + (c - 2) * pitch;
                    LayoutLed best = null;
                    double bd = double.MaxValue;
                    for (int i = 0; i < row.Count; i++)
                    {
                        if (used.Contains(row[i].Name)) continue;
                        double d = Math.Abs(row[i].Px - target);
                        if (d < bd) { bd = d; best = row[i]; }
                    }
                    if (best != null) { used.Add(best.Name); map[r, c] = best.Name; }
                }
            }
            return map;
        }

        public static List<StaticPattern> BuildAll(DeviceLayout layout)
        {
            string[,] map = BuildCellMap(layout);
            Dictionary<string, LayoutLed> byName = new Dictionary<string, LayoutLed>();
            for (int i = 0; i < layout.Leds.Count; i++)
            {
                LayoutLed led = layout.Leds[i];
                if (led.IsKey) byName[led.Name] = led;
            }
            List<StaticPattern> result = new List<StaticPattern>();
            for (int k = 0; k < StaticIconCatalog.All.Length; k++)
            {
                StaticIconDef def = StaticIconCatalog.All[k];
                StaticPattern p = new StaticPattern();
                p.Def = def;
                for (int r = 0; r < 5 && r < def.Rows.Length; r++)
                {
                    string row = def.Rows[r];
                    for (int c = 0; c < 5 && c < row.Length; c++)
                    {
                        if (row[c] != '1') continue;
                        string name = map[r, c];
                        if (string.IsNullOrEmpty(name)) continue;
                        LayoutLed led;
                        if (!byName.TryGetValue(name, out led)) continue;
                        if (p.KeyNames.Add(name)) { p.Leds.Add(led); p.LedKeys.Add(led.Key); }
                    }
                }
                p.LedKeys.Sort();
                result.Add(p);
            }
            return result;
        }
    }

    /// <summary>Blink envelopes shared by the preview and the generated static scripts.</summary>
    internal static class BlinkMath
    {
        public const double BreathFreq = 0.4;       // 2.5 s period (SineWave)
        public const double SlowFreq = 0.8;         // 1.25 s period (square-ish CustomLinearWave)
        public const double FastFreq = 3.2;         // 0.3125 s period
        public const double HeartFreq = 0.833333333333; // 1.2 s period

        // Piecewise linear on/off waveform used for Slow and Fast blink (same nodes as the generated script).
        public static readonly double[][] BlinkNodes = new double[][]
        {
            new double[] { 0.0, 1.0 },
            new double[] { 0.46, 1.0 },
            new double[] { 0.50, 0.0 },
            new double[] { 0.96, 0.0 },
            new double[] { 1.0, 1.0 }
        };

        // Two soft pulses per cycle: "lub-dub" (main + weaker second pulse 0.25 phase later).
        public static readonly WavePeak[] HeartPeaks = new WavePeak[]
        {
            new WavePeak(0.0, 0.07, 1.0),
            new WavePeak(0.25, 0.085, 0.8)
        };

        public static double AlphaAt(BlinkMode mode, double t)
        {
            switch (mode)
            {
                case BlinkMode.Steady:
                    return 1.0;
                case BlinkMode.Breath:
                    {
                        double ph = Frac(t * BreathFreq);
                        return 0.5 - 0.5 * Math.Cos(2.0 * Math.PI * ph);
                    }
                case BlinkMode.SlowBlink:
                    return Piecewise(BlinkNodes, Frac(t * SlowFreq));
                case BlinkMode.FastBlink:
                    return Piecewise(BlinkNodes, Frac(t * FastFreq));
                case BlinkMode.Heartbeat:
                    return WaveMath.WaveAtPeaks(HeartPeaks, Frac(t * HeartFreq));
            }
            return 1.0;
        }

        private static double Frac(double v)
        {
            return v - Math.Floor(v);
        }

        private static double Piecewise(double[][] nodes, double p)
        {
            for (int i = 0; i < nodes.Length - 1; i++)
            {
                double x0 = nodes[i][0], y0 = nodes[i][1];
                double x1 = nodes[i + 1][0], y1 = nodes[i + 1][1];
                if (p >= x0 && p <= x1)
                {
                    if (x1 - x0 < 1e-12) return y1;
                    double u = (p - x0) / (x1 - x0);
                    return y0 + (y1 - y0) * u;
                }
            }
            return nodes[nodes.Length - 1][1];
        }
    }

    /// <summary>Builds and recognises Aura Creator static / breathing / blink scripts for a subset of LEDs.</summary>
    internal static class StaticScriptBuilder
    {
        public static string Build(string baseXml, StaticPattern pattern, Color color, BlinkMode mode)
        {
            if (pattern == null || pattern.LedKeys.Count == 0) throw new Exception("Static pattern has no lit keys.");
            string txt = baseXml;

            Match prov = Regex.Match(txt, "<effectProvider>.*?</effectProvider>", RegexOptions.Singleline);
            if (!prov.Success) throw new Exception("Base script has no effectProvider block.");
            Match vp = Regex.Match(prov.Value, "<viewport>([^<]+)</viewport>");
            if (!vp.Success) throw new Exception("Base script effectProvider has no viewport.");
            string viewport = vp.Groups[1].Value;

            string keyName;
            switch (mode)
            {
                case BlinkMode.Steady: keyName = "Static0"; break;
                case BlinkMode.Breath: keyName = "Breathing0"; break;
                default: keyName = "Strobing0"; break;
            }

            string provider = "<effectProvider><period>4700</period><queue><effect key=\"" + keyName + "\"><viewport>" + viewport +
                "</viewport><trigger>OneTime</trigger><delay>0</delay><duration>-1</duration><layer>0</layer></effect></queue></effectProvider>";
            txt = txt.Substring(0, prov.Index) + provider + txt.Substring(prov.Index + prov.Length);

            // usage: only the lit LEDs of the icon
            StringBuilder usage = new StringBuilder();
            usage.Append("<usage>");
            for (int i = 0; i < pattern.LedKeys.Count; i++)
            {
                usage.Append("<led key=\"").Append(pattern.LedKeys[i].ToString(CultureInfo.InvariantCulture)).Append("\" />");
            }
            usage.Append("</usage>");
            txt = ReplaceSingle(txt, "<usage>.*?</usage>", usage.ToString());

            // effectList
            string waveXml;
            switch (mode)
            {
                case BlinkMode.Steady:
                    waveXml = "<wave><type>ConstantWave</type><max>1</max><min>0</min><length>10</length><freq>0</freq><phase>0</phase><start>0</start><velocity>0</velocity><isCycle>0</isCycle><bindToSlot><slot key=\"ALPHA\" /></bindToSlot></wave>";
                    break;
                case BlinkMode.Breath:
                    waveXml = "<wave><type>SineWave</type><max>1</max><min>0</min><length>23</length><freq>" +
                        WaveNodes.FmtNumber(BlinkMath.BreathFreq) + "</freq><phase>0</phase><start>1</start><velocity>0</velocity><isCycle>0</isCycle><bindToSlot><slot key=\"ALPHA\" /></bindToSlot></wave>";
                    break;
                case BlinkMode.SlowBlink:
                case BlinkMode.FastBlink:
                    waveXml = BuildCustomWave(mode == BlinkMode.SlowBlink ? BlinkMath.SlowFreq : BlinkMath.FastFreq, BuildBlinkNodesXml());
                    break;
                case BlinkMode.Heartbeat:
                    waveXml = BuildCustomWave(BlinkMath.HeartFreq, BuildHeartNodesXml());
                    break;
                default:
                    throw new Exception("Unknown blink mode.");
            }

            string effect = "<effectList><effect key=\"" + keyName + "\"><viewportTransform><rotate><x>0</x><y>0</y><angle>0</angle></rotate><method key=\"point\" /></viewportTransform>" +
                "<waveList>" + waveXml + "</waveList>" + ScriptBuilder.BuildInitColor(color) + "</effect></effectList>";
            txt = ReplaceSingle(txt, "<effectList>.*?</effectList>", effect);
            return txt;
        }

        private static string BuildCustomWave(double freq, string customizedXml)
        {
            return "<wave><type>CustomLinearWave</type><max>1</max><min>0</min><length>23</length><freq>" +
                WaveNodes.FmtNumber(freq) + "</freq><phase>0</phase><start>0</start><velocity>0</velocity><isCycle>0</isCycle>" +
                customizedXml + "<bindToSlot><slot key=\"ALPHA\" /></bindToSlot></wave>";
        }

        private static string BuildBlinkNodesXml()
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("<customized>");
            for (int i = 0; i < BlinkMath.BlinkNodes.Length; i++)
            {
                double ph = BlinkMath.BlinkNodes[i][0];
                double fx = BlinkMath.BlinkNodes[i][1];
                sb.Append("<node><phase>").Append(ph.ToString("0.#########", CultureInfo.InvariantCulture)).Append("</phase><fx>")
                  .Append(fx.ToString("0.#########", CultureInfo.InvariantCulture)).Append("</fx></node>");
            }
            sb.Append("</customized>");
            return sb.ToString();
        }

        private static string BuildHeartNodesXml()
        {
            EffectDef dummy = new EffectDef();
            dummy.Peaks = BlinkMath.HeartPeaks;
            return WaveNodes.BuildCustomized(dummy);
        }

        private static string ReplaceSingle(string txt, string pattern, string replacement)
        {
            Regex rx = new Regex(pattern, RegexOptions.Singleline);
            if (rx.Matches(txt).Count != 1) throw new Exception("Base script does not contain exactly one match for " + pattern);
            return rx.Replace(txt, replacement, 1);
        }

        /// <summary>Recognises a static icon script generated by this tool. Returns false for key-press ripple scripts.</summary>
        public static bool Detect(string liveXml, List<StaticPattern> patterns, out int iconIndex, out int blinkIndex, out Color color)
        {
            iconIndex = -1;
            blinkIndex = 0;
            color = Color.White;
            try
            {
                if (string.IsNullOrEmpty(liveXml)) return false;
                if (!Regex.IsMatch(liveXml, "<method key=\"point\"\\s*/>")) return false;
                if (!Regex.IsMatch(liveXml, "<trigger>OneTime</trigger>")) return false;
                Match mu = Regex.Match(liveXml, "<usage>(.*?)</usage>", RegexOptions.Singleline);
                if (!mu.Success) return false;
                List<int> keys = new List<int>();
                foreach (Match m in Regex.Matches(mu.Groups[1].Value, "<led key=\"(\\d+)\""))
                {
                    int k;
                    if (int.TryParse(m.Groups[1].Value, out k)) keys.Add(k);
                }
                if (keys.Count == 0) return false;
                keys.Sort();

                Match mw = Regex.Match(liveXml, "<waveList>.*?<type>([^<]+)</type>.*?</waveList>", RegexOptions.Singleline);
                if (!mw.Success) return false;
                string waveType = mw.Groups[1].Value.Trim();
                string effectKey = "";
                Match mk = Regex.Match(liveXml, "<effectList><effect key=\"([^\"]+)\"");
                if (mk.Success) effectKey = mk.Groups[1].Value;

                BlinkMode mode;
                if (waveType == "ConstantWave")
                {
                    mode = BlinkMode.Steady;
                }
                else if (waveType == "SineWave")
                {
                    mode = BlinkMode.Breath;
                }
                else if (waveType == "SawToothWave")
                {
                    double f = ReadFreq(liveXml);
                    mode = f < 1.6 ? BlinkMode.SlowBlink : BlinkMode.FastBlink;
                }
                else if (waveType == "CustomLinearWave")
                {
                    Match mc = Regex.Match(liveXml, "<customized>.*?</customized>", RegexOptions.Singleline);
                    if (!mc.Success) return false;
                    double f = ReadFreq(liveXml);
                    string heart = BuildHeartNodesXml();
                    if (mc.Value == heart) mode = BlinkMode.Heartbeat;
                    else if (mc.Value == BuildBlinkNodesXml()) mode = f < 1.5 ? BlinkMode.SlowBlink : BlinkMode.FastBlink;
                    else return false;
                }
                else
                {
                    return false;
                }
                blinkIndex = BlinkCatalog.IndexOf(mode);

                if (patterns != null)
                {
                    for (int i = 0; i < patterns.Count; i++)
                    {
                        if (ListEquals(patterns[i].LedKeys, keys)) { iconIndex = i; break; }
                    }
                }
                if (!ScriptBuilder.TryReadInitColor(liveXml, out color)) color = Color.White;
                return true;
            }
            catch { return false; }
        }

        private static double ReadFreq(string xml)
        {
            Match mf = Regex.Match(xml, "<freq>([^<]+)</freq>");
            if (!mf.Success) return 0.0;
            return WaveNodes.ParseNumber(mf.Groups[1].Value);
        }

        private static bool ListEquals(List<int> a, List<int> b)
        {
            if (a.Count != b.Count) return false;
            for (int i = 0; i < a.Count; i++) { if (a[i] != b[i]) return false; }
            return true;
        }
    }
}
