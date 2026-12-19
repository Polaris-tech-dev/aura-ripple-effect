using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;

namespace AuraRippleEffect
{
    /// <summary>
    /// Race-overwrite injector.
    ///
    /// Aura Creator rewrites LocalState\UserScripts\ripple_probe.xml when "Save and Apply" is clicked.
    /// This helper waits for that write, lets Aura Creator finish writing, then replaces the file with
    /// our candidate script and verifies that the replacement stuck before Aura Creator reads it.
    ///
    /// Usage: inject_ripple.exe <candidate.xml> <target.xml> <log.json> [timeoutSeconds]
    /// Exit codes: 0 ok, 2 bad args, 3 setup error, 4 no write detected, 5 overwrite failed.
    /// </summary>
    internal static class InjectRipple
    {
        private sealed class State
        {
            public string phase = "start";
            public List<string> events = new List<string>();
            public bool done = false;
            public bool ok = false;
            public string error = null;
            public string baseline = "null";
            public bool wrote = false;
        }

        private static string logPath;

        private static int Main(string[] args)
        {
            if (args.Length < 3)
            {
                Console.Error.WriteLine("usage: inject_ripple.exe <candidate.xml> <target.xml> <log.json> [timeoutSeconds]");
                return 2;
            }
            string candidatePath = args[0];
            string targetPath = args[1];
            logPath = args[2];
            double timeout = 45.0;
            if (args.Length >= 4)
            {
                double parsed;
                if (double.TryParse(args[3], NumberStyles.Float, CultureInfo.InvariantCulture, out parsed) && parsed > 1.0)
                {
                    timeout = parsed;
                }
            }

            State st = new State();
            Save(st);

            byte[] cand;
            try
            {
                cand = File.ReadAllBytes(candidatePath);
                if (cand.Length == 0) throw new Exception("candidate script is empty: " + candidatePath);
            }
            catch (Exception ex)
            {
                st.phase = "exception";
                st.error = Describe(ex);
                st.done = true;
                Save(st);
                return 3;
            }

            long[] baseSig;
            try
            {
                baseSig = Sig(targetPath);
            }
            catch (Exception ex)
            {
                st.phase = "exception";
                st.error = Describe(ex);
                st.done = true;
                Save(st);
                return 3;
            }

            st.baseline = "{\"mtime_ticks\": " + baseSig[0].ToString(CultureInfo.InvariantCulture) +
                ", \"size\": " + baseSig[1].ToString(CultureInfo.InvariantCulture) +
                ", \"candidate_bytes\": " + cand.Length.ToString(CultureInfo.InvariantCulture) + "}";
            st.phase = "waiting";
            Save(st); // readiness handshake for apply_ripple.ps1

            Stopwatch sw = Stopwatch.StartNew();
            bool changed = false;
            while (sw.Elapsed.TotalSeconds < timeout)
            {
                try
                {
                    long[] sig = Sig(targetPath);
                    if (sig[0] != baseSig[0] || sig[1] != baseSig[1] || sig[1] == 0)
                    {
                        changed = true;
                        st.events.Add("{\"ev\": \"write-detected\", \"t\": " + Elapsed(sw) + ", \"size\": " + sig[1].ToString(CultureInfo.InvariantCulture) + "}");
                        break;
                    }
                }
                catch
                {
                    // file may be temporarily missing/replaced while Aura Creator saves
                }
                Thread.Sleep(1);
            }
            if (!changed)
            {
                st.phase = "no-write-detected";
                st.error = "Aura Creator did not write the UserScripts file (Save and Apply was not triggered, or the project/target path is wrong).";
                st.done = true;
                Save(st);
                return 4;
            }

            // Wait until Aura Creator has finished writing and the file is stable (~30 ms unchanged).
            long[] last = null;
            int stable = 0;
            while (sw.Elapsed.TotalSeconds < timeout + 5.0)
            {
                try
                {
                    long[] sig = Sig(targetPath);
                    if (sig[1] > 0 && last != null && sig[0] == last[0] && sig[1] == last[1])
                    {
                        stable++;
                        if (stable >= 6) break;
                    }
                    else
                    {
                        stable = 0;
                        last = sig;
                    }
                }
                catch
                {
                }
                Thread.Sleep(5);
            }

            // Overwrite with our candidate, then confirm the bytes stuck.
            for (int attempt = 1; attempt <= 10; attempt++)
            {
                try
                {
                    using (FileStream fs = new FileStream(targetPath, FileMode.Create, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete))
                    {
                        fs.Write(cand, 0, cand.Length);
                        fs.Flush(true);
                    }
                    st.wrote = true;
                }
                catch (Exception ex)
                {
                    st.error = Describe(ex);
                    Save(st);
                    Thread.Sleep(1);
                    continue;
                }

                Thread.Sleep(80);
                byte[] cur;
                try
                {
                    cur = ReadAllBytesShared(targetPath);
                }
                catch (Exception ex)
                {
                    st.error = Describe(ex);
                    Save(st);
                    continue;
                }

                if (BytesEqual(cur, cand))
                {
                    st.events.Add("{\"ev\": \"overwrite\", \"attempt\": " + attempt.ToString(CultureInfo.InvariantCulture) +
                        ", \"t\": " + Elapsed(sw) + ", \"bytes\": " + cand.Length.ToString(CultureInfo.InvariantCulture) + "}");
                    st.ok = true;
                    st.error = null;
                    break;
                }
                st.events.Add("{\"ev\": \"overwritten-back\", \"attempt\": " + attempt.ToString(CultureInfo.InvariantCulture) +
                    ", \"size\": " + cur.Length.ToString(CultureInfo.InvariantCulture) + "}");
            }

            st.phase = st.ok ? "done" : "failed";
            st.done = true;
            Save(st);
            return st.ok ? 0 : 5;
        }

        private static string Describe(Exception ex)
        {
            return ex.GetType().Name + ": " + ex.Message;
        }

        private static string Elapsed(Stopwatch sw)
        {
            return sw.Elapsed.TotalSeconds.ToString("0.###", CultureInfo.InvariantCulture);
        }

        private static long[] Sig(string path)
        {
            FileInfo fi = new FileInfo(path);
            if (!fi.Exists) throw new FileNotFoundException("target file not found: " + path, path);
            return new long[] { fi.LastWriteTimeUtc.Ticks, fi.Length };
        }

        private static byte[] ReadAllBytesShared(string path)
        {
            using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (MemoryStream ms = new MemoryStream())
            {
                byte[] buf = new byte[8192];
                int n;
                while ((n = fs.Read(buf, 0, buf.Length)) > 0) ms.Write(buf, 0, n);
                return ms.ToArray();
            }
        }

        private static bool BytesEqual(byte[] a, byte[] b)
        {
            if (a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++)
            {
                if (a[i] != b[i]) return false;
            }
            return true;
        }

        private static string Esc(string s)
        {
            if (s == null) return "";
            StringBuilder sb = new StringBuilder(s.Length + 16);
            foreach (char ch in s)
            {
                switch (ch)
                {
                    case '\\': sb.Append("\\\\"); break;
                    case '"': sb.Append("\\\""); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (ch < 32) sb.Append("\\u").Append(((int)ch).ToString("x4", CultureInfo.InvariantCulture));
                        else sb.Append(ch);
                        break;
                }
            }
            return sb.ToString();
        }

        private static string ToJson(State st)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("{\"phase\": \"").Append(Esc(st.phase)).Append("\", ");
            sb.Append("\"events\": [").Append(string.Join(", ", st.events.ToArray())).Append("], ");
            sb.Append("\"done\": ").Append(st.done ? "true" : "false").Append(", ");
            sb.Append("\"ok\": ").Append(st.ok ? "true" : "false").Append(", ");
            sb.Append("\"error\": ").Append(st.error == null ? "null" : "\"" + Esc(st.error) + "\"").Append(", ");
            sb.Append("\"baseline\": ").Append(st.baseline).Append(", ");
            sb.Append("\"wrote\": ").Append(st.wrote ? "true" : "false").Append("}");
            return sb.ToString();
        }

        private static void Save(State st)
        {
            string tmp = logPath + ".tmp";
            try
            {
                string json = ToJson(st);
                File.WriteAllText(tmp, json, new UTF8Encoding(false));
                if (File.Exists(logPath))
                {
                    try
                    {
                        File.Replace(tmp, logPath, null);
                    }
                    catch
                    {
                        File.Copy(tmp, logPath, true);
                        try { File.Delete(tmp); } catch { }
                    }
                }
                else
                {
                    File.Move(tmp, logPath);
                }
            }
            catch
            {
                // Logging failure must never break the injection loop.
            }
        }
    }
}
