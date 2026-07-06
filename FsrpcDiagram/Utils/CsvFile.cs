using System;
using System.Collections.Generic;
using System.IO;

namespace FsrpcDiagram.Utils
{
    class CsvFile
    {
        private StreamReader _reader { get; set; }
        bool bRet = true;

        /// <summary>
        /// BOOL型比較用文字列
        /// 小文字に変換して比較
        /// </summary>
        public const string BOOL_TRUE = "true";

        /// <summary>
        /// CSVファイルオープン
        /// </summary>
        /// <param name="fileName"></param>
        /// <returns></returns>
        public bool Open(string fileName, bool bErrMsg = true, bool bForce = false)
        {
            try
            {
                _reader = new StreamReader(fileName, System.Text.Encoding.GetEncoding("shift-jis"));
            }
            catch (Exception e)
            {
                bRet = false;
                if (bForce)
                {
                    return bRet;
                }

                Utilities.ShowExceptionMessage(e.Message, IntPtr.Zero);
            }

            return bRet;
        }

        /// <summary>
        /// 1レコード取得
        /// </summary>
        /// <returns></returns>
        public string[] readcsv()
        {
            string str = _reader.ReadLine();
            if (str == null)
                return null;

            return SplitCsvValues(str);
        }


        /// <summary>
        /// ダブルクォーテーションを考慮してデータ分割
        /// </summary>
        /// <param name="str"></param>
        /// <returns></returns>
        string[] SplitCsvValues(string str)
        {
            List<string> values = new List<string>();

            int length = str.Length;
            int pos = 0;
            bool bQuote = false;
            string value = string.Empty;

            while (length > pos)
            {

                if (str[pos] == ',')
                {
                    if (!bQuote)
                    {
                        values.Add(value);
                        value = string.Empty;
                    }
                    else
                    {
                        // ダブルクォーテーション中
                        value = value + str[pos];
                    }
                }
                else if (str[pos] == '\"')
                {
                    if (!bQuote)
                        bQuote = true;
                    else
                    {
                        // ダブルクォーテーション中→終了
                        bQuote = false;
                        values.Add(value);
                        value = string.Empty;

                        // 次のカンマを読み飛ばす
                        pos++;
                    }
                }
                else
                    value = value += str[pos];

                pos++;
            }

            values.Add(value);

            return values.ToArray();
        }

        /// <summary>
        /// データ分割
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public string[] SplitValue(string value)
        {
            return value.Split(',');
        }


        /// <summary>
        /// ファイルクローズ
        /// </summary>
        /// <returns></returns>
        public bool Close()
        {
            _reader.Close();

            return true;
        }
    }
}
