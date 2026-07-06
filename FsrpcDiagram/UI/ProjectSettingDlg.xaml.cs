using Autodesk.Revit.DB;
using FsrpcDiagram.Models;
using FsrpcDiagram.ProjectSetting.MarkExcelOperator;
using FsrpcDiagram.UI.ViewModel;
using FsrpcDiagram.Utils;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Forms;
using System.Windows.Interop;
using System.Xml.Linq;
using static System.Net.Mime.MediaTypeNames;


//using TEXTBOX = System.Windows.Controls.TextBox;
using WINDLG = Microsoft.WindowsAPICodePack.Dialogs;

namespace FsrpcDiagram.UI
{
    /// <summary>
    /// ProjectSettingDlg.xaml の相互作用ロジック
    /// </summary>
    public partial class ProjectSettingDlg : Window
    {
        Document _doc;
        OperationFlagModel _op;

        public ObservableCollection<ValidationError> ValidationErrors
        {
            get; private set;
        }

        public ProjectSettingDlg(ProjectSettingModel data, Document doc, OperationFlagModel op)
        {
            InitializeComponent();

            ValidationErrors = new ObservableCollection<ValidationError>();

            this.DataContext = data;

            _doc = doc;

            _op = op;

            // 250905
            LoadSettings();
        }

        /// <summary>
        /// Excel読み込み
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void BtnExcel_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dlg = new OpenFileDialog() {
                Filter = Properties.Resources.LABEL_SELECTEXCEL_MARK_FILTER,
            };
            if (dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK) {
                MarkExcelBookOperator bookOperator = new MarkExcelBookOperator();
                if (bookOperator.Open(dlg.FileName, GetWindowHandler())) {
                    ProjectSettingModel projectSetting = this.DataContext as ProjectSettingModel;
                    List<MarkSettingModel> loadList = bookOperator.LoadMarkSettingList(projectSetting.CommonSetting, out List<string> errMarkList);
                    bookOperator.Close(false);

                    if (loadList.Count == 0) {
                        Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_MARKSETTING_EXCEL_NODATA, GetWindowHandler());
                        return;
                    }

                    // データをマージ
                    List<MarkSettingModel> dataList = projectSetting.MarkSettingList;
                    bool bFound = false;
                    foreach (MarkSettingModel load in loadList) {
                        int index = dataList.FindIndex(x => x.Mark == load.Mark);
                        if (index >= 0) {
                            bFound = true;
                            dataList[index].CopyData(load);
                        }
                    }
                    if (!bFound) {
                        Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_MARKSETTING_EXCEL_NODATA, GetWindowHandler());
                        return;
                    }

                    projectSetting.MarkSettingList = dataList;

                    if (errMarkList.Count > 0) {
                        // エラーがあった符号もしくは行番号を表示
                        string errMsg = Properties.Resources.ERRMSG_PROJECTSETTING_EXCEL_MSG;

                        for (int i = 0; i < errMarkList.Count && i < 10; i++) {
                            errMsg += "\r\n" + errMarkList[i];
                        }
                        if (errMarkList.Count > 10)
                            errMsg += string.Format(Properties.Resources.ERRMSG_MORETHAN_10, errMarkList.Count - 10);

                        Utilities.ShowErrorMessage(errMsg, GetWindowHandler());
                    }
                }
            }
        }

        /// <summary>
        /// OK押下イベント
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void BtnOk_Click(object sender, RoutedEventArgs e)
        {
            if (_op.MainRebar) {
                if (Utilities.ShowConfirmMessage(Properties.Resources.WARNMSG_OPERATION_PROJECTSETTING_MAINREBAR_TRUE, GetWindowHandler()) != WINDLG.TaskDialogResult.Ok)
                    return;
            }

            this.DialogResult = true;

            Close();
        }

        /// <summary>
        /// キャンセル押下イベント
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {

            Close();
        }

        /// <summary>
        /// 画面表示イベント
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            btnOk.IsEnabled = !HasError();
        }

        /// <summary>
        /// 入力値にエラーがあるか
        /// </summary>
        /// <returns></returns>
        bool HasError()
        {
            return ValidationErrors.Count > 0;
        }

        /// <summary>
        /// フカシ値がエラーか否か
        /// </summary>
        /// <returns></returns>
        bool IsFukashiSizeError()
        {
            return ValidationErrors.Where(x => (x.BindingInError as BindingExpression).Target == textFukashi).Count() > 0;
        }

        private void Window_Error(object sender, ValidationErrorEventArgs e)
        {
            if (ValidationErrors == null)
                ValidationErrors = new ObservableCollection<ValidationError>();

            if (e.Action == ValidationErrorEventAction.Added) {
                ValidationErrors.Add(e.Error);
            }
            else {
                ValidationErrors.Remove(e.Error);
            }

            btnOk.IsEnabled = !HasError();

            // フカシ適用ボタンはフカシ値がエラーだったら非活性
            btnApplyFukashi.IsEnabled = !IsFukashiSizeError();
        }

        /// <summary>
        /// フカシ値適用ボタン押下
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void BtnApplyFukashi_Click(object sender, RoutedEventArgs e)
        {
            App.thisApp.IsSettingFukashi = true;
            SetFukashi();
            App.thisApp.IsSettingFukashi = false;
        }

        /// <summary>
        /// フカシ値設定
        /// </summary>
        void SetFukashi()
        {
            // 対象の構造柱に、一括更新
            List<FamilyInstance> columns = Utilities.GetConvertTargetColumnList(_doc);
            double fukashiSize = UnitUtils.ConvertToInternalUnits((this.DataContext as ProjectSettingModel).CommonSetting.FukashiSize, UnitTypeId.Millimeters);

            using (TransactionGroup tg = new TransactionGroup(_doc, Properties.Resources.TRANS_SET_FUKASHI)) {
                tg.Start();

                try {
                    using (Transaction t = new Transaction(_doc, Properties.Resources.TRANS_SET_FUKASHI)) {
                        t.Start();

                        foreach (FamilyInstance column in columns) {
                            foreach (string paramName in Const.COLUMN_PARAM_FUKASHI) {
                                column.LookupParameter(Utilities.GetMappingTableValue(paramName)).Set(fukashiSize);
                            }
                        }
                        t.Commit();
                    }
                }
                catch (Exception exception) {
                    Utilities.ShowExceptionMessage(exception.Message, GetWindowHandler());
                    tg.RollBack();
                    return;
                }

                tg.Assimilate();

                Utilities.ShowMessage(
                    Properties.Resources.MSG_TITLE_INFO,
                    Properties.Resources.MSG_SETFUKSHI_FINISH,
                    WINDLG.TaskDialogStandardButtons.Ok,
                    WINDLG.TaskDialogStandardIcon.Information,
                    GetWindowHandler());
            }

        }


        public IntPtr GetWindowHandler()
        {
            return new WindowInteropHelper(this).Handle;
        }

        private void OkButton_Click(object sender, RoutedEventArgs e)
        {
            XElement settings = new XElement("Settings");

            foreach (StackPanel row in ConditionPanel.Children) {
                var checkBox = row.Children.OfType<System.Windows.Controls.CheckBox>().First();
                var textBoxes = row.Children.OfType<System.Windows.Controls.TextBox>().ToList();

                var dx = textBoxes[0].Text;
                var dy = textBoxes[1].Text;
                var xRebar = textBoxes[2].Text;
                var yRebar = textBoxes[3].Text;

                var condition = new XElement("Condition",
                    new XAttribute("IsChecked", checkBox.IsChecked ?? false),
                    new XAttribute("Dx", dx),
                    new XAttribute("Dy", dy),
                    new XAttribute("XRebar", xRebar),
                    new XAttribute("YRebar", yRebar));

                settings.Add(condition);
            }
            string filePath = Path.Combine(FileManager.GetSettingFolderPath(), Const.SETTINGCOLUMNFILE_NAME);
            settings.Save(filePath);
        }

        private void AddConditionRow(bool isChecked = false, string dx = "", string dy = "", string xRebar = "", string yRebar = "")
        {
            // TextBox作成
            System.Windows.Controls.TextBox dxBox = new System.Windows.Controls.TextBox { Width = 50, Margin = new Thickness(5, 0, 0, 0), Text = dx };
            System.Windows.Controls.TextBox dyBox = new System.Windows.Controls.TextBox { Width = 50, Margin = new Thickness(5, 0, 0, 0), Text = dy };
            System.Windows.Controls.TextBox xBox = new System.Windows.Controls.TextBox { Width = 50, Margin = new Thickness(5, 0, 0, 0), Text = xRebar };
            System.Windows.Controls.TextBox yBox = new System.Windows.Controls.TextBox { Width = 50, Margin = new Thickness(5, 0, 0, 0), Text = yRebar };

            // 半角数字のみ入力可能にする
            dxBox.PreviewTextInput += TextBox_NumberOnly_PreviewTextInput;
            dxBox.PreviewKeyDown += TextBox_PreviewKeyDown;

            dyBox.PreviewTextInput += TextBox_NumberOnly_PreviewTextInput;
            xBox.PreviewTextInput += TextBox_NumberOnly_PreviewTextInput;
            yBox.PreviewTextInput += TextBox_NumberOnly_PreviewTextInput;

            // CheckBox作成
            System.Windows.Controls.CheckBox checkBox = new System.Windows.Controls.CheckBox { Width = 60, IsChecked = isChecked };

            ConditionRowData rowData = new ConditionRowData {
                CheckBox = checkBox,
                DxBox = dxBox,
                DyBox = dyBox,
                XRebarBox = xBox,
                YRebarBox = yBox
            };
            checkBox.Tag = rowData;

            StackPanel panel = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, Margin = new Thickness(0, 5, 0, 0) };
            panel.Children.Add(checkBox);
            panel.Children.Add(new System.Windows.Controls.Label { Content = "Dx:" });
            panel.Children.Add(dxBox);
            panel.Children.Add(new System.Windows.Controls.Label { Content = "×" });
            panel.Children.Add(new System.Windows.Controls.Label { Content = "Dy:" });
            panel.Children.Add(dyBox);
            panel.Children.Add(new System.Windows.Controls.Label { Content = "X方向:" });
            panel.Children.Add(xBox);
            panel.Children.Add(new System.Windows.Controls.Label { Content = "Y方向:" });
            panel.Children.Add(yBox);

            // 最後のチェックボックスがONになったとき、その行に入力がある場合のみ新規行を追加
            checkBox.Checked += (object sender, RoutedEventArgs e) => {
                bool isLastRow = panel == ConditionPanel.Children[ConditionPanel.Children.Count - 1];

                if (isLastRow) {
                    bool hasInput = !string.IsNullOrWhiteSpace(dxBox.Text) ||
                                    !string.IsNullOrWhiteSpace(dyBox.Text) ||
                                    !string.IsNullOrWhiteSpace(xBox.Text) ||
                                    !string.IsNullOrWhiteSpace(yBox.Text);

                    if (hasInput) {
                        AddConditionRow();
                    }
                }
            };

            // チェックオフで行削除判定
            checkBox.Unchecked += (object sender, RoutedEventArgs e) => {
                bool allEmpty = string.IsNullOrWhiteSpace(dxBox.Text) &&
                        string.IsNullOrWhiteSpace(dyBox.Text) &&
                        string.IsNullOrWhiteSpace(xBox.Text) &&
                        string.IsNullOrWhiteSpace(yBox.Text);

                if (allEmpty && ConditionPanel.Children.Count > 1) {
                    ConditionPanel.Children.Remove(panel);

                }
            };

            ConditionPanel.Children.Add(panel);
        }

        private void LoadSettings()
        {
            string filePath = Path.Combine(FileManager.GetSettingFolderPath(), Const.SETTINGCOLUMNFILE_NAME);
            if (!File.Exists(filePath)) {
                AddConditionRow();
                return;
            }

            XElement root = XElement.Load(filePath);

            // 既存の行をクリア
            ConditionPanel.Children.Clear();

            foreach (XElement elem in root.Elements("Condition")) {
                bool isChecked = (bool)elem.Attribute("IsChecked");
                string dx = (string)elem.Attribute("Dx");
                string dy = (string)elem.Attribute("Dy");
                string xRebar = (string)elem.Attribute("XRebar");
                string yRebar = (string)elem.Attribute("YRebar");

                AddConditionRow(isChecked, dx, dy, xRebar, yRebar);
            }
            // 最低でも1行は出す
            AddConditionRow();

        }

        private void TextBox_NumberOnly_PreviewTextInput(object sender, System.Windows.Input.TextCompositionEventArgs e)
        {
            System.Windows.Controls.TextBox textBox = sender as System.Windows.Controls.TextBox;

            if (!Regex.IsMatch(e.Text, "^[0-9]+$")) // 半角数字以外
            {
                e.Handled = true;          // 入力を無効にする
                textBox.Text = "";         // テキストを空にする
                textBox.CaretIndex = 0;    // キャレットを先頭に戻す
            }
        }

        // バックスペースや Delete は許可したい場合
        private void TextBox_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key == System.Windows.Input.Key.Back || e.Key == System.Windows.Input.Key.Delete) {
                e.Handled = false; // 入力を許可
            }
        }
    }

    // 入力行をまとめるクラス
    public class ConditionRowData
    {
        public System.Windows.Controls.CheckBox CheckBox
        {
            get; set;
        }
        public System.Windows.Controls.TextBox DxBox
        {
            get; set;
        }
        public System.Windows.Controls.TextBox DyBox
        {
            get; set;
        }
        public System.Windows.Controls.TextBox XRebarBox
        {
            get; set;
        }
        public System.Windows.Controls.TextBox YRebarBox
        {
            get; set;
        }
    }
}
