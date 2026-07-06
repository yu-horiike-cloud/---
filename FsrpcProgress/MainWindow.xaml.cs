using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Threading;
using static FsrpcProgress.ProgressConst;

namespace FsrpcProgress
{
    /// <summary>
    /// MainWindow.xaml の相互作用ロジック
    /// </summary>
    public partial class MainWindow : Window
    {
        string[] MAINSTATUS_FMT =
        {
            Properties.Resources.STATUS_KEYPLAN_MAIN,				// 柱キープラン作成
			Properties.Resources.STATUS_MODELCONVERT_MAIN,			// モデル変換
			Properties.Resources.STATUS_FRAMINGELEVATION_MAIN,		// 軸組図作成
            Properties.Resources.STATUS_COLUMNREBAR_MAIN,			// 主筋計画図
			Properties.Resources.STATUS_PCCOLUMNPLANCREATE_MAIN,	// 部材図作成
			Properties.Resources.STATUS_PCCOLUMNPLANUPDATE_MAIN,	// 部材図更新
			Properties.Resources.STATUS_JOINCHECK_MAIN,				// 柱脚高さ確認
			Properties.Resources.STATUS_WINDPROOF_MAIN,				// 耐風梁INS配置
			Properties.Resources.STATUS_PREPAREINADVANCE_MAIN,		// 事前準備
            Properties.Resources.STATUS_ESTIMATIONMEMOEXPORT_MAIN,  // 部材図情報出力
            Properties.Resources.STATUS_DEGITALCHECK_MAIN,          // デジタルチェック
		};

        List<string>[] SUBSTATUS_FMT =
        {
			// キープラン
			new List<string>()
            {
                Properties.Resources.STATUS_KEYPLAN_SUB_DESIGNMODEL,
                Properties.Resources.STATUS_KEYPLAN_SUB_SETTING,
                Properties.Resources.STATUS_KEYPLAN_SUB_VIEW,
                Properties.Resources.STATUS_KEYPLAN_SUB_SHEET,
                Properties.Resources.STATUS_KEYPLAN_SUB_DIMENSION
            },

			// モデル変換
			new List<string>()
            {
                Properties.Resources.STATUS_MODELCONVERT_SUB_BEAMTOPLEVEL,
                Properties.Resources.STATUS_MODELCONVERT_SUB_PLACEDIAPHRAGM,
            },

			// 軸組図
			new List<string>()
            {
                Properties.Resources.STATUS_FRAMINGELEVATION_SUB_SETTING,
                Properties.Resources.STATUS_FRAMINGELEVATION_SUB_VIEW,
                Properties.Resources.STATUS_FRAMINGELEVATION_SUB_SHEET,
                Properties.Resources.STATUS_FRAMINGELEVATION_SUB_COLUMNDIMENSION,
            },

			// 主筋計画図
            new List<string>()
            {
                Properties.Resources.STATUS_COLUMNREBAR_SUB_SETTING,
                Properties.Resources.STATUS_COLUMNREBAR_SUB_GROUPING,
                Properties.Resources.STATUS_COLUMNREBAR_SUB_SHEET,
            },

			// 部材図作成
			new List<string>()
            {
                Properties.Resources.STATUS_PCCOLUMNPLANCREATE_SUB_TEMPLATE,
                Properties.Resources.STATUS_PCCOLUMNPLANCREATE_SUB_CREATE,
            },

			// 部材図更新
			new List<string>()
            {
                Properties.Resources.STATUS_PCCOLUMNPLANUPDATE_SUB_REGROUPING,
                Properties.Resources.STATUS_PCCOLUMNPLANUPDATE_SUB_UPDATE,
            },

			// 柱脚高さ確認
			new List<string>()
            {
                Properties.Resources.STATUS_JOINCHECK_SUB_GETTARGETELEMENT,
                Properties.Resources.STATUS_JOINCHECK_SUB_CHECK,
            },

			// 耐風梁のインサートを自動配置
			new List<string>()
            {
                Properties.Resources.STATUS_WINDPROOF_SUB_DELETE,
                Properties.Resources.STATUS_WINDPROOF_SUB_CHECK,
                Properties.Resources.STATUS_WINDPROOF_SUB_CREATE,
                Properties.Resources.STATUS_WINDPROOF_SUB_STORAGE,
            },

			// 事前準備
			new List<string>()
            {
                Properties.Resources.STATUS_PREPAREINADVANCE_SUB_UPDATEVAL,
            },

            // 部材図情報出力
            new List<string>()
            {
                Properties.Resources.STATUS_ESTIMATIONMEMOEXPORT_SUB_GETEXPORTDATA,
                Properties.Resources.STATUS_ESTIMATIONMEMOEXPORT_SUB_EXPORTESTIMATIONMEMO,
            },

			// デジタルチェック
			new List<string>()
            {
                Properties.Resources.STATUS_DEGITALCHECK_MAIN,
                Properties.Resources.STATUS_DEGITALCHECK_SUB_UPDATEVAL,
                Properties.Resources.STATUS_DEGITALCHECK_SUB_COMPARE,
                Properties.Resources.STATUS_DEGITALCHECK_SUB_OUTPUT,
            },
        };



        /// <summary>
        /// タイマー
        /// </summary>
        DispatcherTimer _dispatcherTimer;

        OPERATIONTYPE _type;

        string _folder;


        bool _bCancel = false;      // キャンセルボタン押下されたか否か

        int _mainSize;
        string _mainStatusFmt;
        int _mainNo;


        int _subSize;
        List<string> _subStatusFmt;
        int _subNo;



        public MainWindow()
        {
            InitializeComponent();

            //MessageBox.Show("debug");

            WindowStartupLocation = WindowStartupLocation.CenterScreen;

            _folder = App.CommandLineArgs[(int)COMMANDLINE.FOLDER];

            // 処理タイプ
            _type = (OPERATIONTYPE)int.Parse(App.CommandLineArgs[(int)COMMANDLINE.TYPE]);

            // 処理メインサイズ・ステータスフォーマット決定
            _mainSize = PROGRESS_MAIN_SIZE[(int)_type];
            _mainNo = 0;
            _subSize = PROGRESS_SUB_FIRST_SIZE[(int)_type];
            _subNo = 0;
            _mainStatusFmt = MAINSTATUS_FMT[(int)_type];
            _subStatusFmt = SUBSTATUS_FMT[(int)_type];

            // タイマーのインスタンスを生成
            _dispatcherTimer = new DispatcherTimer(DispatcherPriority.Normal);
            _dispatcherTimer.Interval = new TimeSpan(0, 0, 0, 1, 0);
            _dispatcherTimer.Tick += new EventHandler(Timer_tick);

            Update();

            // タイマー開始
            StartTimer();
        }

        /// <summary>
        /// タイマーTickイベント
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        void Timer_tick(object sender, EventArgs e)
        {
            UpdateProgress();
        }

        void StartTimer()
        {
            _dispatcherTimer.Start();
        }

        void StopTimer()
        {
            _dispatcherTimer.Stop();
        }

        void CloseProgress()
        {
            StopTimer();

            // フォルダ丸ごと削除
            Directory.Delete(_folder, true);

            this.Close();
        }

        void Update()
        {
            progress.Maximum = _mainSize;
            progress.Value = _mainNo;
            progressSub.Maximum = _subSize;
            progressSub.Value = _subNo;

            labelStatus.Content = string.Format(_mainStatusFmt, _mainNo, _mainSize);
            labelStatusSub.Content = string.Format(_subStatusFmt[_mainNo], _subNo, _subSize);
        }

        void UpdateProgress()
        {
            // 処理終了？
            if (IsEnded())
            {
                CloseProgress();
                return;
            }

            // キャンセル中？
            if (_bCancel)
                return;

            int[] currentNo = GetCurrentOperationNo();
            if (currentNo != null && currentNo.Length == 3)
            {
                _mainNo = currentNo[0];
                _subSize = currentNo[1];
                _subNo = currentNo[2];
            }
            Update();
        }


        // ファイル名称のフォーマット
        // {メイン現在番号}_{サブサイズ}_{サブ現在番号}
        private int[] GetCurrentOperationNo()
        {
            if (!Directory.Exists(_folder))
                return null;

            List<int[]> noList = new List<int[]>();
            try
            {
                string[] files = Directory.GetFiles(_folder);
                foreach (string file in files)
                {
                    string[] split = Path.GetFileNameWithoutExtension(file).Split('_');
                    if (split.Length == 3 &&
                        int.TryParse(split[0], out int mainNoTmp) &&
                        int.TryParse(split[1], out int subSizeTmp) &&
                        int.TryParse(split[2], out int subNoTmp))
                    {
                        noList.Add(new int[] { mainNoTmp, subSizeTmp, subNoTmp });
                    }
                }
                if (noList.Count == 0)
                    return null;

                noList = noList.OrderByDescending(x => x[0]).ToList();
                noList = noList.FindAll(x => x[0] == noList.First()[0]).OrderByDescending(y => y[1]).ToList();

                return noList.First();
            }
            catch (Exception)
            {
                return null;
            }

        }

        /// <summary>
        /// 処理が終了したか否か
        /// </summary>
        /// <returns></returns>
        bool IsEnded()
        {
            string endFile = Path.Combine(_folder, ENDFILE_NAME);
            return File.Exists(endFile);
        }


        /// <summary>
        /// キャンセルボタン押下
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            _bCancel = true;
            labelStatus.Content = Properties.Resources.STATUS_CANCELING;
            labelStatusSub.Content = string.Empty;
            btnCancel.IsEnabled = false;

            // キャンセルをRevitアドインに通知
            FileStream file = File.Create(Path.Combine(_folder, CANCELFILE_NAME));
            file.Close();
        }



        [DllImport("user32.dll")]
        static extern uint GetWindowLong(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll")]
        static extern int SetWindowLong(IntPtr hWnd, int nIndex, uint dwNewLong);

        private const int GWL_STYLE = -16;

        private const uint WS_SYSMENU = 0x80000;

        protected override void OnSourceInitialized(EventArgs e)
        {
            IntPtr hwnd = new System.Windows.Interop.WindowInteropHelper(this).Handle;
            SetWindowLong(hwnd, GWL_STYLE,
                GetWindowLong(hwnd, GWL_STYLE) & (0xFFFFFFFF ^ WS_SYSMENU));

            base.OnSourceInitialized(e);
        }


    }
}
