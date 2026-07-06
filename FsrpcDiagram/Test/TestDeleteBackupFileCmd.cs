using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using FsrpcDiagram.UI;
using FsrpcDiagram.UI.ViewModel;
using FsrpcDiagram.Utils;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace FsrpcDiagram.Test
{
    [Transaction(TransactionMode.Manual)]
    class TestDeleteBackupFileCmd : IExternalCommand
    {
        public Result Execute(
            ExternalCommandData commandData,
            ref string message,
            ElementSet elements)
        {
            FolderBrowserDialog dlg = new FolderBrowserDialog()
            {
                Description = "フォルダを指定してください。",
                RootFolder = Environment.SpecialFolder.Desktop,
                ShowNewFolderButton = false,
            };
            if (dlg.ShowDialog() == DialogResult.OK)
                FileManager.DeleteAllBackupRvtsInFolder(dlg.SelectedPath);
            /*
            UIApplication uiapp = commandData.Application;
            UIDocument uidoc = uiapp.ActiveUIDocument;
            Autodesk.Revit.ApplicationServices.Application app = uiapp.Application;
            Document doc = uidoc.Document;

            if (!App.thisApp.FsrpcRelDiagram.GetIsParent(doc))
                return Result.Cancelled;

            // 提出・申請フラグ取得
            bool bFlag = doc.ProjectInformation.LookupParameter(Const.PCCOLUMNPLAN_PARAM_SUBMITFLAG).AsInteger() == 1
                && doc.ProjectInformation.LookupParameter(Const.PCCOLUMNPLAN_PARAM_APPROVEDIAGRAMFLAG).AsInteger() == 1;

            if (!bFlag)
                return Result.Cancelled;

            RevisionDataViewModel vm = App.thisApp.FsrpcRevisionData.GetRevisionData(doc);
            if (vm == null)
            {
                vm = new RevisionDataViewModel()
                {
                    CurrentRevision = 2,
                };
                vm.RevisionList.Add(new RevisionItemViewModel()
                {
                    DisplayIndex = 1,
                    CurrentVersion = vm.CurrentRevision,
                    RevisionNo = 1,
                    RevisionDate = new DateTime(2021, 1, 10).Ticks.ToString(),
                });
                vm.RevisionList.Add(new RevisionItemViewModel()
                {
                    DisplayIndex = 2,
                    CurrentVersion = vm.CurrentRevision,
                    RevisionNo = 2,
                    RevisionDate = new DateTime(2021, 2, 8).Ticks.ToString(),
                });
                vm.RevisionList.Add(new RevisionItemViewModel()
                {
                    DisplayIndex = 3,
                    CurrentVersion = vm.CurrentRevision,
                    RevisionNo = 3,
                    RevisionDate = new DateTime(2021, 3, 15).Ticks.ToString(),
                });
                vm.RevisionList.Add(new RevisionItemViewModel()
                {
                    DisplayIndex = 4,
                    CurrentVersion = vm.CurrentRevision,
                    RevisionNo = 4,
                    RevisionDate = new DateTime(2021, 4, 1).Ticks.ToString(),
                });
            }

            RevisionManagementDlg dlg = new RevisionManagementDlg(doc, vm);
            dlg.ShowDialog();
            */
            return Result.Succeeded;
        }
    }
}
