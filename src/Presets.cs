using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;

namespace AuraRippleColor
{
    internal sealed class PresetLayer
    {
        public string EffectKey = "";
        public string ViewportKey = "";
        public string WaveType = "";
        public string MethodKey = "";
        public string Kind = "other"; // static | comet | strobe | other
        public Color BaseColor = Color.White;
        public double Freq = 0.0;
        public double Length = 0.0;
        public double Velocity = 0.0;
        public readonly List<int> KeyboardLedKeys = new List<int>();
        public int MouseLedCount = 0;
        public int ColorTargetIndex = -1;
        public bool IsEditable = false;
        public bool IsLighter = false;
        public bool IsStar = false;

        public string KindLabel(bool zh)
        {
            switch (Kind)
            {
                case "static": return zh ? "恒亮" : "Steady";
                case "breath": return zh ? "呼吸" : "Breath";
                case "comet": return zh ? "流星" : "Comet";
                case "strobe": return zh ? "闪烁" : "Flash";
                default: return zh ? "效果" : "Effect";
            }
        }
    }

    internal sealed class PresetColorTarget
    {
        public string EffectKey = "";
        public string Zh = "爱心";
        public string En = "Heart";
        public Color DefaultColor = Color.FromArgb(255, 0, 202);

        public string Name(bool zh) { return zh ? Zh : En; }
    }

    /// <summary>
    /// A project preset stored under profiles\&lt;id&gt;\presets\&lt;name&gt;\ (preset.ini + script.xml).
    /// The original project file (UserFiles\love.xml) is never modified; applying a preset writes its
    /// generated script through the ripple_probe carrier.
    /// </summary>
    internal sealed class ProjectPreset
    {
        public string Id = "";
        public string Zh = "";
        public string En = "";
        public string DescZh = "";
        public string DescEn = "";
        public string ScriptPath = "";
        public string OriginalScript = "";
        public readonly List<PresetColorTarget> ColorTargets = new List<PresetColorTarget>();
        public readonly List<string> LighterEffectKeys = new List<string>();
        public readonly List<string> StarEffects = new List<string>();
        public readonly List<string> CometEffects = new List<string>();
        public double LighterBoost = 0.235;
        public int PeriodMs = 3000;
        public double SpeedMin = 0.4, SpeedMax = 1.8;
        public double StarBrightnessMin = 0.2, StarBrightnessMax = 1.2;
        public double CometBrightnessMin = 0.0, CometBrightnessMax = 1.0;
        public readonly List<PresetLayer> Layers = new List<PresetLayer>();
        private string skeleton = "";

        public bool HasBreathLayers
        {
            get
            {
                for (int i = 0; i < Layers.Count; i++) if (Layers[i].Kind == "breath") return true;
                return false;
            }
        }

        public bool HasStarLayers { get { return StarEffects.Count > 0; } }

        public bool HasCometLayers { get { return CometEffects.Count > 0; } }

        public string Name(bool zh) { return zh ? Zh : En; }
        public string Desc(bool zh) { return zh ? DescZh : DescEn; }

        public string Meta(bool zh)
        {
            List<string> parts = new List<string>();
            int mouse = 0;
            for (int i = 0; i < Layers.Count; i++)
            {
                PresetLayer l = Layers[i];
                if (l.KeyboardLedKeys.Count > 0) parts.Add(l.KindLabel(zh) + " " + l.KeyboardLedKeys.Count.ToString(CultureInfo.InvariantCulture));
                mouse += l.MouseLedCount;
            }
            string s = zh
                ? (Layers.Count + " 图层 · 键盘：" + string.Join(" / ", parts.ToArray()))
                : (Layers.Count + " layers · keyboard: " + string.Join(" / ", parts.ToArray()));
            if (mouse > 0) s += zh ? (" · 鼠标 " + mouse + " 区") : (" · mouse " + mouse + " zones");
            if (ColorTargets.Count > 0)
            {
                string namesZh = "";
                string namesEn = "";
                for (int i = 0; i < ColorTargets.Count; i++)
                {
                    if (i > 0) { namesZh += "、"; namesEn += " & "; }
                    namesZh += ColorTargets[i].Zh;
                    namesEn += ColorTargets[i].En;
                }
                if (LighterEffectKeys.Count > 0)
                    s += zh ? (" · " + namesZh + "可改色，边缘 + 背面 ROG 眼 + 顶部 5 灯随爱心变浅") : (" · " + namesEn + " recolorable, edge + rear ROG eye + top 5 follow heart lighter");
                else
                    s += zh ? (" · " + namesZh + "可改色") : (" · " + namesEn + " recolorable");
            }
            if (HasBreathLayers) s += zh ? " · 可调流动速度" : " · adjustable flow speed";
            if (HasStarLayers) s += zh ? " · 可调星光亮度" : " · adjustable star glow";
            if (HasCometLayers) s += zh ? " · 可调流星亮度" : " · adjustable comet glow";
            return s;
        }

        private static string Normalize(string xml)
        {
            return (xml ?? "").TrimStart('\uFEFF').Trim();
        }

        private static string ReplaceEffectInitColorRaw(string xml, string effectKey, string replacement)
        {
            Match list = Regex.Match(xml, "<effectList>.*?</effectList>", RegexOptions.Singleline);
            if (!list.Success) throw new Exception("Preset script has no effectList.");
            Regex rx = new Regex("(<effect key=\"" + Regex.Escape(effectKey) + "\"><viewportTransform>.*?)(<initColor>.*?</initColor>)", RegexOptions.Singleline);
            MatchCollection ms = rx.Matches(list.Value);
            if (ms.Count != 1) throw new Exception("Preset script does not contain exactly one effect (" + effectKey + ") with initColor.");
            Match m = ms[0];
            string newList = list.Value.Substring(0, m.Index) + m.Groups[1].Value + replacement + list.Value.Substring(m.Index + m.Length);
            return xml.Substring(0, list.Index) + newList + xml.Substring(list.Index + list.Length);
        }

        private static string ReplaceEffectFreqRaw(string xml, string effectKey, string replacement)
        {
            Match list = Regex.Match(xml, "<effectList>.*?</effectList>", RegexOptions.Singleline);
            if (!list.Success) throw new Exception("Preset script has no effectList.");
            Regex rx = new Regex("(<effect key=\"" + Regex.Escape(effectKey) + "\"><viewportTransform>.*?<freq>)([^<]+)(</freq>)", RegexOptions.Singleline);
            MatchCollection ms = rx.Matches(list.Value);
            if (ms.Count != 1) throw new Exception("Preset script does not contain exactly one effect (" + effectKey + ") with freq.");
            Match m = ms[0];
            string newList = list.Value.Substring(0, m.Index) + m.Groups[1].Value + replacement + m.Groups[3].Value + list.Value.Substring(m.Index + m.Length);
            return xml.Substring(0, list.Index) + newList + xml.Substring(list.Index + list.Length);
        }

        private static string ReplaceEffectWaveRangeRaw(string xml, string effectKey, string maxValue, string minValue)
        {
            Match list = Regex.Match(xml, "<effectList>.*?</effectList>", RegexOptions.Singleline);
            if (!list.Success) throw new Exception("Preset script has no effectList.");
            Regex rx = new Regex("(<effect key=\"" + Regex.Escape(effectKey) + "\"><viewportTransform>.*?<wave>.*?<max>)([^<]+)(</max><min>)([^<]+)(</min>)", RegexOptions.Singleline);
            MatchCollection ms = rx.Matches(list.Value);
            if (ms.Count != 1) throw new Exception("Preset script does not contain exactly one effect (" + effectKey + ") with wave range.");
            Match m = ms[0];
            string newList = list.Value.Substring(0, m.Index) + m.Groups[1].Value + maxValue + m.Groups[3].Value + minValue + m.Groups[5].Value + list.Value.Substring(m.Index + m.Length);
            return xml.Substring(0, list.Index) + newList + xml.Substring(list.Index + list.Length);
        }

        private static bool TryReadEffectFreq(string xml, string effectKey, out double freq)
        {
            freq = 0.0;
            try
            {
                Match list = Regex.Match(Normalize(xml), "<effectList>.*?</effectList>", RegexOptions.Singleline);
                if (!list.Success) return false;
                Regex rx = new Regex("<effect key=\"" + Regex.Escape(effectKey) + "\"><viewportTransform>.*?<freq>([^<]+)</freq>", RegexOptions.Singleline);
                Match m = rx.Match(list.Value);
                if (!m.Success) return false;
                return double.TryParse(m.Groups[1].Value.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out freq);
            }
            catch { return false; }
        }

        private static bool TryReadEffectInitColor(string xml, string effectKey, out Color color)
        {
            color = Color.White;
            try
            {
                Match list = Regex.Match(Normalize(xml), "<effectList>.*?</effectList>", RegexOptions.Singleline);
                if (!list.Success) return false;
                Regex rx = new Regex("(<effect key=\"" + Regex.Escape(effectKey) + "\"><viewportTransform>.*?)(<initColor>.*?</initColor>)", RegexOptions.Singleline);
                Match m = rx.Match(list.Value);
                if (!m.Success) return false;
                return ScriptBuilder.TryReadInitColor(m.Groups[2].Value, out color);
            }
            catch { return false; }
        }

        private string MakeSkeleton(string xml)
        {
            string x = Normalize(xml);
            try
            {
                List<string> keys = new List<string>();
                for (int i = 0; i < ColorTargets.Count; i++) keys.Add(ColorTargets[i].EffectKey);
                for (int i = 0; i < LighterEffectKeys.Count; i++)
                {
                    if (!keys.Exists(delegate(string k) { return k.Equals(LighterEffectKeys[i], StringComparison.OrdinalIgnoreCase); }))
                        keys.Add(LighterEffectKeys[i]);
                }
                for (int i = 0; i < StarEffects.Count; i++)
                {
                    if (!keys.Exists(delegate(string k) { return k.Equals(StarEffects[i], StringComparison.OrdinalIgnoreCase); }))
                        keys.Add(StarEffects[i]);
                }
                for (int i = 0; i < CometEffects.Count; i++)
                {
                    if (!keys.Exists(delegate(string k) { return k.Equals(CometEffects[i], StringComparison.OrdinalIgnoreCase); }))
                        keys.Add(CometEffects[i]);
                }
                for (int i = 0; i < keys.Count; i++) x = ReplaceEffectInitColorRaw(x, keys[i], "<initColor>#</initColor>");
                for (int i = 0; i < Layers.Count; i++)
                {
                    if (Layers[i].Kind == "breath") x = ReplaceEffectFreqRaw(x, Layers[i].EffectKey, "#");
                }
                for (int i = 0; i < StarEffects.Count; i++) x = ReplaceEffectWaveRangeRaw(x, StarEffects[i], "#", "#");
                for (int i = 0; i < CometEffects.Count; i++) x = ReplaceEffectWaveRangeRaw(x, CometEffects[i], "#", "#");
            }
            catch { return ""; }
            return x;
        }

        /// <summary>Same hue/saturation, with HSL lightness multiplied by factor (used for star brightness).</summary>
        public static Color ScaleLightness(Color c, double factor)
        {
            double h, s, l;
            ColorMath.RgbToHsl(c, out h, out s, out l);
            double nl = Math.Max(0.0, Math.Min(1.0, l * factor));
            return ColorMath.HslToRgb(h, s, nl);
        }

        /// <summary>Same hue/saturation as the given color, with lightness raised by delta.</summary>
        public static Color LightenColor(Color c, double delta)
        {
            double h, s, l;
            ColorMath.RgbToHsl(c, out h, out s, out l);
            double nl = Math.Max(0.0, Math.Min(1.0, l + delta));
            return ColorMath.HslToRgb(h, s, nl);
        }

        /// <summary>Layer color shown in the preset card at the preset's default editable colors.</summary>
        public Color DisplayColor(PresetLayer layer)
        {
            if (layer.ColorTargetIndex >= 0 && layer.ColorTargetIndex < ColorTargets.Count) return ColorTargets[layer.ColorTargetIndex].DefaultColor;
            if (layer.IsLighter && ColorTargets.Count > 0) return LightenColor(ColorTargets[0].DefaultColor, LighterBoost);
            return layer.BaseColor;
        }

        public Color[] DefaultColors()
        {
            Color[] arr = new Color[ColorTargets.Count];
            for (int i = 0; i < arr.Length; i++) arr[i] = ColorTargets[i].DefaultColor;
            return arr;
        }

        public void Parse()
        {
            Layers.Clear();
            XmlDocument doc = new XmlDocument();
            doc.LoadXml(Normalize(OriginalScript));
            XmlElement root = doc.DocumentElement;
            if (root == null) throw new Exception("Preset script has no root element.");
            int periodParsed;
            if (int.TryParse(ChildText(root, "effectProvider/period"), NumberStyles.Integer, CultureInfo.InvariantCulture, out periodParsed) && periodParsed >= 200)
            {
                PeriodMs = periodParsed;
            }

            // group key -> keyboard LED keys / mouse LED count
            Dictionary<string, List<int>> kbGroups = new Dictionary<string, List<int>>();
            Dictionary<string, int> mouseGroups = new Dictionary<string, int>();
            foreach (XmlNode g in root.SelectNodes("viewport/group"))
            {
                string gk = Attr(g, "key");
                if (string.IsNullOrEmpty(gk)) continue;
                List<int> kb = new List<int>();
                int mouse = 0;
                foreach (XmlNode d in g.SelectNodes("device"))
                {
                    string model = ChildText(d, "model");
                    string dtype = ChildText(d, "type");
                    bool isMouse = model.IndexOf("GLADIUS", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                   dtype.IndexOf("Mouse", StringComparison.OrdinalIgnoreCase) >= 0;
                    int count = 0;
                    foreach (XmlNode led in d.SelectNodes("usage/led"))
                    {
                        count++;
                        if (!isMouse && !dtype.Equals("WallPaper", StringComparison.OrdinalIgnoreCase))
                        {
                            int k;
                            if (int.TryParse(Attr(led, "key"), NumberStyles.Integer, CultureInfo.InvariantCulture, out k)) kb.Add(k);
                        }
                    }
                    if (isMouse) mouse += count;
                }
                kbGroups[gk] = kb;
                mouseGroups[gk] = mouse;
            }

            Dictionary<string, XmlElement> effectDefs = new Dictionary<string, XmlElement>();
            foreach (XmlNode e in root.SelectNodes("effectList/effect"))
            {
                string ek = Attr(e, "key");
                if (!string.IsNullOrEmpty(ek) && !effectDefs.ContainsKey(ek)) effectDefs[ek] = (XmlElement)e;
            }

            foreach (XmlNode q in root.SelectNodes("effectProvider/queue/effect"))
            {
                PresetLayer layer = new PresetLayer();
                layer.EffectKey = Attr(q, "key") ?? "";
                layer.ViewportKey = ChildText(q, "viewport");
                List<int> kb;
                if (layer.ViewportKey != null && kbGroups.TryGetValue(layer.ViewportKey, out kb)) layer.KeyboardLedKeys.AddRange(kb);
                int mouseCount;
                if (layer.ViewportKey != null && mouseGroups.TryGetValue(layer.ViewportKey, out mouseCount)) layer.MouseLedCount = mouseCount;

                XmlElement ef;
                if (effectDefs.TryGetValue(layer.EffectKey, out ef))
                {
                    XmlNode method = ef.SelectSingleNode("viewportTransform/method");
                    layer.MethodKey = Attr(method, "key") ?? "";
                    XmlNode wave = ef.SelectSingleNode("waveList/wave");
                    if (wave != null)
                    {
                        layer.WaveType = ChildText(wave, "type") ?? "";
                        double.TryParse(ChildText(wave, "freq"), NumberStyles.Float, CultureInfo.InvariantCulture, out layer.Freq);
                        double.TryParse(ChildText(wave, "length"), NumberStyles.Float, CultureInfo.InvariantCulture, out layer.Length);
                        double.TryParse(ChildText(wave, "velocity"), NumberStyles.Float, CultureInfo.InvariantCulture, out layer.Velocity);
                    }
                    XmlNode ic = ef.SelectSingleNode("initColor");
                    Color c;
                    if (ic != null && ScriptBuilder.TryReadInitColor(ic.OuterXml, out c)) layer.BaseColor = c;
                }

                if (layer.MethodKey.StartsWith("Orthogona", StringComparison.OrdinalIgnoreCase) ||
                    layer.EffectKey.StartsWith("Comet", StringComparison.OrdinalIgnoreCase)) layer.Kind = "comet";
                else if (layer.WaveType == "SawToothWave") layer.Kind = "strobe";
                else if (layer.WaveType == "SineWave") layer.Kind = "breath";
                else if (layer.WaveType == "ConstantWave") layer.Kind = "static";

                for (int i = 0; i < ColorTargets.Count; i++)
                {
                    if (layer.EffectKey.Equals(ColorTargets[i].EffectKey, StringComparison.OrdinalIgnoreCase))
                    {
                        layer.ColorTargetIndex = i;
                        break;
                    }
                }
                layer.IsEditable = layer.ColorTargetIndex >= 0;
                layer.IsLighter = !layer.IsEditable && LighterEffectKeys.Exists(delegate(string key) { return key.Equals(layer.EffectKey, StringComparison.OrdinalIgnoreCase); });
                layer.IsStar = StarEffects.Exists(delegate(string key) { return key.Equals(layer.EffectKey, StringComparison.OrdinalIgnoreCase); });
                Layers.Add(layer);
            }
            skeleton = MakeSkeleton(OriginalScript);
        }

        private static string Attr(XmlNode n, string name)
        {
            if (n == null || n.Attributes == null) return null;
            XmlAttribute a = n.Attributes[name];
            return a == null ? null : a.Value;
        }

        private static string ChildText(XmlNode n, string name)
        {
            if (n == null) return null;
            XmlNode c = n.SelectSingleNode(name);
            return c == null ? null : c.InnerText.Trim();
        }

        /// <summary>
        /// Returns the preset script with each color target layer's initColor replaced by its color.
        /// Layers listed in lighter_effects get the same hue/saturation as the first target (heart),
        /// with a lighter lightness.
        /// </summary>
        public string BuildScript(IList<Color> targetColors)
        {
            return BuildScript(targetColors, 1.0, 1.0, 1.0);
        }

        public string BuildScript(IList<Color> targetColors, double speedScale, double starBrightness)
        {
            return BuildScript(targetColors, speedScale, starBrightness, 1.0);
        }

        public string BuildScript(IList<Color> targetColors, double speedScale, double starBrightness, double cometBrightness)
        {
            string txt = OriginalScript;
            if (ColorTargets.Count > 0 && targetColors != null)
            {
                for (int i = 0; i < ColorTargets.Count && i < targetColors.Count; i++)
                {
                    txt = ReplaceEffectInitColorRaw(txt, ColorTargets[i].EffectKey, ScriptBuilder.BuildInitColor(targetColors[i]));
                }
                Color baseColor = targetColors.Count > 0 ? targetColors[0] : Color.White;
                for (int i = 0; i < LighterEffectKeys.Count; i++)
                {
                    txt = ReplaceEffectInitColorRaw(txt, LighterEffectKeys[i], ScriptBuilder.BuildInitColor(LightenColor(baseColor, LighterBoost)));
                }
            }
            double sp = Math.Max(SpeedMin, Math.Min(SpeedMax, speedScale));
            double sb = Math.Max(StarBrightnessMin, Math.Min(StarBrightnessMax, starBrightness));
            for (int i = 0; i < Layers.Count; i++)
            {
                PresetLayer layer = Layers[i];
                if (layer.Kind == "breath") txt = ReplaceEffectFreqRaw(txt, layer.EffectKey, WaveNodes.FmtNumber(layer.Freq * sp));
            }
            if (StarEffects.Count > 0)
            {
                for (int i = 0; i < StarEffects.Count; i++)
                {
                    string key = StarEffects[i];
                    PresetLayer star = Layers.Find(delegate(PresetLayer l) { return l.EffectKey.Equals(key, StringComparison.OrdinalIgnoreCase); });
                    if (star == null) continue;
                    txt = ReplaceEffectInitColorRaw(txt, star.EffectKey, ScriptBuilder.BuildInitColor(ScaleLightness(star.BaseColor, sb)));
                    // At 0% the star layer becomes fully transparent (max=min=0) so the aurora bands show through unchanged.
                    if (sb <= 1e-6) txt = ReplaceEffectWaveRangeRaw(txt, star.EffectKey, "0", "0");
                    else txt = ReplaceEffectWaveRangeRaw(txt, star.EffectKey, "1", "0");
                }
            }
            double cb = Math.Max(CometBrightnessMin, Math.Min(CometBrightnessMax, cometBrightness));
            for (int i = 0; i < CometEffects.Count; i++)
            {
                string key = CometEffects[i];
                PresetLayer comet = Layers.Find(delegate(PresetLayer l) { return l.EffectKey.Equals(key, StringComparison.OrdinalIgnoreCase); });
                if (comet == null) continue;
                txt = ReplaceEffectInitColorRaw(txt, comet.EffectKey, ScriptBuilder.BuildInitColor(ScaleLightness(comet.BaseColor, cb)));
                if (cb <= 1e-6) txt = ReplaceEffectWaveRangeRaw(txt, comet.EffectKey, "0", "0");
                else txt = ReplaceEffectWaveRangeRaw(txt, comet.EffectKey, "1", "0");
            }
            return txt;
        }

        /// <summary>True when liveXml is this preset (with any target colors); returns the colors in target order.</summary>
        public bool Matches(string liveXml, out Color[] targetColors)
        {
            double sp, sb, cb;
            return Matches(liveXml, out targetColors, out sp, out sb, out cb);
        }

        /// <summary>Also returns the detected flow-speed scale and star-brightness factor from a live script.</summary>
        public bool Matches(string liveXml, out Color[] targetColors, out double speedScale, out double starBrightness)
        {
            double cb;
            return Matches(liveXml, out targetColors, out speedScale, out starBrightness, out cb);
        }

        /// <summary>Also returns the detected comet-brightness factor from a live script.</summary>
        public bool Matches(string liveXml, out Color[] targetColors, out double speedScale, out double starBrightness, out double cometBrightness)
        {
            targetColors = DefaultColors();
            speedScale = 1.0;
            starBrightness = 1.0;
            cometBrightness = 1.0;
            try
            {
                string live = Normalize(liveXml);
                if (string.IsNullOrEmpty(skeleton)) return false;
                if (MakeSkeleton(live) != skeleton) return false;
                for (int i = 0; i < ColorTargets.Count; i++)
                {
                    Color c;
                    if (TryReadEffectInitColor(live, ColorTargets[i].EffectKey, out c)) targetColors[i] = c;
                }
                for (int i = 0; i < Layers.Count; i++)
                {
                    PresetLayer l = Layers[i];
                    if (l.Kind != "breath" || l.Freq <= 1e-6) continue;
                    double f;
                    if (TryReadEffectFreq(live, l.EffectKey, out f))
                    {
                        speedScale = Math.Max(SpeedMin, Math.Min(SpeedMax, f / l.Freq));
                        break;
                    }
                }
                for (int i = 0; i < StarEffects.Count; i++)
                {
                    PresetLayer star = Layers.Find(delegate(PresetLayer l) { return l.EffectKey.Equals(StarEffects[i], StringComparison.OrdinalIgnoreCase); });
                    if (star == null) continue;
                    Color c;
                    if (TryReadEffectInitColor(live, star.EffectKey, out c))
                    {
                        double baseL, liveL, h, s;
                        ColorMath.RgbToHsl(star.BaseColor, out h, out s, out baseL);
                        ColorMath.RgbToHsl(c, out h, out s, out liveL);
                        if (baseL > 1e-6) starBrightness = Math.Max(StarBrightnessMin, Math.Min(StarBrightnessMax, liveL / baseL));
                        break;
                    }
                }
                for (int i = 0; i < CometEffects.Count; i++)
                {
                    PresetLayer comet = Layers.Find(delegate(PresetLayer l) { return l.EffectKey.Equals(CometEffects[i], StringComparison.OrdinalIgnoreCase); });
                    if (comet == null) continue;
                    Color c;
                    if (TryReadEffectInitColor(live, comet.EffectKey, out c))
                    {
                        double baseL, liveL, h, s;
                        ColorMath.RgbToHsl(comet.BaseColor, out h, out s, out baseL);
                        ColorMath.RgbToHsl(c, out h, out s, out liveL);
                        if (baseL > 1e-6) cometBrightness = Math.Max(CometBrightnessMin, Math.Min(CometBrightnessMax, liveL / baseL));
                        break;
                    }
                }
                return true;
            }
            catch { return false; }
        }

        private static Color Scale(Color c, double a)
        {
            a = Math.Max(0.0, Math.Min(1.0, a));
            return Color.FromArgb(255,
                (int)Math.Round(c.R * a),
                (int)Math.Round(c.G * a),
                (int)Math.Round(c.B * a));
        }

        /// <summary>Alpha-over composite of src over dst; transparent layers reveal lower layers, as Aura Creator does.</summary>
        private static Color Composite(Color dst, Color src, double a)
        {
            a = Math.Max(0.0, Math.Min(1.0, a));
            return Color.FromArgb(255,
                (int)Math.Round(src.R * a + dst.R * (1.0 - a)),
                (int)Math.Round(src.G * a + dst.G * (1.0 - a)),
                (int)Math.Round(src.B * a + dst.B * (1.0 - a)));
        }

        private static void BlendKey(Dictionary<int, Color> lit, int key, Color src, double a)
        {
            Color under;
            if (!lit.TryGetValue(key, out under)) under = Color.Black;
            lit[key] = Composite(under, src, a);
        }

        /// <summary>
        /// Approximate animation state for the preview: LED key -> color. Aura Creator treats earlier queue
        /// entries (lower layer index) as upper layers, so we walk bottom to top and alpha-composite each
        /// layer over the layers below it. Mouse-only layers are skipped.
        /// </summary>
        public void Sample(double t, IList<Color> targetColors, DeviceLayout layout, Dictionary<int, Color> lit)
        {
            Sample(t, targetColors, 1.0, 1.0, 1.0, layout, lit);
        }

        public void Sample(double t, IList<Color> targetColors, double speedScale, double starBrightness, DeviceLayout layout, Dictionary<int, Color> lit)
        {
            Sample(t, targetColors, speedScale, starBrightness, 1.0, layout, lit);
        }

        public void Sample(double t, IList<Color> targetColors, double speedScale, double starBrightness, double cometBrightness, DeviceLayout layout, Dictionary<int, Color> lit)
        {
            lit.Clear();
            Dictionary<int, LayoutLed> byKey = new Dictionary<int, LayoutLed>();
            for (int i = 0; i < layout.Leds.Count; i++) byKey[layout.Leds[i].Key] = layout.Leds[i];
            Color firstTarget = (targetColors != null && targetColors.Count > 0) ? targetColors[0] : Color.White;

            for (int li = Layers.Count - 1; li >= 0; li--)
            {
                PresetLayer layer = Layers[li];
                if (layer.KeyboardLedKeys.Count == 0) continue;
                if (layer.IsStar && starBrightness <= 1e-6) continue;
                if (layer.Kind == "comet" && cometBrightness <= 1e-6) continue;
                Color baseCol = layer.BaseColor;
                if (layer.ColorTargetIndex >= 0 && targetColors != null && layer.ColorTargetIndex < targetColors.Count)
                    baseCol = targetColors[layer.ColorTargetIndex];
                else if (layer.IsLighter)
                    baseCol = LightenColor(firstTarget, LighterBoost);
                if (layer.IsStar) baseCol = ScaleLightness(baseCol, starBrightness);
                else if (layer.Kind == "comet") baseCol = ScaleLightness(baseCol, cometBrightness);

                if (layer.Kind == "static")
                {
                    for (int i = 0; i < layer.KeyboardLedKeys.Count; i++) BlendKey(lit, layer.KeyboardLedKeys[i], baseCol, 1.0);
                }
                else if (layer.Kind == "strobe")
                {
                    double freq = layer.Freq > 0.01 ? layer.Freq : 1.0;
                    double p = t * freq;
                    double a = p - Math.Floor(p);
                    for (int i = 0; i < layer.KeyboardLedKeys.Count; i++) BlendKey(lit, layer.KeyboardLedKeys[i], baseCol, a);
                }
                else if (layer.Kind == "breath")
                {
                    // Aura SineWave breathing: alpha = 0.5 - 0.5 * cos(2*pi*freq*t), scaled by flow speed.
                    double freq = (layer.Freq > 0.01 ? layer.Freq : 0.4) * speedScale;
                    double a = 0.5 - 0.5 * Math.Cos(2.0 * Math.PI * t * freq);
                    for (int i = 0; i < layer.KeyboardLedKeys.Count; i++) BlendKey(lit, layer.KeyboardLedKeys[i], baseCol, a);
                }
                else if (layer.Kind == "comet")
                {
                    List<int> keys = new List<int>();
                    for (int i = 0; i < layer.KeyboardLedKeys.Count; i++)
                    {
                        if (byKey.ContainsKey(layer.KeyboardLedKeys[i])) keys.Add(layer.KeyboardLedKeys[i]);
                    }
                    keys.Sort(delegate(int a, int b)
                    {
                        int cmp = byKey[a].Gx.CompareTo(byKey[b].Gx);
                        return cmp != 0 ? cmp : byKey[a].Gy.CompareTo(byKey[b].Gy);
                    });
                    if (keys.Count == 0) continue;
                    double minX = double.MaxValue, maxX = double.MinValue;
                    for (int i = 0; i < keys.Count; i++)
                    {
                        double x = byKey[keys[i]].Gx;
                        if (x < minX) minX = x;
                        if (x > maxX) maxX = x;
                    }
                    if (maxX - minX < 0.001) maxX = minX + 1.0;
                    double period = Math.Max(0.2, PeriodMs / 1000.0);
                    double phase = (t / period) % 1.0;
                    double head = phase * 1.5 - 0.25;
                    const double tail = 0.55;
                    for (int i = 0; i < keys.Count; i++)
                    {
                        double u = (byKey[keys[i]].Gx - minX) / (maxX - minX);
                        double d = head - u;
                        double a = 0.07;
                        if (d >= 0 && d <= tail) a = Math.Max(a, Math.Pow(1.0 - d / tail, 1.5));
                        BlendKey(lit, keys[i], baseCol, a);
                    }
                }
                else
                {
                    double a = 0.5 - 0.5 * Math.Cos(2.0 * Math.PI * t * 0.5);
                    for (int i = 0; i < layer.KeyboardLedKeys.Count; i++) BlendKey(lit, layer.KeyboardLedKeys[i], baseCol, a);
                }
            }
        }
    }

    internal static class ProjectPresetCatalog
    {
        private static bool TryParseHex(string raw, out Color color)
        {
            color = Color.White;
            if (string.IsNullOrEmpty(raw)) return false;
            raw = raw.Trim();
            if (!Regex.IsMatch(raw, "^#[0-9A-Fa-f]{6}$")) return false;
            color = ColorTranslator.FromHtml(raw);
            return true;
        }

        public static List<ProjectPreset> LoadAll(string profileDir)
        {
            List<ProjectPreset> list = new List<ProjectPreset>();
            try
            {
                string dir = Path.Combine(profileDir, "presets");
                if (!Directory.Exists(dir)) return list;
                string[] subs = Directory.GetDirectories(dir);
                Array.Sort(subs, StringComparer.OrdinalIgnoreCase);
                foreach (string sub in subs)
                {
                    string ini = Path.Combine(sub, "preset.ini");
                    if (!File.Exists(ini)) continue;
                    Dictionary<string, string> kv = new Dictionary<string, string>();
                    foreach (string raw in File.ReadAllLines(ini))
                    {
                        string line = raw.Trim();
                        if (line.Length == 0 || line.StartsWith("#") || line.StartsWith(";")) continue;
                        int eq = line.IndexOf('=');
                        if (eq <= 0) continue;
                        string k = line.Substring(0, eq).Trim().ToLowerInvariant();
                        string v = line.Substring(eq + 1).Trim();
                        if (!kv.ContainsKey(k)) kv[k] = v;
                    }
                    ProjectPreset p = new ProjectPreset();
                    string v2;
                    p.Id = kv.TryGetValue("id", out v2) && v2.Length > 0 ? v2 : Path.GetFileName(sub);
                    p.Zh = kv.TryGetValue("zh", out v2) ? v2 : p.Id;
                    p.En = kv.TryGetValue("en", out v2) ? v2 : p.Id;
                    p.DescZh = kv.TryGetValue("desc_zh", out v2) ? v2 : "";
                    p.DescEn = kv.TryGetValue("desc_en", out v2) ? v2 : "";

                    // color target 1 (backwards-compatible keys: color_effect / default_color)
                    string eff;
                    if (kv.TryGetValue("color_effect", out eff) && eff.Trim().Length > 0)
                    {
                        PresetColorTarget t = new PresetColorTarget();
                        t.EffectKey = eff.Trim();
                        t.Zh = kv.TryGetValue("color_zh", out v2) && v2.Length > 0 ? v2 : "爱心";
                        t.En = kv.TryGetValue("color_en", out v2) && v2.Length > 0 ? v2 : "Heart";
                        Color def;
                        if (kv.TryGetValue("default_color", out v2) && TryParseHex(v2, out def)) t.DefaultColor = def;
                        p.ColorTargets.Add(t);
                    }
                    // additional color targets: color2_effect / color2_default / color2_zh / color2_en ...
                    for (int i = 2; i <= 8; i++)
                    {
                        string prefix = "color" + i.ToString(CultureInfo.InvariantCulture) + "_";
                        if (!kv.TryGetValue(prefix + "effect", out eff) || eff.Trim().Length == 0) continue;
                        PresetColorTarget t = new PresetColorTarget();
                        t.EffectKey = eff.Trim();
                        t.Zh = kv.TryGetValue(prefix + "zh", out v2) && v2.Length > 0 ? v2 : (i == 2 ? "流星" : "图层" + i);
                        t.En = kv.TryGetValue(prefix + "en", out v2) && v2.Length > 0 ? v2 : (i == 2 ? "Comet" : "Layer " + i);
                        Color def;
                        if (kv.TryGetValue(prefix + "default", out v2) && TryParseHex(v2, out def)) t.DefaultColor = def;
                        else if (i == 2) t.DefaultColor = Color.White;
                        p.ColorTargets.Add(t);
                    }

                    string lighterRaw;
                    if (kv.TryGetValue("lighter_effects", out lighterRaw))
                    {
                        foreach (string key in lighterRaw.Split(','))
                        {
                            string k2 = key.Trim();
                            if (k2.Length > 0) p.LighterEffectKeys.Add(k2);
                        }
                    }
                    string starRaw;
                    if (kv.TryGetValue("star_effects", out starRaw))
                    {
                        foreach (string key in starRaw.Split(','))
                        {
                            string k2 = key.Trim();
                            if (k2.Length > 0) p.StarEffects.Add(k2);
                        }
                    }
                    string cometRaw;
                    if (kv.TryGetValue("comet_effects", out cometRaw))
                    {
                        foreach (string key in cometRaw.Split(','))
                        {
                            string k2 = key.Trim();
                            if (k2.Length > 0) p.CometEffects.Add(k2);
                        }
                    }
                    double dv;
                    if (kv.TryGetValue("speed_min", out v2) && double.TryParse(v2, NumberStyles.Float, CultureInfo.InvariantCulture, out dv)) p.SpeedMin = Math.Max(0.05, dv);
                    if (kv.TryGetValue("speed_max", out v2) && double.TryParse(v2, NumberStyles.Float, CultureInfo.InvariantCulture, out dv)) p.SpeedMax = Math.Max(p.SpeedMin + 0.05, dv);
                    if (kv.TryGetValue("star_min", out v2) && double.TryParse(v2, NumberStyles.Float, CultureInfo.InvariantCulture, out dv)) p.StarBrightnessMin = Math.Max(0.0, dv);
                    if (kv.TryGetValue("star_max", out v2) && double.TryParse(v2, NumberStyles.Float, CultureInfo.InvariantCulture, out dv)) p.StarBrightnessMax = Math.Max(p.StarBrightnessMin + 0.02, dv);
                    if (kv.TryGetValue("comet_min", out v2) && double.TryParse(v2, NumberStyles.Float, CultureInfo.InvariantCulture, out dv)) p.CometBrightnessMin = Math.Max(0.0, dv);
                    if (kv.TryGetValue("comet_max", out v2) && double.TryParse(v2, NumberStyles.Float, CultureInfo.InvariantCulture, out dv)) p.CometBrightnessMax = Math.Max(p.CometBrightnessMin + 0.02, dv);
                    string boostRaw;
                    double boost;
                    if (kv.TryGetValue("lighter_boost", out boostRaw) &&
                        double.TryParse(boostRaw, NumberStyles.Float, CultureInfo.InvariantCulture, out boost))
                    {
                        p.LighterBoost = Math.Max(0.0, Math.Min(1.0, boost));
                    }
                    string scriptFile = kv.TryGetValue("script", out v2) && v2.Length > 0 ? v2 : "script.xml";
                    p.ScriptPath = Path.Combine(sub, scriptFile);
                    if (!File.Exists(p.ScriptPath)) continue;
                    p.OriginalScript = File.ReadAllText(p.ScriptPath);
                    p.Parse();
                    list.Add(p);
                }
            }
            catch { }
            return list;
        }
    }
}
