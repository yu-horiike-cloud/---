using FsrpcDiagram.UI.ViewModel;
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Interop;

namespace FsrpcDiagram.UI
{
    /// <summary>
    /// CommonHistorySentenceListDlg.xaml の相互作用ロジック
    /// </summary>
    public partial class CommonHistoryPhraseListDlg : Window
    {
        PcColumnHistoryDlg _historyDlg;
        public CommonHistoryPhraseListDlg(PcColumnHistoryDlg dlg, List<string> phrases)
        {
            _historyDlg = dlg;
            // 前回の値のクリア
            _historyDlg.SelectedCommonHistory = null;
            InitializeComponent(); 
            DataContext = new CommonHistoryPhraseViewModel()
            {
                Phrases = phrases,
            };
        }

        private void BtnOk_Click(object sender, RoutedEventArgs e)
        {
            if (lstCommonHistoryPhrases.SelectedValue == null || string.IsNullOrEmpty(lstCommonHistoryPhrases.SelectedValue.ToString()))
            {
                Utils.Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_COMMONHISTORYPHRASE_NOTSELECTED, GetWindowHandler());
            }
            else
            {
                _historyDlg.SelectedCommonHistory = lstCommonHistoryPhrases.SelectedValue.ToString();
                Close();
            }
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        public IntPtr GetWindowHandler()
        {
            return new WindowInteropHelper(this).Handle;
        }
    }
}
