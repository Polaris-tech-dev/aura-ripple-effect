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

        public string KindLabel(bool zh)
        {
            switch (Kind)
            {
                case "static": return zh ? "恒亮" : "Steady";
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
        public double LighterBoost = 0.235;
        public int PeriodMs = 3000;
        public readonly List<PresetLayer> Layers = new List<PresetLayer>();
        private string skeleton = "";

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
                    s += zh ? (" · " + namesZh + "可改色，底部光环跟随爱心变浅") : (" · " + namesEn + " recolorable, edge ring follows heart lighter");
                else
                    s += zh ? (" · " + namesZh + "可改色") : (" · " + namesEn + " recolorable");
            }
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
                for (int i = 0; i < keys.Count; i++) x = ReplaceEffectInitColorRaw(x, keys[i], "<initColor>#</initColor>");
            }
            catch { return ""; }
            return x;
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
            return txt;
        }

        /// <summary>True when liveXml is this preset (with any target colors); returns the colors in target order.</summary>
        public bool Matches(string liveXml, out Color[] targetColors)
        {
            targetColors = DefaultColors();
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

        /// <summary>
        /// Approximate animation state for the preview: LED key -> color. Layers are applied in queue order,
        /// so later layers overwrite earlier layers on shared keys. Mouse-only layers are skipped.
        /// </summary>
        public void Sample(double t, IList<Color> targetColors, DeviceLayout layout, Dictionary<int, Color> lit)
        {
            lit.Clear();
            Dictionary<int, LayoutLed> byKey = new Dictionary<int, LayoutLed>();
            for (int i = 0; i < layout.Leds.Count; i++) byKey[layout.Leds[i].Key] = layout.Leds[i];
            Color firstTarget = (targetColors != null && targetColors.Count > 0) ? targetColors[0] : Color.White;

            // Aura Creator treats earlier queue entries (lower layer index) as upper layers.
            // Walk from bottom to top so upper layers paint last and win on shared keys.
            for (int li = Layers.Count - 1; li >= 0; li--)
            {
                PresetLayer layer = Layers[li];
                if (layer.KeyboardLedKeys.Count == 0) continue;
                Color baseCol = layer.BaseColor;
                if (layer.ColorTargetIndex >= 0 && targetColors != null && layer.ColorTargetIndex < targetColors.Count)
                    baseCol = targetColors[layer.ColorTargetIndex];
                else if (layer.IsLighter)
                    baseCol = LightenColor(firstTarget, LighterBoost);

                if (layer.Kind == "static")
                {
                    for (int i = 0; i < layer.KeyboardLedKeys.Count; i++) lit[layer.KeyboardLedKeys[i]] = baseCol;
                }
                else if (layer.Kind == "strobe")
                {
                    double freq = layer.Freq > 0.01 ? layer.Freq : 1.0;
                    double p = t * freq;
                    double a = p - Math.Floor(p);
                    Color c = Scale(baseCol, a);
                    for (int i = 0; i < layer.KeyboardLedKeys.Count; i++) lit[layer.KeyboardLedKeys[i]] = c;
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
                        lit[keys[i]] = Scale(baseCol, a);
                    }
                }
                else
                {
                    double a = 0.5 + 0.5 * Math.Sin(2.0 * Math.PI * t * 0.5);
                    Color c = Scale(baseCol, a);
                    for (int i = 0; i < layer.KeyboardLedKeys.Count; i++) lit[layer.KeyboardLedKeys[i]] = c;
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
