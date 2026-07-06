using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using FsrpcDiagram.Models;
using FsrpcDiagram.UI;
using FsrpcDiagram.UI.ViewModel;
using FsrpcDiagram.Utils;
using System.Windows;

namespace FsrpcDiagram.ManagePcColumnPlan.EventHandler
{
    class ShowHistoryListEventHandler : IExternalEventHandler
    {
        PcColumnPlanHistoryDataViewModel _historyData;
        RevisionDataViewModel _revisionData;
        PcColumnPlanGroupSaveModel _group;
        string _filePath;
        public void Execute(UIApplication uiapp)
        {
            if (_filePath == null || _revisionData == null)
                return;
            Document doc = uiapp.ActiveUIDocument.Document;
            Document pcDoc = doc.Application.OpenDocumentFile(_filePath);
            _historyData = App.thisApp.FsrpcHistoryData.GetHistoryData(pcDoc);
            if (_historyData == null)
                _historyData = new PcColumnPlanHistoryDataViewModel();
            PcColumnHistoryDlg dlg = new PcColumnHistoryDlg(uiapp, pcDoc, _revisionData, _historyData);
            System.Windows.Interop.WindowInteropHelper x = new System.Windows.Interop.WindowInteropHelper(dlg)
            {
                Owner = Utilities.GetMainWindowHandle(),
            };
            dlg.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            if (dlg.ShowDialog() == true)
            {
                _group.HasHistory = _historyData != null && _historyData.HistoryList != null && _historyData.HistoryList.Count > 0;
                _group.HistoryData = _historyData;
                App.thisApp.FsrpcHistoryData.SetHistoryData(pcDoc, _historyData);
                pcDoc.Save();
                FileManager.DeleteAllBackupRvts(_filePath);
            }
        }

        public void SetParam(PcColumnPlanGroupSaveModel group, RevisionDataViewModel revisionData, string filePath)
        {
            _group = group;
            _revisionData = revisionData;
            _filePath = filePath;
        }

        public string GetName()
        {
            return nameof(ShowHistoryListEventHandler);
        }
    }
}
