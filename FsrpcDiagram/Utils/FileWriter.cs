using System.IO;

namespace FsrpcDiagram.Utils
{
	/// <summary>
	/// テキストファイルへの書き込みクラス
	/// </summary>
	public class FileWriter
	{
		/// <summary>
		/// ファイルの絶対パス
		/// </summary>
		private string _absolutePath { get; set; }

		/// <summary>
		/// ファイル書き込み用
		/// </summary>
		private StreamWriter _writer { get; set; }

		/// <summary>
		/// コンストラクタ
		/// </summary>
		/// <param name="path"></param>
		public FileWriter(string path)
		{
			_absolutePath = path;
		}

		/// <summary>
		/// CSV一行書き出し
		/// </summary>
		/// <param name="msg">カンマ込みデータ</param>
		/// <param name="append">追加するか</param>
		public void Write(string msg, bool append = true)
		{
			try
			{
				if (_writer == null)
				{
					_writer = new StreamWriter(_absolutePath, append, System.Text.Encoding.GetEncoding("shift-jis"));
				}
				_writer.WriteLine(msg);
			}
			catch (System.Exception)
			{
				throw;
			}
		}

		/// <summary>
		/// CSV一行書き足し
		/// </summary>
		/// <param name="datas"></param>
		/// <param name="append"></param>
		public void WriteCsv(string[] datas, bool append = true, bool bBracket = false)
		{
			if (_writer == null)
			{
				_writer = new StreamWriter(_absolutePath, append, System.Text.Encoding.GetEncoding("shift-jis"));
			}

			string msg = null;
			foreach (string data in datas)
			{
				if (msg != null)
					msg += ",";
				if (bBracket)
					msg += "\"" + data + "\"";
				else
					msg += data;
			}
			Write(msg, append);
		}

        public void WriteTsv(string[] datas, bool append = true, bool bBracket = false)
        {
            if (_writer == null)
            {
                _writer = new StreamWriter(_absolutePath, append, System.Text.Encoding.GetEncoding("shift-jis"));
            }

            string msg = null;
            foreach (string data in datas)
            {
                if (msg != null)
                    msg += "\t";
                if (bBracket)
                    msg += "\"" + data + "\"";
                else
                    msg += data;
            }
            Write(msg, append);
        }

        /// <summary>
        /// 解放処理
        /// </summary>
        public void Dispose()
		{
			if (_writer != null)
			{
				_writer.Dispose();
				_writer = null;
			}
		}
	}
}
