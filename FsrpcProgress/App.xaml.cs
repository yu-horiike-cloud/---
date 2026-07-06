using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using static FsrpcProgress.ProgressConst;

namespace FsrpcProgress
{
	/// <summary>
	/// App.xaml の相互作用ロジック
	/// </summary>
	public partial class App : Application
	{
		/// <summary>
		/// コマンドライン
		/// e.Args[0]：処理タイプ
		/// e.Args[1]：処理サイズ　※検討中
		/// e.Args[2]：フォルダパス 
		/// </summary>
		public static string[] CommandLineArgs { get; private set; }

		/// <summary>
		/// 起動開始処理
		/// </summary>
		/// <param name="sender"></param>
		/// <param name="e"></param>
		private void Application_Startup(object sender, StartupEventArgs e)
		{
			// コマンドライン取得
			if (e.Args.Length < (int)COMMANDLINE.NUM)
				return;
			CommandLineArgs = e.Args;
		}

		private void Application_Exit(object sender, ExitEventArgs e)
		{
			if (CommandLineArgs == null ||
				CommandLineArgs.Length < (int)COMMANDLINE.NUM)
				return;
			
			// 受け渡し用フォルダが残っていれば削除
			string folder = CommandLineArgs[(int)COMMANDLINE.FOLDER];
			if (Directory.Exists(folder))
				Directory.Delete(folder);

		}
	}
}
