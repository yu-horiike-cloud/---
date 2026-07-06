using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Autodesk.Windows;

using FsrpcDiagram.ManagePcColumnPlan.EventHandler;
using FsrpcDiagram.UI.ViewModel;
using FsrpcDiagram.Utils;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace FsrpcDiagram.UI
{
    /// <summary>
    /// ManagePcColumnPlan.xaml の相互作用ロジック
    /// </summary>
    public partial class ManagePcColumnPlanPane : Page, IDockablePaneProvider
    {
        /// <summary>
        /// 先付部品登録外部イベント
        /// </summary>
        ExternalEvent _setAttachedPartsExEvent;
        SetAttachedPartsEventHandler _setAttachedPartsEventHandler;

        /// <summary>
        /// 先付部品編集外部イベント
        /// </summary>
        ExternalEvent _editAttachedPartsExEvent;
        EditAttachedPartsEventHandler _editAttachedPartsEventHandler;

        /// <summary>
        /// 部材図作成・更新外部イベント
        /// </summary>
        ExternalEvent _updatePcColumnPlanExEvent;
        UpdatePcColumnPlanEventHandler _updatePcColumnPlanEventHandler;

        /// <summary>
        /// シート表示外部イベント
        /// </summary>
        ExternalEvent _showPcColumnPlanExEvent;
        ShowPcColumnPlanEventHandler _showPcColumnPlanEventHandler;

        /// <summary>
        /// シート印刷外部イベント
        /// </summary>
        ExternalEvent _printPcColumnPlanExEvent;
        PrintPcColumnPlanEventHandler _printPcColumnPlanEventHandler;

        /// <summary>
        /// 選択されている柱外部イベント
        /// </summary>
        ExternalEvent _selectPcColumnPlanExEvent;
        SelectPcColumnPlanEventHandler _selectPcColumnPlanEventHandler;

        /// <summary>
        /// 耐風梁のインサートを自動配置外部イベント
        /// </summary>
        ExternalEvent _setWindproofAttachedPartsExEvent;
        SetWindproofAttachedPartsEventHandler _setWindproofAttachedPartsExEventHandler;

        /// <summary>
        /// 部材図履歴管理の外部イベント
        /// </summary>
        ExternalEvent _showHistoryListExEvent;
        ShowHistoryListEventHandler _showHistoryListEventHandler;

        /// <summary>
        /// アクティブドキュメントパス
        /// </summary>
        static string _activeDocPath;

        /// <summary>
        /// 現在開いているドキュメントのデータ
        /// </summary>
        static Dictionary<string, ManagePcColumnPlanViewModel> _vmData;
        public Dictionary<string, ManagePcColumnPlanViewModel> VmData { get { return _vmData; } }

        static ManagePcColumnPlanViewModel _emptyData;

        public static string PANE_GUID = "3CA50B52-420C-4032-9AD7-E505D3CCBCAA";

        public ManagePcColumnPlanPane()
        {
            InitializeComponent();

            // 外部イベント登録
            // 先付部品登録外部イベント
            _setAttachedPartsEventHandler = new SetAttachedPartsEventHandler();
            _setAttachedPartsExEvent = ExternalEvent.Create(_setAttachedPartsEventHandler);

            // 先付部品編集外部イベント
            _editAttachedPartsEventHandler = new EditAttachedPartsEventHandler();
            _editAttachedPartsExEvent = ExternalEvent.Create(_editAttachedPartsEventHandler);

            // 部材図作成・更新外部イベント
            _updatePcColumnPlanEventHandler = new UpdatePcColumnPlanEventHandler();
            _updatePcColumnPlanExEvent = ExternalEvent.Create(_updatePcColumnPlanEventHandler);

            // シート表示外部イベント
            _showPcColumnPlanEventHandler = new ShowPcColumnPlanEventHandler();
            _showPcColumnPlanExEvent = ExternalEvent.Create(_showPcColumnPlanEventHandler);

            // シート印刷外部イベント
            _printPcColumnPlanEventHandler = new PrintPcColumnPlanEventHandler();
            _printPcColumnPlanExEvent = ExternalEvent.Create(_printPcColumnPlanEventHandler);

            // 耐風梁のインサートを自動配置外部イベント
            _setWindproofAttachedPartsExEventHandler = new SetWindproofAttachedPartsEventHandler();
            _setWindproofAttachedPartsExEvent = ExternalEvent.Create(_setWindproofAttachedPartsExEventHandler);

            // 選択されている柱外部イベント
            _selectPcColumnPlanEventHandler = new SelectPcColumnPlanEventHandler();
            _selectPcColumnPlanExEvent = ExternalEvent.Create(_selectPcColumnPlanEventHandler);

            // 部材図履歴管理の外部イベント
            _showHistoryListEventHandler = new ShowHistoryListEventHandler();
            _showHistoryListExEvent = ExternalEvent.Create(_showHistoryListEventHandler);

            _vmData = new Dictionary<string, ManagePcColumnPlanViewModel>();

            _emptyData = DataContext as ManagePcColumnPlanViewModel;

            this.dg_GroupColumnList.Tag = 0;
        }


        public void SetupDockablePane(DockablePaneProviderData data)
        {
            data.FrameworkElement = this as FrameworkElement;
            data.InitialState = new DockablePaneState();
            data.InitialState.DockPosition = DockPosition.Tabbed;
            data.InitialState.TabBehind = DockablePanes.BuiltInDockablePanes.ProjectBrowser;
        }

        /// <summary>
        /// ドキュメント変更
        /// </summary>
        /// <param name="currentDoc"></param>
        public void SetCurrentDocument(Document currentDoc, bool bUpdate = false)
        {
            if (_activeDocPath != currentDoc.PathName)
            {
                // 表示更新
                _activeDocPath = currentDoc.PathName;
            }

            if (bUpdate || !_vmData.ContainsKey(_activeDocPath))
            {
                // データ作成
                ManagePcColumnPlanViewModel data = new ManagePcColumnPlanViewModel(currentDoc);

                if (!_vmData.ContainsKey(_activeDocPath))
                    _vmData.Add(_activeDocPath, data);
                else
                    _vmData[_activeDocPath] = data;
            }
            DataContext = _vmData[_activeDocPath];
        }

        public void SetParentDocumentIfOpened(string parentPath)
        {
            if (_activeDocPath == parentPath)
                return;

            if (_vmData.ContainsKey(parentPath))
            {
                _activeDocPath = parentPath;
                DataContext = _vmData[parentPath];
            }
        }

        /// <summary>
        /// 指定ドキュメントデータ削除
        /// </summary>
        /// <param name="docName"></param>
        public void RemoveData(string docName)
        {
            if (_vmData.ContainsKey(docName))
                _vmData.Remove(docName);

            if (_activeDocPath == docName)
            {
                _activeDocPath = string.Empty;

                DataContext = _emptyData;
            }
        }

        /// <summary>
        /// 先付部品設定ボンタンクリックイベント
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void BtnSetParts_Click(object sender, RoutedEventArgs e)
        {
            _setAttachedPartsExEvent.Raise();
        }

        /// <summary>
        /// 先付部品編集ボタンクリックイベント
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void BtnEditParts_Click(object sender, RoutedEventArgs e)
        {
            _editAttachedPartsExEvent.Raise();
        }

        /// <summary>
        /// 部材図作成・更新ボタンクリックイベント
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void BtnUpdate_Click(object sender, RoutedEventArgs e)
        {
            _updatePcColumnPlanExEvent.Raise();
        }

        /// <summary>
        /// 一括対象チェックイベント
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void AllCheck_Checked(object sender, RoutedEventArgs e)
        {
            ManagePcColumnPlanViewModel vm = DataContext as ManagePcColumnPlanViewModel;
            if (vm.PlanList == null || vm.PlanList.Count == 0)
                return;
            vm.PlanList.ForEach(x => x.IsSelected = true);
        }

        /// <summary>
        /// 一括非対象チェックイベント
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void AllCheck_Unchecked(object sender, RoutedEventArgs e)
        {
            ManagePcColumnPlanViewModel vm = DataContext as ManagePcColumnPlanViewModel;
            if (vm.PlanList == null || vm.PlanList.Count == 0)
                return;
            vm.PlanList.ForEach(x => x.IsSelected = false);
        }

        /// <summary>
        /// 表示ボタン押下イベント
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void BtnShow_Click(object sender, RoutedEventArgs e)
        {
            Button btn = sender as Button;
            PcColumnPlanViewModel item = btn.DataContext as PcColumnPlanViewModel;

            string folder = FileManager.GetPcColumnPlanFolder(_activeDocPath);
            _showPcColumnPlanEventHandler.SetFileName(folder + "\\" + item.FilePath);
            _showPcColumnPlanExEvent.Raise();
        }

        /// <summary>
        /// 位置情報更新ボタン押下
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void BtnInsertUpdate_Click(object sender, RoutedEventArgs e)
        {

        }

        /// <summary>
        /// シートを印刷押下イベント
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void BtnPrint_Click(object sender, RoutedEventArgs e)
        {
            ManagePcColumnPlanViewModel vm = DataContext as ManagePcColumnPlanViewModel;
            List<PcColumnPlanViewModel> targetList = vm.PlanList.FindAll(x => x.IsSelected);
            if (targetList.Count == 0)
            {
                return;
            }

            // 選択中ファイル設定
            List<string> files = (from PcColumnPlanViewModel item in targetList select item.FilePath).ToList();
            _printPcColumnPlanEventHandler.SetFiles(files, FileManager.GetPcColumnPlanFolder(_activeDocPath));
            _printPcColumnPlanExEvent.Raise();
        }

        /// <summary>
        /// 柱メンバ表示ボタンを押下するイベント
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void BtnShowMember_Click(object sender, RoutedEventArgs e)
        {
            ManagePcColumnPlanViewModel vm = DataContext as ManagePcColumnPlanViewModel;
            Button btn = sender as Button;
            PcColumnPlanViewModel item = btn.DataContext as PcColumnPlanViewModel;
            vm.CurrentSelect = item;

            if ((this.dg_GroupColumnList.Items.Count > 0) && (this.dg_GroupColumnList.Columns.Count > 0))
            {
                // パラメータを設定して、イベントを通知
                _selectPcColumnPlanEventHandler.SetParam(item.MemberList[0].ColumnElemId, this.dg_GroupColumnList, _activeDocPath);
                _selectPcColumnPlanExEvent.Raise();

                // Revitのイベントを実施するために、Rivitにフォーカスを設定
                IntPtr hBefore = Utilities.GetForegroundWindow();
                Utilities.SetForegroundWindow(ComponentManager.ApplicationWindow);
                Utilities.SetForegroundWindow(hBefore);

                //最初リスト項目が選択される状況を設定
                this.dg_GroupColumnList.SelectedCells.Clear();
                this.dg_GroupColumnList.CurrentCell = new DataGridCellInfo(this.dg_GroupColumnList.Items[0], this.dg_GroupColumnList.Columns[0]);
                this.dg_GroupColumnList.SelectedCells.Add(this.dg_GroupColumnList.CurrentCell);
            }
        }

        /// <summary>
        /// グループリストから柱を選択するイベント
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void dg_GroupColumnList_SelectedCellsChanged(object sender, SelectedCellsChangedEventArgs e)
        {
            DataGridCellInfo cellInfo = (sender as DataGrid).CurrentCell;

            if (cellInfo != null)
            {
                PcColumnPlanMemberViewModel vm = (cellInfo.Item as PcColumnPlanMemberViewModel);
                if (vm != null)
                {
                    // パラメータを設定して、イベントを通知
                    _selectPcColumnPlanEventHandler.SetParam(vm.ColumnElemId, this.dg_GroupColumnList, _activeDocPath);
                    _selectPcColumnPlanExEvent.Raise();

                    // Revitのイベントを実施するために、Rivitにフォーカスを設定
                    IntPtr hBefore = Utilities.GetForegroundWindow();
                    Utilities.SetForegroundWindow(ComponentManager.ApplicationWindow);
                    Utilities.SetForegroundWindow(hBefore);
                }
            }
        }

        /// <summary>
        /// データグリッド列のサイズを更新イベント
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void dg_GroupColumnList_LayoutUpdated(object sender, EventArgs e)
        {
            if (this.dg_GroupColumnList != null &&
                this.dg_GroupColumnList.Tag != null &&
                !this.dg_GroupColumnList.ActualWidth.Equals(this.dg_GroupColumnList.Tag) &&
                this.dg_GroupColumnList.Columns.Count > 0)
            {
                this.dg_GroupColumnList.Tag = this.dg_GroupColumnList.ActualWidth;
                this.dg_GroupColumnList.Columns[this.dg_GroupColumnList.Columns.Count - 1].Width = new DataGridLength(100, DataGridLengthUnitType.Star);

            }
        }

        /// <summary>
        /// 部材図履歴管理イベント
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void BtnHistory_Click(object sender, RoutedEventArgs e)
        {
            ManagePcColumnPlanViewModel vm = DataContext as ManagePcColumnPlanViewModel;
            // 履歴機能の有効チェック
            if (!Utilities.IsHistoryEnabled(vm.ParentDoc) || vm.RevisionData == null)
            {
                Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_HISTORY_DISABLED);
                return;
            }
            List<PcColumnPlanViewModel> targetList = vm.PlanList.FindAll(x => x.IsSelected);
            PcColumnPlanViewModel target = targetList.First();
            Models.PcColumnPlanGroupSaveModel targetGroup = null;
            for (int i = 0; i < vm.GroupList.Count; i++)
            {
                Models.PcColumnPlanGroupSaveModel group = vm.GroupList[i];
                if (group.PcColumnFilePath.Equals(System.IO.Path.Combine(FileManager.GetPcColumnPlanFolder(_activeDocPath), target.FilePath)))
                {
                    targetGroup = group;
                    break;
                }
            }
            _showHistoryListEventHandler.SetParam(targetGroup, vm.RevisionData, System.IO.Path.Combine(FileManager.GetPcColumnPlanFolder(_activeDocPath), target.FilePath));
            _showHistoryListExEvent.Raise();

            // Revitのイベントを実施するために、Rivitにフォーカスを設定
            IntPtr hBefore = Utilities.GetForegroundWindow();
            Utilities.SetForegroundWindow(ComponentManager.ApplicationWindow);
            Utilities.SetForegroundWindow(hBefore);
        }

        /// <summary>
        /// 耐風梁のインサートを自動配置イベント
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void BtnSetWindproofParts_Click(object sender, RoutedEventArgs e)
        {
            _setWindproofAttachedPartsExEvent.Raise();
        }
    }
}
