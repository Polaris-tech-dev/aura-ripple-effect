using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace AuraRippleColor
{
    internal sealed class WavePeak
    {
        public double Center;   // normalized phase 0..1 (0 = main ring leaving the pressed key)
        public double Width;    // half-width in normalized phase units
        public double Amp;      // 0..1

        public WavePeak(double center, double width, double amp)
        {
            Center = center;
            Width = width;
            Amp = amp;
        }
    }

    internal sealed class EffectDef
    {
        public string Id;
        public string Zh;
        public string En;
        public string DescZh;
        public string DescEn;
        public string MetaZh;
        public string MetaEn;
        public string DefaultColorHex;
        public double Length;
        public double Freq;
        public int DurationMs;
        public WavePeak[] Peaks;

        public string Name(bool zh) { return zh ? Zh : En; }
        public string Desc(bool zh) { return zh ? DescZh : DescEn; }
        public string Meta(bool zh) { return zh ? MetaZh : MetaEn; }
        public Color DefaultColor { get { return ColorTranslator.FromHtml(DefaultColorHex); } }
    }

    internal static class EffectCatalog
    {
        // All effects are pure radial CustomLinearWave profiles built on the same verified mechanism.
        public static readonly EffectDef[] All = new EffectDef[]
        {
            new EffectDef
            {
                Id = "pure-ripple", Zh = "纯白涟漪", En = "Pure Ripple", DefaultColorHex = "#FFFFFF",
                DescZh = "经典单环：从按下的键位扩散出一圈干净的光，到键盘边缘自然淡出、不反弹。",
                DescEn = "The classic single ring: a clean pulse expands from the pressed key and fades out at the keyboard edge.",
                MetaZh = "单环 · 约 24 格/秒 · 3.0 秒", MetaEn = "1 ring · ~24 cells/s · 3.0 s",
                Length = 120, Freq = 0.166667, DurationMs = 3000,
                Peaks = new WavePeak[] { new WavePeak(0, 0.025, 1) }
            },
            new EffectDef
            {
                Id = "echo-sonar", Zh = "回声声呐", En = "Echo Sonar", DefaultColorHex = "#66CCFF",
                DescZh = "按一下从键位连续荡出三圈声呐波，一圈接一圈向外扩散。",
                DescEn = "Press once and three sonar rings leave the key one after another.",
                MetaZh = "3 连发 · 每 2.94 秒一圈 · 6.4 秒", MetaEn = "3 pulses · one ring every 2.94 s · 6.4 s",
                Length = 120, Freq = 0.34, DurationMs = 6400,
                Peaks = new WavePeak[] { new WavePeak(0, 0.016, 1) }
            },
            new EffectDef
            {
                Id = "heartbeat", Zh = "心跳脉冲", En = "Heartbeat", DefaultColorHex = "#FF3399",
                DescZh = "“咚-哒”两圈紧跟着扩散，第二圈稍弱，像一次心跳。",
                DescEn = "A lub-dub pair of rings follows the key; the second one is slightly softer.",
                MetaZh = "双峰 · 尾环滞后约 8 格 · 2.3 秒", MetaEn = "2 peaks · trailing ring ~8 cells behind · 2.3 s",
                Length = 110, Freq = 0.19, DurationMs = 2300,
                Peaks = new WavePeak[] { new WavePeak(0, 0.018, 1), new WavePeak(0.93, 0.024, 0.72) }
            },
            new EffectDef
            {
                Id = "raindrop", Zh = "静水滴", En = "Raindrop", DefaultColorHex = "#7FD8FF",
                DescZh = "又宽又慢的淡蓝涟漪，像一滴水落进平静的水面。",
                DescEn = "A wide, slow, soft ripple, like a drop falling into still water.",
                MetaZh = "宽环 · 约 16 格/秒 · 4.2 秒", MetaEn = "Wide ring · ~16 cells/s · 4.2 s",
                Length = 110, Freq = 0.12, DurationMs = 4200,
                Peaks = new WavePeak[] { new WavePeak(0, 0.060, 0.9) }
            },
            new EffectDef
            {
                Id = "comet-tail", Zh = "流星拖尾", En = "Comet Tail", DefaultColorHex = "#FFC24A",
                DescZh = "前面一道亮金色细环，身后拖着一条渐渐消散的尾迹。",
                DescEn = "A bright thin golden ring with a broad, soft tail fading out behind it.",
                MetaZh = "主环 + 柔尾 · 拖尾约 10 格 · 3.6 秒", MetaEn = "Head + soft tail · ~10 cells trail · 3.6 s",
                Length = 120, Freq = 0.18, DurationMs = 3600,
                Peaks = new WavePeak[] { new WavePeak(0, 0.012, 1), new WavePeak(0.92, 0.050, 0.45) }
            },
            new EffectDef
            {
                Id = "key-spark", Zh = "按键火星", En = "Key Spark", DefaultColorHex = "#FF7A00",
                DescZh = "不横扫键盘，只在按下的键位附近闪出一团暖橙色火星，适合打字反馈。",
                DescEn = "No sweeping ring: a warm orange spark flashes around the pressed key like typing feedback.",
                MetaZh = "局部光团 · 约 9 格范围 · 0.8 秒", MetaEn = "Local spark · ~9 cells · 0.8 s",
                Length = 22, Freq = 0.5, DurationMs = 800,
                Peaks = new WavePeak[] { new WavePeak(0, 0.08, 1) }
            },
            new EffectDef
            {
                Id = "soft-halo", Zh = "柔光护盾", En = "Soft Halo", DefaultColorHex = "#51FFB0",
                DescZh = "从按键周围晕开一小圈薄荷色柔光，轻柔安静。",
                DescEn = "A small, soft mint halo gently blooms around the pressed key.",
                MetaZh = "局部柔光 · 约 23 格范围 · 1.4 秒", MetaEn = "Local halo · ~23 cells · 1.4 s",
                Length = 45, Freq = 0.3, DurationMs = 1400,
                Peaks = new WavePeak[] { new WavePeak(0, 0.12, 0.8) }
            },
            new EffectDef
            {
                Id = "pulsar", Zh = "脉冲星", En = "Pulsar", DefaultColorHex = "#7DF9FF",
                DescZh = "一道亮窄环领跑，身后跟着两道渐弱的尾环，像脉冲星扫过。",
                DescEn = "A bright narrow ring leads two weaker trailing rings, like a pulsar sweep.",
                MetaZh = "三重环 · 6 / 13 格拖尾 · 3.6 秒", MetaEn = "3 rings · 6 / 13 cells trail · 3.6 s",
                Length = 120, Freq = 0.16, DurationMs = 3600,
                Peaks = new WavePeak[] { new WavePeak(0, 0.012, 1), new WavePeak(0.95, 0.02, 0.45), new WavePeak(0.89, 0.03, 0.25) }
            }
        };
    }

    /// <summary>Waveform evaluation shared by the on-screen preview (mirrors scripts\... preview math).</summary>
    internal static class WaveMath
    {
        // Calibrated against observed behaviour: length=120, freq=0.166667 -> ~24 grid cells/s
        // (the default ring leaves the ~51.7-cell keyboard radius in about 2.15 s).
        public const double SpeedCalibration = 1.2;

        public static double WaveAt(EffectDef eff, double phase)
        {
            return WaveAtPeaks(eff.Peaks, phase);
        }

        public static double WaveAtPeaks(WavePeak[] peaks, double phase)
        {
            double p = phase - Math.Floor(phase);
            double sum = 0.0;
            for (int i = 0; i < peaks.Length; i++)
            {
                WavePeak pk = peaks[i];
                double d = p - pk.Center;
                d -= Math.Floor(d + 0.5); // wrap to [-0.5, 0.5]
                double s;
                if (d >= 0)
                {
                    if (d > pk.Width) continue;
                    s = d / pk.Width;
                }
                else
                {
                    if (-d > pk.Width) continue;
                    s = -d / pk.Width;
                }
                double co = Math.Cos(Math.PI * 0.5 * s);
                sum += pk.Amp * co * co;
            }
            return sum > 1.0 ? 1.0 : sum;
        }

        public static double AlphaAt(EffectDef eff, double t, double distance)
        {
            double dur = eff.DurationMs / 1000.0;
            if (t < 0 || t > dur) return 0.0;
            double period = 1.0 / eff.Freq;
            double speed = SpeedCalibration * eff.Length * eff.Freq;
            double best = 0.0;
            int kmax = (int)Math.Floor(t / period + 1e-9);
            if (kmax > 8) kmax = 8;
            for (int k = 0; k <= kmax; k++)
            {
                double tau = t - k * period;
                double r = speed * tau;
                double v = WaveAt(eff, (distance - r) / eff.Length);
                if (v > best) best = v;
            }
            return best;
        }
    }

    /// <summary>Builds the &lt;customized&gt; node list for a CustomLinearWave from peak definitions.</summary>
    internal static class WaveNodes
    {
        private const string Inv = "";

        public static string BuildCustomized(EffectDef eff)
        {
            Dictionary<long, double> values = new Dictionary<long, double>();
            for (int pi = 0; pi < eff.Peaks.Length; pi++)
            {
                WavePeak pk = eff.Peaks[pi];
                double c = ((pk.Center % 1.0) + 1.0) % 1.0;
                for (int j = -8; j <= 8; j++)
                {
                    double s = Math.Abs(j) / 8.0;
                    double co = Math.Cos(Math.PI * 0.5 * s);
                    double fx = pk.Amp * co * co;
                    double raw = c + pk.Width * (j / 8.0);
                    long key = PhaseKey(raw);
                    double prev;
                    if (values.TryGetValue(key, out prev)) values[key] = prev + fx;
                    else values[key] = fx;
                }
            }

            double v0 = 0.0;
            values.TryGetValue(0L, out v0);

            List<long> keys = new List<long>(values.Keys);
            keys.Sort();

            StringBuilder sb = new StringBuilder();
            sb.Append("<customized>");
            sb.Append("<node><phase>0</phase><fx>").Append(FmtFx(v0)).Append("</fx></node>");
            for (int i = 0; i < keys.Count; i++)
            {
                long k = keys[i];
                if (k == 0L) continue;
                double ph = k / 1e9;
                sb.Append("<node><phase>").Append(FmtPhase(ph)).Append("</phase><fx>").Append(FmtFx(values[k])).Append("</fx></node>");
            }
            sb.Append("<node><phase>1</phase><fx>").Append(FmtFx(v0)).Append("</fx></node>");
            sb.Append("</customized>");
            return sb.ToString();
        }

        private static long PhaseKey(double raw)
        {
            double p = ((raw % 1.0) + 1.0) % 1.0;
            long k = (long)Math.Round(p * 1e9);
            if (k >= 1000000000L) k = 0L;
            return k;
        }

        private static string FmtPhase(double v)
        {
            return Math.Round(v, 9).ToString("0.#########", CultureInfo.InvariantCulture);
        }

        private static string FmtFx(double v)
        {
            if (v < 0.0) v = 0.0;
            if (v > 1.0) v = 1.0;
            return Math.Round(v, 9).ToString("0.#########", CultureInfo.InvariantCulture);
        }

        public static string FmtNumber(double v)
        {
            return v.ToString("0.############", CultureInfo.InvariantCulture);
        }

        public static double ParseNumber(string s)
        {
            return double.Parse(s.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture);
        }
    }

    /// <summary>Turns the profile's base script into the script for an effect + color.</summary>
    internal static class ScriptBuilder
    {
        public static string Build(string baseXml, EffectDef eff, Color color)
        {
            string txt = baseXml;
            Match prov = Regex.Match(txt, "<effectProvider>.*?</effectProvider>", RegexOptions.Singleline);
            if (!prov.Success) throw new Exception("Base script has no effectProvider block.");
            if (!Regex.IsMatch(prov.Value, "<duration>\\d+</duration>")) throw new Exception("Base script has no effect duration.");
            string prov2 = Regex.Replace(prov.Value, "<duration>\\d+</duration>", "<duration>" + eff.DurationMs.ToString(CultureInfo.InvariantCulture) + "</duration>");
            txt = txt.Substring(0, prov.Index) + prov2 + txt.Substring(prov.Index + prov.Length);

            txt = ReplaceSingle(txt, "<length>[^<]+</length>", "<length>" + WaveNodes.FmtNumber(eff.Length) + "</length>");
            txt = ReplaceSingle(txt, "<freq>[^<]+</freq>", "<freq>" + WaveNodes.FmtNumber(eff.Freq) + "</freq>");
            txt = ReplaceSingle(txt, "<customized>.*?</customized>", WaveNodes.BuildCustomized(eff));
            txt = ReplaceSingle(txt, "<initColor>.*?</initColor>", BuildInitColor(color));
            return txt;
        }

        public static string BuildInitColor(Color c)
        {
            double h, s, l;
            ColorMath.RgbToHsl(c, out h, out s, out l);
            return "<initColor><hue>" + ColorMath.Fmt(h) + "</hue><saturation>" + ColorMath.Fmt(s) +
                "</saturation><lightness>" + ColorMath.Fmt(l) + "</lightness><alpha>1</alpha></initColor>";
        }

        private static string ReplaceSingle(string txt, string pattern, string replacement)
        {
            Regex rx = new Regex(pattern, RegexOptions.Singleline);
            if (rx.Matches(txt).Count != 1) throw new Exception("Base script does not contain exactly one match for " + pattern);
            return rx.Replace(txt, replacement, 1);
        }

        /// <summary>Returns the catalog index matching the waveform in liveXml, or -1 when it is a custom waveform.</summary>
        public static int MatchEffect(string liveXml)
        {
            try
            {
                Match ml = Regex.Match(liveXml, "<length>([^<]+)</length>");
                Match mf = Regex.Match(liveXml, "<freq>([^<]+)</freq>");
                Match mp = Regex.Match(liveXml, "<effectProvider>.*?<duration>(\\d+)</duration>.*?</effectProvider>", RegexOptions.Singleline);
                Match mc = Regex.Match(liveXml, "<customized>.*?</customized>", RegexOptions.Singleline);
                if (!ml.Success || !mf.Success || !mp.Success || !mc.Success) return -1;
                double len = WaveNodes.ParseNumber(ml.Groups[1].Value);
                double freq = WaveNodes.ParseNumber(mf.Groups[1].Value);
                int dur = int.Parse(mp.Groups[1].Value, CultureInfo.InvariantCulture);
                for (int i = 0; i < EffectCatalog.All.Length; i++)
                {
                    EffectDef eff = EffectCatalog.All[i];
                    if (eff.DurationMs != dur) continue;
                    if (Math.Abs(eff.Length - len) > 1e-6) continue;
                    if (Math.Abs(eff.Freq - freq) > 1e-6) continue;
                    if (WaveNodes.BuildCustomized(eff) == mc.Value) return i;
                }
            }
            catch { }
            return -1;
        }

        public static bool TryReadInitColor(string xml, out Color color)
        {
            color = Color.White;
            try
            {
                Match m = Regex.Match(xml, "<initColor>(.*?)</initColor>", RegexOptions.Singleline);
                if (!m.Success) return false;
                string block = m.Groups[1].Value;
                double h, s, l;
                if (!TryParseTag(block, "hue", out h)) return false;
                if (!TryParseTag(block, "saturation", out s)) return false;
                if (!TryParseTag(block, "lightness", out l)) return false;
                color = ColorMath.HslToRgb(h, s, l);
                return true;
            }
            catch { return false; }
        }

        private static bool TryParseTag(string block, string tag, out double value)
        {
            value = 0.0;
            Match m = Regex.Match(block, "<" + tag + ">([^<]+)</" + tag + ">");
            if (!m.Success) return false;
            return double.TryParse(m.Groups[1].Value.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out value);
        }
    }

    /// <summary>Per-device profile stored under profiles\&lt;id&gt;\ (profile.ini, layout.csv, base script, project).</summary>
    internal sealed class DeviceProfile
    {
        public string Id = "";
        public string Name = "";
        public string DeviceModel = "";
        public string DeviceCsv = "";
        public string LayoutFile = "layout.csv";
        public string BaseScriptFile = "effect_base.xml";
        public string ProjectFile = "ripple_probe.project.xml";
        public string Notes = "";
        public string Directory = "";

        public string BaseScriptPath { get { return Path.Combine(Directory, BaseScriptFile); } }
        public string LayoutPath { get { return Path.Combine(Directory, LayoutFile); } }
        public string ProjectPath { get { return Path.Combine(Directory, ProjectFile); } }

        public static DeviceProfile LoadFirst(string appDir)
        {
            try
            {
                string profilesDir = Path.Combine(appDir, "profiles");
                if (!System.IO.Directory.Exists(profilesDir)) return null;
                string[] dirs = System.IO.Directory.GetDirectories(profilesDir);
                Array.Sort(dirs, StringComparer.OrdinalIgnoreCase);
                foreach (string d in dirs)
                {
                    string ini = Path.Combine(d, "profile.ini");
                    if (!File.Exists(ini)) continue;
                    DeviceProfile p = new DeviceProfile();
                    p.Directory = d;
                    foreach (string raw in File.ReadAllLines(ini))
                    {
                        string line = raw.Trim();
                        if (line.Length == 0 || line.StartsWith("#") || line.StartsWith(";")) continue;
                        int eq = line.IndexOf('=');
                        if (eq <= 0) continue;
                        string key = line.Substring(0, eq).Trim().ToLowerInvariant();
                        string val = line.Substring(eq + 1).Trim();
                        switch (key)
                        {
                            case "id": p.Id = val; break;
                            case "name": p.Name = val; break;
                            case "device_model": p.DeviceModel = val; break;
                            case "device_csv": p.DeviceCsv = val; break;
                            case "layout": p.LayoutFile = val; break;
                            case "base_script": p.BaseScriptFile = val; break;
                            case "project": p.ProjectFile = val; break;
                            case "notes": p.Notes = val; break;
                        }
                    }
                    if (string.IsNullOrEmpty(p.Id)) p.Id = Path.GetFileName(d);
                    return p;
                }
            }
            catch { }
            return null;
        }
    }
}
