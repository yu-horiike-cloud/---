using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace FsrpcDiagram.Utils
{
    public class LogUtility
    {
        public static string FILENAME_FORMAT = "{0}_{1}.log";
        public static string FILENAME_DATE_FORMAT = "yyyyMMdd";
        /// <summary>ログファイルの最大保存期間</summary>
        public static int DAYS_LIMIT = 7;
        public string FilePath;
        public string Filename;
        public int Limit;
        private static DateTime _lastTime;
        private const string DATETIME_FORMAT = "yyyy年MM月dd日 HH:mm:ss ";

        public LogUtility(string path, string filename, int limit)
        {
            Directory.CreateDirectory(path);
            FilePath = path;
            Filename = filename;
            Limit = limit;
            DeleteOldLogs();
            _lastTime = DateTime.Now.Date;
        }

        public void WriteLog(string log)
        {
            using (StreamWriter sw = new StreamWriter(Path.Combine(FilePath, Filename), true, Encoding.GetEncoding(932)))
            {
                sw.WriteLine(string.Format("{0}{1}", DateTime.Now.ToString(DATETIME_FORMAT), log));
                sw.Flush();
                sw.Close();
            }
        }

        private void DeleteOldLogs()
        {
            // 既にやったのでスキップ
            if (DateTime.Now.Date == _lastTime)
                return;
            DateTime now = DateTime.Now.Date;
            string[] files = Directory.GetFiles(FilePath, string.Format(FILENAME_FORMAT, nameof(FsrpcDiagram), "*"));
            for (int i = 0; i < files.Length; i++)
            {
                string filePath = files[i];
                Regex regex = new Regex(@"\d{8}", RegexOptions.IgnoreCase);
                Match match = regex.Match(Path.GetFileName(filePath));
                DateTime logDate = DateTime.ParseExact(match.Value, FILENAME_DATE_FORMAT, CultureInfo.InvariantCulture).Date;
                if (null != logDate && logDate < now && now.Subtract(logDate).Days >= Limit)
                    File.Delete(filePath);
            }
        }
    }
}
