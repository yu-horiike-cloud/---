using Autodesk.Revit.DB;
using FsrpcDiagram.UI.ViewModel;
using FsrpcDiagram.Utils;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace FsrpcDiagram.UI
{
    /// <summary>
    /// SettingDlg.xaml の相互作用ロジック
    /// </summary>
    public partial class SettingDlg : Window
    {
        bool bUpdate = true;

        public ObservableCollection<ValidationError> ValidationErrors { get; private set; }

        public SettingDlg(Document doc, SettingModel setting)
        {
            InitializeComponent();

            ValidationErrors = new ObservableCollection<ValidationError>();

            // コンボボックスリスト作成
            List<string> columnTagList = Utils.Utilities.GetColumnTagNameList(doc);
            List<string> framingTagList = Utils.Utilities.GetFramingTagNameList(doc);
            List<string> dimensionList = Utils.Utilities.GetLinearDimensionNameList(doc);
            List<string> printSettingList = Utils.Utilities.GetPrintSettingNameList(doc);

            // 柱符号タグ
            comboColumnTag.ItemsSource = columnTagList;

            // 構造フレーム符号タグ
            comboFramingTag.ItemsSource = framingTagList;

            comboKeyDimension.ItemsSource = dimensionList;
            comboEleDimension.ItemsSource = dimensionList;
            comboRebarDimension.ItemsSource = dimensionList;

            comboPrintSetting.ItemsSource = printSettingList;

            this.DataContext = setting;

            TestTemplate();
        }

        /// <summary>
        /// 削除してください
        /// </summary>
        void TestTemplate()
        {
            SettingModel vm = this.DataContext as SettingModel;

            vm.HistoryTemplateList = new List<HistoryTemplateViewModel>()
            {
                new HistoryTemplateViewModel(){Template = "主筋径を変更"},
                new HistoryTemplateViewModel(){Template = "帯筋径を変更"},
                new HistoryTemplateViewModel(){Template = "コーナーガードを変更"}
            };
        }

        private void BtnOk_Click(object sender, RoutedEventArgs e)
        {
            // エラーがなかったらXML保存
            this.DialogResult = true;

            Close();
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            // 保存せず閉じる
            Close();
        }

        private void Combo_DropDownClosed(object sender, System.EventArgs e)
        {
            if (bUpdate)
                return;

            btnOk.IsEnabled = HasError() == false;
        }

        private void Text_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            if (bUpdate)
                return;

            btnOk.IsEnabled = HasError() == false;
        }

        bool HasError()
        {
            if (comboKeyDimension.SelectedIndex == -1)
                return true;
            if (comboEleDimension.SelectedIndex == -1)
                return true;
            if (comboRebarDimension.SelectedIndex == -1)
                return true;
            if (comboColumnTag.SelectedIndex == -1)
                return true;
            if (comboFramingTag.SelectedIndex == -1)
                return true;

            return ValidationErrors.Count > 0;
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            bUpdate = false;
            btnOk.IsEnabled = HasError() == false;
        }

        private void Window_Error(object sender, ValidationErrorEventArgs e)
        {
            if (ValidationErrors == null)
                ValidationErrors = new ObservableCollection<ValidationError>();

            if (e.Action == ValidationErrorEventAction.Added)
            {
                ValidationErrors.Add(e.Error);
            }
            else
            {
                ValidationErrors.Remove(e.Error);
            }

            btnOk.IsEnabled = HasError() == false;
        }

        private void btnParamMapping_Click(object sender, RoutedEventArgs e)
        {
            string path = Path.Combine(FileManager.GetSettingFolderPath(), Const.FILES_TO_COPY.ElementAt(21));
            if (File.Exists(path) == false)
                Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_PARAMETERMAPPING_MAPPINGFILENOTEXIST);
            try
            {
                /*
                Microsoft.Office.Interop.Excel.Application excel = new Microsoft.Office.Interop.Excel.Application();
                Microsoft.Office.Interop.Excel.Workbook wb = excel.Workbooks.Open(path);
                Microsoft.Office.Interop.Excel.Worksheet ws = wb.Worksheets[1];
                ws.Activate();
                //*/
                ProcessStartInfo startInfo = new ProcessStartInfo();
                startInfo.FileName = "EXCEL.EXE";
                startInfo.Arguments = path;
                Process.Start(startInfo);
            }
            catch (Exception ex)
            {
                Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_PARAMETERMAPPING_MAPPINGFILEUNABLETOOPEN);
            }
            /*using (var watcher = new FileSystemWatcher(path))
            {
                watcher.NotifyFilter = NotifyFilters.LastWrite;
                watcher.Changed += OnChanged;
            }
            //*/
        }

        /*
        private static void OnChanged(object sender, FileSystemEventArgs e)
        {
            if (e.ChangeType != WatcherChangeTypes.Changed)
                return;
            Console.WriteLine($"Changed: {e.FullPath}");
            Utilities.UpdateMappingTable();
        }
        //*/
    }
}
