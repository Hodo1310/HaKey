// Kiểm tra bản mới trên GitHub Releases và cập nhật (tải HaKey.exe mới rồi chạy --install).
using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Text.RegularExpressions;

namespace HaKey
{
    public class UpdateInfo
    {
        public Version Version;
        public string Tag, DownloadUrl, PageUrl;
    }

    public static class Updater
    {
        public const string Repo = "Hodo1310/HaKey";
        public static string ReleasesPage { get { return "https://github.com/" + Repo + "/releases/latest"; } }

        static WebClient Client()
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            var wc = new WebClient();
            wc.Headers[HttpRequestHeader.UserAgent] = "HaKey-updater";
            wc.Headers[HttpRequestHeader.Accept] = "application/vnd.github+json";
            return wc;
        }

        public static Version Current { get { return new Version(Installer.Version); } }

        /// Hỏi GitHub bản phát hành mới nhất. Trả về null nếu không có bản mới hơn hoặc không kết nối được.
        public static UpdateInfo CheckNewer(out string error)
        {
            error = null;
            try
            {
                string json;
                using (WebClient wc = Client()) json = wc.DownloadString("https://api.github.com/repos/" + Repo + "/releases/latest");
                Match tag = Regex.Match(json, "\"tag_name\"\\s*:\\s*\"v?([0-9.]+)\"");
                Match url = Regex.Match(json, "\"browser_download_url\"\\s*:\\s*\"([^\"]+HaKey\\.exe)\"", RegexOptions.IgnoreCase);
                Match page = Regex.Match(json, "\"html_url\"\\s*:\\s*\"([^\"]+/releases/tag/[^\"]+)\"");
                if (!tag.Success || !url.Success) { error = "Không đọc được thông tin bản phát hành."; return null; }
                var info = new UpdateInfo();
                info.Version = new Version(tag.Groups[1].Value);
                info.Tag = "v" + tag.Groups[1].Value;
                info.DownloadUrl = url.Groups[1].Value;
                info.PageUrl = page.Success ? page.Groups[1].Value : ReleasesPage;
                return info.Version > Current ? info : null;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return null;
            }
        }

        /// Tải bản mới về thư mục tạm và chạy nó với --install (bản mới tự tắt bản đang chạy rồi cài đè).
        public static void DownloadAndInstall(UpdateInfo info)
        {
            string dir = Path.Combine(Path.GetTempPath(), "HaKey-update");
            Directory.CreateDirectory(dir);
            string file = Path.Combine(dir, "HaKey.exe");
            using (WebClient wc = Client()) wc.DownloadFile(info.DownloadUrl, file);
            if (new FileInfo(file).Length < 50000) throw new Exception("File tải về không đúng.");
            Process.Start(file, "--install");
        }
    }
}
