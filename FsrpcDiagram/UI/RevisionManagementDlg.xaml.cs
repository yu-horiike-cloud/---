using Autodesk.Revit.DB;
using FsrpcDiagram.UI.ViewModel;
using System.Collections.Generic;
using System.Windows;

namespace FsrpcDiagram.UI
{
    /// <summary>
    /// RevisionManagementDlg.xaml の相互作用ロジック
    /// </summary>
    public partial class RevisionManagementDlg : Window
    {
        Document _doc;
        public RevisionManagementDlg(Document doc, RevisionDataViewModel vm)
        {
            InitializeComponent();
            _doc = doc;
            DataContext = vm;
        }

        private void BtnOk_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext == null || !(DataContext is RevisionDataViewModel vm) || vm.RevisionList == null || vm.RevisionList.Count == 0)
            {
                Utils.Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_EMPTY_REVISIONLIST);
                return;
            }
            if (dgRevList.SelectedIndex == -1)
            {
                Utils.Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_NOTSELECT_REVISION);
                return;
            }
            RevisionItemViewModel item = dgRevList.SelectedValue as RevisionItemViewModel;
            if (item.RevisionNo < vm.CurrentRevision)
            {
                Utils.Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_SELECTEDREV_SMALLER_THAN_CURREV);
                return;
            }
            vm.CurrentRevision = item.RevisionNo;
            vm.LastUpdated = Utils.DateTimeUtilities.GetCurrentDateTime();
            App.thisApp.FsrpcRevisionData.SetRevisionData(_doc, vm);
            DialogResult = true;
            Close();
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void BtnDelete_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext == null || dgRevList.SelectedIndex == -1)
                return;
            if (!(DataContext is RevisionDataViewModel vm) || vm.RevisionList == null || vm.RevisionList.Count == 0)
                return;
            List<RevisionItemViewModel> list = vm.RevisionList;
            bool bNeedUpdate = dgRevList.SelectedIndex != list.Count - 1;
            foreach (RevisionItemViewModel item in dgRevList.SelectedItems)
                list.Remove(item);
            // No.の更新
            if (bNeedUpdate)
                for (int i = 0; i < list.Count; i++)
                    list[i].DisplayIndex = i + 1;
            (DataContext as RevisionDataViewModel).RevisionList = list;
            dgRevList.Items.Refresh();
        }

        private void BtnAdd_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtRevision.Text) || !dpDisplayDate.SelectedDate.HasValue)
            {
                Utils.Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_EMPTY_REVSISIONNO_DATE);
                return;
            }
            bool isInteger = int.TryParse(txtRevision.Text, out int rev);
            if (!isInteger)
            {
                Utils.Utilities.ShowErrorMessage(Properties.Resources.ERRTOOLTIP_INTVAL_BIGGERTHANZERO);
                return;
            }
            if (DataContext == null)
                DataContext = new RevisionDataViewModel();
            RevisionDataViewModel vm = DataContext as RevisionDataViewModel;
            if (rev <= vm.CurrentRevision)
            {
                Utils.Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_SMALLER_THAN_CURRENTREVISION);
                return;
            }
            List<RevisionItemViewModel> list = vm.RevisionList;
            if (list.Find(x => x.RevisionNo == rev) != null)
            {
                Utils.Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_EXIST_REVISION);
                return;
            }
            System.DateTime selectedDate = dpDisplayDate.SelectedDate.Value;
            int index = 0;
            for (int i = list.Count; i > 0; i--)
            {
                RevisionItemViewModel compareItem = list[i - 1];
                if (rev > compareItem.RevisionNo)
                {
                    System.DateTime revDate = System.DateTime.ParseExact(compareItem.RevisionDate,
                        Properties.Resources.FORMAT_HISTORYDATA_DISPLAYDATE, System.Globalization.CultureInfo.InvariantCulture);
                    if (System.DateTime.Compare(revDate, selectedDate) > 0)
                    {
                        Utils.Utilities.ShowErrorMessage(string.Format(Properties.Resources.ERRMSG_ADD_REVISIONDATE_INTHEPAST, compareItem.RevisionNo));
                        return;
                    }
                    else
                    {
                        if (i < list.Count)
                        {
                            System.DateTime date = System.DateTime.ParseExact(list[i].RevisionDate
                                , Properties.Resources.FORMAT_HISTORYDATA_DISPLAYDATE, System.Globalization.CultureInfo.InvariantCulture);
                            if (System.DateTime.Compare(selectedDate, date) > 0)
                            {
                                Utils.Utilities.ShowErrorMessage(string.Format(Properties.Resources.ERRMSG_ADD_REVISIONDATE_NEWER, list[i].RevisionNo));
                                return;
                            }
                        }
                        index = i;
                        break;
                    }
                }
            }
            RevisionItemViewModel item = new RevisionItemViewModel()
            {
                CurrentVersion = vm.CurrentRevision,
                RevisionDate = selectedDate.ToString(Properties.Resources.FORMAT_HISTORYDATA_DISPLAYDATE),
                DisplayIndex = index + 1,
                RevisionNo = rev,
            };
            list.Insert(index, item);
            // No.の更新
            for (int i = index + 1; i < list.Count; i++)
                list[i].DisplayIndex = i + 1;
            (DataContext as RevisionDataViewModel).RevisionList = list;
            dgRevList.Items.Refresh();
        }
    }
}
