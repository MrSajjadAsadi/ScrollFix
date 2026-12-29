using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace ScrollFix
{
    public sealed class SessionLogger
    {
        private const int MaxStoredEvents = 5000;
        private readonly List<WheelEventRecord> _history = new List<WheelEventRecord>(256);
        private readonly object _sync = new object();
        private long _lastSeq;

        public void Reset()
        {
            lock (_sync)
            {
                _history.Clear();
                _lastSeq = 0;
            }
        }

        public void DrainFrom(ScrollFilter filter)
        {
            if (filter == null) return;
            WheelEventRecord[] chunk = new WheelEventRecord[ScrollFilter.EventBufferSize];
            long latestSeq;
            int count = filter.GetEventsSince(_lastSeq, chunk, out latestSeq);
            if (count <= 0)
            {
                if (latestSeq < _lastSeq) _lastSeq = 0;
                return;
            }

            lock (_sync)
            {
                for (int i = 0; i < count; i++)
                {
                    _history.Add(chunk[i]);
                }
                if (_history.Count > MaxStoredEvents)
                {
                    _history.RemoveRange(0, _history.Count - MaxStoredEvents);
                }
                _lastSeq = latestSeq;
            }
        }

        public int Count
        {
            get
            {
                lock (_sync) { return _history.Count; }
            }
        }

        public void ExportCsv(string filePath)
        {
            List<WheelEventRecord> snapshot;
            lock (_sync)
            {
                snapshot = new List<WheelEventRecord>(_history);
            }

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("Sequence,TimestampUtc,Axis,Delta,ElapsedSinceAcceptedMs,Status");
            foreach (WheelEventRecord rec in snapshot)
            {
                string status;
                if (rec.WasInjected) status = "INJECTED";
                else if (rec.WasExcluded) status = "EXCLUDED";
                else if (rec.WasBlocked) status = "BLOCKED";
                else if (rec.IsReversalSwitch) status = "REVERSAL_OK";
                else status = "OK";

                string dt = rec.ElapsedSinceAcceptedMs >= 0 ? rec.ElapsedSinceAcceptedMs.ToString() : "";
                string ts = new DateTime(rec.TimestampUtcTicks, DateTimeKind.Utc).ToString("o");
                sb.AppendLine(string.Format("{0},{1},{2},{3},{4},{5}",
                    rec.Sequence, ts, rec.IsHorizontal ? "H" : "V", rec.Delta, dt, status));
            }

            File.WriteAllText(filePath, sb.ToString(), new UTF8Encoding(true));
        }
    }

    public sealed class UpdateCheckResult
    {
        public bool Success { get; set; }
        public bool UpdateAvailable { get; set; }
        public string LatestVersion { get; set; }
        public string ReleaseUrl { get; set; }
        public string ErrorMessage { get; set; }
    }

    public static class UpdateChecker
    {
        public static UpdateCheckResult CheckNow()
        {
            UpdateCheckResult res = new UpdateCheckResult();
            res.ReleaseUrl = AppInfo.ReleasesUrl;
            try
            {
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(AppInfo.LatestReleaseApiUrl);
                req.Method = "GET";
                req.Accept = "application/vnd.github+json";
                req.UserAgent = AppInfo.Name + "/" + AppInfo.Version;
                req.Timeout = 7000;
                req.ReadWriteTimeout = 7000;

                using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                using (Stream stream = resp.GetResponseStream())
                using (StreamReader reader = new StreamReader(stream, Encoding.UTF8))
                {
                    string json = reader.ReadToEnd();
                    Match tagMatch = Regex.Match(json, "\"tag_name\"\\s*:\\s*\"([^\"]+)\"");
                    Match urlMatch = Regex.Match(json, "\"html_url\"\\s*:\\s*\"(https://github\\.com/[^\"]+)\"");

                    if (!tagMatch.Success)
                    {
                        res.Success = false;
                        res.ErrorMessage = "No release tag found.";
                        return res;
                    }

                    string tag = tagMatch.Groups[1].Value.Trim();
                    res.LatestVersion = tag.TrimStart('v', 'V');
                    if (urlMatch.Success)
                        res.ReleaseUrl = urlMatch.Groups[1].Value;

                    res.UpdateAvailable = IsNewerVersion(res.LatestVersion, AppInfo.Version);
                    res.Success = true;
                }
            }
            catch (WebException ex)
            {
                HttpWebResponse httpResp = ex.Response as HttpWebResponse;
                if (httpResp != null && httpResp.StatusCode == HttpStatusCode.NotFound)
                {
                    // Repository exists without published releases yet -> treat as up to date
                    res.Success = true;
                    res.UpdateAvailable = false;
                    res.LatestVersion = AppInfo.Version;
                }
                else
                {
                    res.Success = false;
                    res.ErrorMessage = ex.Message;
                }
            }
            catch (Exception ex)
            {
                res.Success = false;
                res.ErrorMessage = ex.Message;
            }
            return res;
        }

        public static bool IsNewerVersion(string candidate, string current)
        {
            Version vCand;
            Version vCurr;
            string c1 = (candidate ?? "").Trim().TrimStart('v', 'V');
            string c2 = (current ?? "").Trim().TrimStart('v', 'V');
            int dash1 = c1.IndexOf('-');
            if (dash1 >= 0) c1 = c1.Substring(0, dash1);
            int dash2 = c2.IndexOf('-');
            if (dash2 >= 0) c2 = c2.Substring(0, dash2);

            if (Version.TryParse(c1, out vCand) && Version.TryParse(c2, out vCurr))
            {
                return vCand.CompareTo(vCurr) > 0;
            }
            return false;
        }
    }
}
