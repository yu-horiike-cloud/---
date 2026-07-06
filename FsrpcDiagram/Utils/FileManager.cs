using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;

namespace FsrpcDiagram.Utils
{
    public static class FileManager
    {
        /// <summary>
        /// 設定ファイル格納フォルダパス
        /// </summary>
        /// <returns></returns>
        public static string GetSettingFolderPath()
        {
            string path = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData) + @"\Autodesk\Revit\Addins\2021\" + Const.SETTING_FOLDER_NAME;

            // フォルダがなかったら作成
            if (Directory.Exists(path) == false)
                Directory.CreateDirectory(path);

            return path;
        }

        /// <summary>
        /// インストールフォルダ下のファイル保存フォルダパス
        /// </summary>
        /// <returns></returns>
        public static string GetInstallFolderPath()
        {
            return Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
        }

        /// <summary>
        /// ファミリファイル絶対パス取得
        /// </summary>
        /// <param name="fileName"></param>
        /// <returns></returns>
        public static string GetFamilyFilePath(string familyName)
        {
            return Path.Combine(GetSettingFolderPath(), familyName + Properties.Resources.STR_FAMILY_EXTENSION);
        }

        public static string GetViewTemplateFilePath()
        {
            return Path.Combine(GetSettingFolderPath(), Const.VIEWTEMPLATE_FILENAME);
        }

        public static string GetProgressExePath()
        {
            return Path.Combine(GetInstallFolderPath(), Const.PROGRESS_EXE_FILENAME);
        }

        /// <summary>
        /// ツールのPC柱部材図テンプレートファイルパス取得
        /// </summary>
        /// <returns></returns>
        public static string GetPcColumnPlanTemplate()
        {
            return Path.Combine(GetSettingFolderPath(), Const.PCCOLUMNPLAN_TEMP_FILENAME);
        }

        /// <summary>
        /// プロジェクト単位のPC柱部材図テンプレートファイルパス取得
        /// </summary>
        /// <param name="docPath"></param>
        /// <returns></returns>
        public static string GetPcColumnPlanTemplateForPrj(string docPath)
        {
            return Path.Combine(Path.GetDirectoryName(docPath), Path.GetFileNameWithoutExtension(docPath), Const.PCCOLUMNPLAN_TEMP_FILENAME);
        }

        /// <summary>
        /// プロジェクト単位のPC柱部材図ファイルが格納されているフォルダ取得
        /// </summary>
        /// <param name="docPath"></param>
        /// <returns></returns>
        public static string GetPcColumnPlanFolder(string docPath)
        {
            if (Path.GetFileNameWithoutExtension(docPath).EndsWith("_アタッチ解除"))
                docPath = docPath.Replace("_アタッチ解除", string.Empty);
            return Path.Combine(Path.GetDirectoryName(docPath), Path.GetFileNameWithoutExtension(docPath), Const.PCCOLUMNPLAN_FOLDERNAME);
        }

        public static string GetPcColumnPlanTempFolder(string docPath)
        {
            string original = GetPcColumnPlanFolder(docPath);
            int no = 1;
            string temp = original + "temp" + no.ToString();
            while (Directory.Exists(temp))
            {
                no++;
                temp = original + "temp" + no.ToString();
            }
            return temp;
        }

        /// <summary>
        /// 基準レベル単位のPC柱部材図テンプレートファイルパス取得
        /// </summary>
        /// <param name="docPath"></param>
        /// <param name="levelName"></param>
        /// <returns></returns>
        public static string GetPcColumnPlanTemplateForLevel(string docPath, string levelName)
        {
            return Path.Combine(GetPcColumnPlanFolder(docPath), string.Format(Const.PCCOLUMNPLAN_LEVELTEMP_FILENAME_FMT, levelName));
        }

        public static bool DeleteAllBackupRvts(string originalPath)
        {
            try
            {
                // 該当フォルダに存在するバックアップファイル
                List<string> files = Directory.GetFiles(Path.GetDirectoryName(originalPath)).ToList();
                string pattern = Path.GetFileNameWithoutExtension(originalPath) + Const.RVT_BACKUP_REGEX;
                List<string> filesToDelete = files.FindAll(x => Regex.Match(Path.GetFileName(x), pattern).Success).ToList();

                foreach (string fileToDelete in filesToDelete)
                {
                    File.Delete(fileToDelete);
                }
            }
            catch (Exception)
            {
                return false;
            }
            return true;
        }

        public static bool DeleteAllBackupRvtsInFolder(string folderPath)
        {
            try
            {
                // 該当フォルダに存在するバックアップファイル
                List<string> files = Directory.GetFiles(Path.GetDirectoryName(folderPath), "*.????.rvt", SearchOption.AllDirectories).ToList();
                List<string> filesToDelete = files.FindAll(x => Regex.Match(Path.GetFileName(x), Const.RVT_BACKUP_REGEX).Success).ToList();
                foreach (string fileToDelete in filesToDelete)
                {
                    File.Delete(fileToDelete);
                }
            }
            catch (Exception)
            {
                return false;
            }
            return true;
        }

        public static List<string> GetCommonHistoryPhrases(string path)
        {
            List<string> list = File.ReadAllLines(path).ToList();
            return list;
        }
    }
}
