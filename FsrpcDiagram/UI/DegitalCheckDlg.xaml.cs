#region
using System.Windows;
using System.Windows.Forms;
using FsrpcDiagram.DegitalCheck;
#endregion

namespace FsrpcDiagram.UI
{
    /// <summary>
    /// DegitalCheckDlg.xaml の相互作用ロジック
    /// </summary>
    public partial class DegitalCheckDlg : Window
    {
        private string _RvtPath;
        private string _FolderPath;
        CompareParameter _ComparisonParameter;

        public DegitalCheckDlg(CompareParameter comparisonParameter)
        {
            InitializeComponent();
            _ComparisonParameter = comparisonParameter;
        }
        
        /// <summary>
        /// OK
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void BtnOK_Click(object sender, RoutedEventArgs e)
        {
            if (txtBoxPathName.Text == null || txtBoxPathName.Text == "")
            {
                return;
            }

            if (_ComparisonParameter.CheckPath(_RvtPath, _FolderPath))
            {
                this.DialogResult = true;
                Close();
            }
            else
            {
                this.DialogResult = false;
                Close();
            }
        }
        
        /// <summary>
        /// キャンセル
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
        
        /// <summary>
        /// rvtファイルの選択
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void BtnSelectRVT_Click(object sender, RoutedEventArgs e)
        {
            using (OpenFileDialog openFileDialog = new OpenFileDialog())
            {
                openFileDialog.Title = "ファイルの選択";
                openFileDialog.Filter = "|*.rvt";

                if (openFileDialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                {
                    _RvtPath = openFileDialog.FileName;
                    txtBoxPathName.Text = _RvtPath;
                }
            }
        }
        
        /// <summary>
        /// フォルダの選択
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void BtnSelectFolder_Click(object sender, RoutedEventArgs e)
        {
            using (SaveFileDialog saveFileDialog = new SaveFileDialog())
            {
                saveFileDialog.Filter = "|*.xlsx";
                if (saveFileDialog.ShowDialog() == System.Windows.Forms.DialogResult.OK) {
                    _FolderPath = saveFileDialog.FileName;
                    txtBoxPathFolder.Text = _FolderPath;
                }
            }
        }
    }
}
