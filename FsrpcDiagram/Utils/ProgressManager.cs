using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static FsrpcProgress.ProgressConst;

namespace FsrpcDiagram.Utils
{
    class ProgressManager
    {
        OPERATIONTYPE _type;
        string _folder;
        bool _bCanceled = false;
        public bool Canceled { get { return _bCanceled; } }

        int _currentProcessId;

        //int _mainNo = 0;
        //int _subNo = 0;

        public ProgressManager(OPERATIONTYPE type)
        {
            _type = type;
        }

        public bool Execute()
        {
            // テンポラリフォルダ作成
            MakeTemporaryFolder();

            // コマンドライン作成
            string cmd = ((int)_type).ToString() + " " + _folder;

            // exe起動
            Process p = Process.Start(FileManager.GetProgressExePath(), cmd);
            _currentProcessId = p.Id;

            return true;
        }

        public bool UpdateCurrentNumber(int mainNo = -1, int subSize = -1, int subNo = -1)
        {
            if (IsCancelled())
            {
                _bCanceled = true;
                // プロセス終了
                CloseProcess();

                Utilities.ShowCancelMessage();
                return false;
            }

            //　プロセスの更新無し
            if (mainNo == -1 && subSize == -1 && subNo == -1)
                return true;

            string fileName = string.Format("{0}_{1}_{2}", mainNo, subSize, subNo);
            FileStream file = File.Create(Path.Combine(_folder, fileName));
            file.Close();

            // {No}_{No}_{No}ファイルをすべて削除
            string[] files = Directory.GetFiles(_folder, "*_*_*");
            if (files.Length > 0)
            {
                List<string> prevFileNames = files.ToList().FindAll(x => x != Path.Combine(_folder, fileName));

                foreach (string prevFileName in prevFileNames)
                    File.Delete(prevFileName);
            }

            return true;
        }

        /// <summary>
        /// プロセス終わってなかったら終了
        /// </summary>
        public void CloseProcess()
        {
            // もう終了している？
            try
            {
                Process processDlg = Process.GetProcessById(_currentProcessId);
            }
            catch (Exception)
            {
                if (Directory.Exists(_folder))
                {
                    Directory.Delete(_folder);
                }
                return;
            }


            // フォルダが既に削除済み
            if (!Directory.Exists(_folder))
                return;

            // ENDファイル作成
            string endFile = Path.Combine(_folder, ENDFILE_NAME);
            FileStream file = File.Create(endFile);
            file.Close();
        }

        /// <summary>
        /// キャンセルされているか確認
        /// </summary>
        /// <returns></returns>
        bool IsCancelled()
        {
            string cancelFile = Path.Combine(_folder, CANCELFILE_NAME);
            return (File.Exists(cancelFile));
        }

        /// <summary>
        /// テンポラリフォルダ作成
        /// </summary>
        void MakeTemporaryFolder()
        {
            // フォルダ名決定
            string settingFolder = FileManager.GetSettingFolderPath();

            int no = 1;
            while (true)
            {
                string folder = Path.Combine(settingFolder, string.Format("temp{0}", no));

                // フォルダ名が使用されていないか
                if (!Directory.Exists(folder))
                {
                    // フォルダ作成
                    Directory.CreateDirectory(folder);
                    _folder = folder;
                    break;
                }
                no++;
            }

        }



    }
}
