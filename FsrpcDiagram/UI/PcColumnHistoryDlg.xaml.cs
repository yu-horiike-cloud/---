using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using FsrpcDiagram.UI.ViewModel;
using FsrpcDiagram.Utils;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;

namespace FsrpcDiagram.UI
{
    /// <summary>
    /// PcColumnHistoryDlg.xaml の相互作用ロジック
    /// </summary>
    public partial class PcColumnHistoryDlg : Window
    {
        enum DLG_COLUMN
        {
            NO = 0,                 // No.
            REVISION,               // リビジョン
            REVISION_DATE,          // 日付
            CONTENT,                // 内容
            DELETE,                 // 「削除」ボタン
        }
        public string SelectedCommonHistory { get; set; }
        UIApplication _uiapp;
        Document _pcDoc;
        // 画面表示時のデータ
        PcColumnPlanHistoryDataViewModel _historyData;
        RevisionDataViewModel _revList;
        List<ElementId> _delIds;
        Dictionary<int, string> _revDic;
        public PcColumnHistoryDlg(UIApplication uiapp, Document pcdoc, RevisionDataViewModel revisionList, PcColumnPlanHistoryDataViewModel list)
        {
            InitializeComponent();
            _uiapp = uiapp;
            _pcDoc = pcdoc;
            _historyData = list;
            _revList = revisionList;
            _revDic = RevisionDataViewModel.GetRevDic(revisionList);            
            _delIds = new List<ElementId>();
            PcColumnPlanHistoryDataViewModel vm = PcColumnPlanHistoryDataViewModel.DeepCopy(list, revisionList, _revDic);
            cmbRevision.ItemsSource = _revDic.Keys;
            DataContext = vm;
        }

        private void BtnAdd_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(txtNewHistory.Text.Trim()) || cmbRevision.SelectedIndex == -1)
            {
                Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_NEWHISTORY_EMPTY, GetWindowHandler());
                return;
            }
            if (DataContext == null || !(DataContext is PcColumnPlanHistoryDataViewModel vm))
                return;
            PcColumnPlanHistoryItemViewModel addItem = new PcColumnPlanHistoryItemViewModel()
            {
                IsAutoHistoryItem = false,
                RevisionDate = lblDisplayDate.Content.ToString(),
                Description = txtNewHistory.Text,
                RevisionNo = (int)cmbRevision.SelectedItem,
                DisplayRevisionNo = (int)cmbRevision.SelectedItem,
                RevisionDic = _revDic,
                HistoryIndex = -1,
            };
            List<PcColumnPlanHistoryItemViewModel> list = vm.HistoryList;
            int index = -1;
            // 追加位置の検索
            for (int i = 0; i < list.Count; i++)
            {
                PcColumnPlanHistoryItemViewModel item = list[i];
                if (item.DisplayRevisionNo > addItem.DisplayRevisionNo)
                {
                    index = i;
                    break;
                }
            }
            if (list.Count >= Const.PCCOLUMNPLAN_CHANGEHISTORY_MAXSIZE)
            {
                int decreaseAmount = list.Count + 1 - Const.PCCOLUMNPLAN_CHANGEHISTORY_MAXSIZE;
                if (index != -1 && index <= decreaseAmount)
                {
                    if (Utilities.ShowConfirmMessage(string.Format(Properties.Resources.MSG_CONFIRM_ADD_HIDDEN_HISTORY, Const.PCCOLUMNPLAN_CHANGEHISTORY_MAXSIZE), GetWindowHandler()) == Microsoft.WindowsAPICodePack.Dialogs.TaskDialogResult.Cancel)
                        return;
                    addItem.DisplayIndex = 0;
                }
                else
                    addItem.DisplayIndex = (index == -1) ? Const.PCCOLUMNPLAN_CHANGEHISTORY_MAXSIZE : index + 1;
                if (index == -1)
                {
                    list.Add(addItem);
                }
                else
                    list.Insert(index, addItem);
                // No.の更新
                if (index == -1)
                {
                    for (int i = decreaseAmount - 1; i < list.Count; i++)
                        list[i].DisplayIndex = i - decreaseAmount + 1;
                }
                else
                    for (int i = 0; i < list.Count; i++)
                        list[i].DisplayIndex = i < decreaseAmount ? 0 : i - decreaseAmount + 1;
            }
            else
            {
                if (index == -1)
                    index = list.Count;
                addItem.DisplayIndex = index + 1;
                list.Insert(index, addItem);
                // No.の更新
                for (int i = index + 1; i < list.Count; i++)
                    list[i].DisplayIndex = i + 1;
            }
            //(DataContext as PcColumnPlanHistoryDataViewModel).HistoryList = list;
            dgHistoryList.Items.Refresh();
        }

        private void BtnDelete_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext == null || dgHistoryList.SelectedIndex == -1)
                return;
            if (!(DataContext is PcColumnPlanHistoryDataViewModel vm) || vm.HistoryList == null || vm.HistoryList.Count == 0)
                return;
            List<PcColumnPlanHistoryItemViewModel> list = vm.HistoryList;
            bool bNeedUpdate = (dgHistoryList.SelectedIndex != list.Count - 1) || list.Count >= Const.PCCOLUMNPLAN_CHANGEHISTORY_MAXSIZE;
            foreach (PcColumnPlanHistoryItemViewModel item in dgHistoryList.SelectedItems)
            {
                if (item.HistoryIndex != -1)
                {
                    if (item.HistoryItemId != ElementId.InvalidElementId.IntegerValue)
                        _delIds.Add(new ElementId(item.HistoryItemId));
                    if (item.RevisionNoId != ElementId.InvalidElementId.IntegerValue)
                        _delIds.Add(new ElementId(item.RevisionNoId));
                }
                list.Remove(item);
            }
            // No.の更新
            if (bNeedUpdate)
            {
                if (list.Count >= Const.PCCOLUMNPLAN_CHANGEHISTORY_MAXSIZE)
                {
                    int decreaseAmount = list.Count - Const.PCCOLUMNPLAN_CHANGEHISTORY_MAXSIZE;
                    for (int i = 0; i < list.Count; i++)
                        list[i].DisplayIndex = i < decreaseAmount ? 0 : i - decreaseAmount + 1;
                }
                else
                {
                    for (int i = 0; i < list.Count; i++)
                        list[i].DisplayIndex = i + 1;
                }
            }
            //(DataContext as PcColumnPlanHistoryDataViewModel).HistoryList = list;
            dgHistoryList.Items.Refresh();
        }

        private void BtnOk_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext != null && DataContext is PcColumnPlanHistoryDataViewModel vm
                && vm.HistoryList != null && vm.HistoryList.Count > 0)
            {
                Document _doc = _uiapp.ActiveUIDocument.Document;
                FamilySymbol historyNoSymbol = Utilities.GetLoadedFamilySymbol(_pcDoc, BuiltInCategory.OST_GenericAnnotation,
                    Const.PCCOLUMNPLAN_HISTORYNO_FAMILYTYPENAME, Const.PCCOLUMNPLAN_HISTORYNO_FAMILYTYPENAME);
                if (!historyNoSymbol.IsActive)
                    historyNoSymbol.Activate();
                ViewSheet sheet = Utilities.GetViewByName(_pcDoc, Const.PCCOLUMNPLAN_SHEETNAME, typeof(ViewSheet)) as ViewSheet;
                Element element = new FilteredElementCollector(_pcDoc).OfClass(typeof(TextNoteType)).Where(x => x.Name == Const.PCCOLUMNPLAN_HISTORYCONTENT_FAMILYTYPENAME).ToList().First();
                bool needUpdateDisplayIndex = false;
                for (int i = 0; i < vm.HistoryList.Count; i++)
                {
                    PcColumnPlanHistoryItemViewModel item = vm.HistoryList[i];
                    // リビジョンが変更された
                    if (item.HistoryIndex > 0 && item.RevisionNo != item.DisplayRevisionNo)
                    {
                        needUpdateDisplayIndex = true;
                        break;
                    }
                }
                if (needUpdateDisplayIndex)
                {
                    vm.HistoryList.Sort(delegate (PcColumnPlanHistoryItemViewModel o1, PcColumnPlanHistoryItemViewModel o2)
                    {
                        if (o1.DisplayRevisionNo != o2.DisplayRevisionNo)
                            return o1.DisplayRevisionNo.CompareTo(o2.DisplayRevisionNo);
                        else if (o1.IsAutoHistoryItem != o2.IsAutoHistoryItem)
                            // ユーザが生成した履歴のほうが優先されるので、逆比較にする
                            return o2.IsAutoHistoryItem.CompareTo(o1.IsAutoHistoryItem);
                        else
                            return DateTimeUtilities.AAfterB(o1.CreatedDate, o2.CreatedDate);

                    });
                    int decreaseAmount = vm.HistoryList.Count <= Const.PCCOLUMNPLAN_CHANGEHISTORY_MAXSIZE ? 0 : vm.HistoryList.Count - Const.PCCOLUMNPLAN_CHANGEHISTORY_MAXSIZE;
                    for (int i = 0; i < vm.HistoryList.Count; i++)
                    {
                        PcColumnPlanHistoryItemViewModel item = vm.HistoryList[i];
                        if (vm.HistoryList.Count > Const.PCCOLUMNPLAN_CHANGEHISTORY_MAXSIZE && i < decreaseAmount)
                            item.DisplayIndex = 0;
                        else
                            item.DisplayIndex = i - decreaseAmount + 1;
                    }
                }
                using (Transaction t = new Transaction(_pcDoc, Properties.Resources.TRANS_SET_EXTENSIBLESTORAGE))
                {
                    t.Start();
                    for (int i = 0; i < vm.HistoryList.Count; i++)
                    {
                        PcColumnPlanHistoryItemViewModel item = vm.HistoryList[i];
                        if (item.DisplayIndex > 0)
                        {
                            // ビューに表示する履歴
                            XYZ loc = Const.PCCOLUMNPLAN_CHANGEHISTORYCONTENT_LOCATION[item.DisplayIndex - 1];
                            if (item.HistoryIndex == -1)
                            {
                                // まだ存在しない履歴
                                TextNote note = TextNote.Create(_pcDoc, sheet.Id, loc, item.DisplayContent, element.Id);
                                note.VerticalAlignment = VerticalTextAlignment.Middle;
                                note.HorizontalAlignment = HorizontalTextAlignment.Left;
                                item.HistoryItemId = note.Id.IntegerValue;
                                loc -= new XYZ(Const.PCCOLUMNPLAN_HISTORYNO_LOCATION, 0, 0);
                                FamilyInstance historyNo = _pcDoc.Create.NewFamilyInstance(loc, historyNoSymbol, sheet);
                                historyNo.LookupParameter(Const.PCCOLUMNPLAN_HISTORYNO_PARAM).Set(item.DisplayRevisionNo.ToString());
                                item.RevisionNoLoc = GeomUtilities.ConvertFromXYZ(loc);
                                item.RevisionNoId = historyNo.Id.IntegerValue;
                            }
                            else
                            {
                                // 既に存在済み履歴
                                Element note = _pcDoc.GetElement(new ElementId(item.HistoryItemId));
                                if (note == null)
                                {
                                    // 履歴が削除された
                                    TextNote history = TextNote.Create(_pcDoc, sheet.Id, loc, item.DisplayContent, element.Id);
                                    history.VerticalAlignment = VerticalTextAlignment.Middle;
                                    history.HorizontalAlignment = HorizontalTextAlignment.Left;
                                    item.HistoryItemId = history.Id.IntegerValue;
                                }
                                else
                                {
                                    if (note.IsHidden(sheet))
                                        sheet.UnhideElements(new ElementId[] { new ElementId(item.HistoryItemId) });
                                    TextNote txtNote = note as TextNote;
                                    if (!Utilities.IsNearlyEqual(txtNote.Coord, loc))
                                    {
                                        // 一覧での順番が変更
                                        ElementTransformUtils.MoveElement(_pcDoc, new ElementId(item.HistoryItemId), loc - txtNote.Coord);
                                    }
                                    if (!item.IsAutoHistoryItem && item.DisplayRevisionNo != item.RevisionNo)
                                    {
                                        // 履歴内容を更新
                                        txtNote.Text = item.DisplayContent;
                                    }
                                }
                                Element no = _pcDoc.GetElement(new ElementId(item.RevisionNoId));
                                // 現状（過去）位置
                                XYZ currentLoc = GeomUtilities.ConvertToXYZ(item.RevisionNoLoc);
                                /*if (currentLoc == null && (item.Index - 1 >= 0) && (item.Index - 1 < Const.PCCOLUMNPLAN_CHANGEHISTORY_MAXSIZE))
                                    currentLoc = Const.PCCOLUMNPLAN_CHANGEHISTORYCONTENT_LOCATION[item.Index - 1] - new XYZ(Const.PCCOLUMNPLAN_HISTORYNO_LOCATION, 0, 0);*/
                                // 現状（過去）デフォルト位置（移動しない）
                                XYZ defaultCurrentLoc = null;
                                if ((item.Index - 1 >= 0) && (item.Index - 1 < Const.PCCOLUMNPLAN_CHANGEHISTORY_MAXSIZE))
                                    defaultCurrentLoc = Const.PCCOLUMNPLAN_CHANGEHISTORYCONTENT_LOCATION[item.Index - 1] - new XYZ(Const.PCCOLUMNPLAN_HISTORYNO_LOCATION, 0, 0);
                                // 新規位置
                                loc = item.RevisionNoLoc == null || item.Index == 0 || (item.Index != item.DisplayIndex && Utilities.IsNearlyEqual(currentLoc, defaultCurrentLoc))
                                    ? Const.PCCOLUMNPLAN_CHANGEHISTORYCONTENT_LOCATION[item.DisplayIndex - 1] - new XYZ(Const.PCCOLUMNPLAN_HISTORYNO_LOCATION, 0, 0)
                                    : GeomUtilities.ConvertToXYZ(item.RevisionNoLoc);
                                if (no == null)
                                {
                                    // 履歴番号が削除された
                                    FamilyInstance historyNo = _pcDoc.Create.NewFamilyInstance(loc, historyNoSymbol, sheet);
                                    historyNo.LookupParameter(Const.PCCOLUMNPLAN_HISTORYNO_PARAM).Set(item.DisplayRevisionNo.ToString());
                                    item.RevisionNoId = historyNo.Id.IntegerValue;
                                    item.RevisionNoLoc = GeomUtilities.ConvertFromXYZ(loc);
                                }
                                else
                                {
                                    if (no.IsHidden(sheet))
                                        sheet.UnhideElements(new ElementId[] { new ElementId(item.RevisionNoId) });
                                    // リビジョンNoが変更された
                                    if (!item.IsAutoHistoryItem && item.DisplayRevisionNo != item.RevisionNo)
                                        no.LookupParameter(Const.PCCOLUMNPLAN_HISTORYNO_PARAM).Set(item.DisplayRevisionNo.ToString());
                                    if (!Utilities.IsNearlyEqual(loc, currentLoc))
                                    {
                                        if (currentLoc == null)
                                            ElementTransformUtils.MoveElement(_pcDoc, new ElementId(item.RevisionNoId), loc - ((LocationPoint)no.Location).Point);
                                        else
                                            ElementTransformUtils.MoveElement(_pcDoc, new ElementId(item.RevisionNoId), loc - currentLoc);
                                        item.RevisionNoLoc = GeomUtilities.ConvertFromXYZ(loc);
                                    }
                                }
                            }
                        }
                        else
                        {
                            // ビューに表示しない履歴
                            if (item.HistoryIndex > 0)
                            {
                                // 存在した履歴、履歴番号を非表示
                                Element note = _pcDoc.GetElement(new ElementId(item.HistoryItemId));
                                if (note != null && !note.IsHidden(sheet))
                                    sheet.HideElements(new ElementId[] { note.Id });
                                Element no = _pcDoc.GetElement(new ElementId(item.RevisionNoId));
                                if (no != null && !no.IsHidden(sheet))
                                    sheet.HideElements(new ElementId[] { no.Id });
                            }
                        }
                        item.RevisionNo = item.DisplayRevisionNo;
                        item.HistoryIndex = i + 1;
                    }
                    vm.CurrentRevisionNo = _revList.CurrentRevision;
                    vm.LastUpdated = DateTimeUtilities.GetCurrentDateTime();
                    if (_delIds.Count > 0)
                    {
                        _pcDoc.Delete(_delIds);
                        _delIds.Clear();
                    }
                    t.Commit();
                }
                _historyData = vm;
                App.thisApp.FsrpcHistoryData.SetHistoryData(_pcDoc, vm);
                _pcDoc.Save();
            }
            Close();
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void BtnShowCommonHistoryList_Click(object sender, RoutedEventArgs e)
        {
            string path = Path.Combine(FileManager.GetSettingFolderPath(), Const.COMMONHISTORYSENTENCE_FILENAME);
            if (!File.Exists(path))
            {
                Utilities.ShowErrorMessage(string.Format(Properties.Resources.ERRMSG_SETTINGFILE_NOT_EXIST, path), GetWindowHandler());
                return;
            }
            List<string> phrases = FileManager.GetCommonHistoryPhrases(path);
            if (phrases.Count == 0)
            {
                Utilities.ShowErrorMessage(string.Format(Properties.Resources.ERRMSG_EMPTY_COMMONHISTORYPHRASES, path), GetWindowHandler());
                return;
            }
            CommonHistoryPhraseListDlg dlg = new CommonHistoryPhraseListDlg(this, phrases);
            WindowInteropHelper x = new WindowInteropHelper(dlg)
            {
                Owner = Utilities.GetMainWindowHandle(),
            };
            dlg.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            dlg.ShowDialog();
            if (!string.IsNullOrEmpty(SelectedCommonHistory))
                txtNewHistory.Text = SelectedCommonHistory;
        }

        private void CmbRevision_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            lblDisplayDate.Content = (cmbRevision.SelectedIndex == -1) ? string.Empty : _revDic.ElementAt(cmbRevision.SelectedIndex).Value;
        }

        private void CmbRevisionNo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (DataContext == null || dgHistoryList.SelectedIndex == -1)
                return;
            if (!(DataContext is PcColumnPlanHistoryDataViewModel vm) || vm.HistoryList == null || vm.HistoryList.Count == 0)
                return;
            System.Windows.Controls.ComboBox combo = sender as System.Windows.Controls.ComboBox;
            List<PcColumnPlanHistoryItemViewModel> list = vm.HistoryList;
            if (dgHistoryList.SelectedIndex >= 0 && dgHistoryList.SelectedIndex < vm.HistoryList.Count)
            {
                list[dgHistoryList.SelectedIndex].DisplayRevisionNo = _revDic.ElementAt(combo.SelectedIndex).Key;
                list[dgHistoryList.SelectedIndex].RevisionDate = _revDic.ElementAt(combo.SelectedIndex).Value;
            }
        }

        public IntPtr GetWindowHandler()
        {
            return new WindowInteropHelper(this).Handle;
        }
    }
}
