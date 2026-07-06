#region Namespaces
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Autodesk.Revit.ApplicationServices;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Selection;
using FsrpcDiagram.ExtensibleStorage;
using FsrpcDiagram.Models;
using FsrpcDiagram.UI;
using FsrpcDiagram.UI.ViewModel;
using FsrpcDiagram.Utils;
#endregion

namespace FsrpcDiagram.ProjectSetting
{
    [Transaction(TransactionMode.Manual)]
    public class ProjectSettingCmd : IExternalCommand
    {
        public Result Execute(
          ExternalCommandData commandData,
          ref string message,
          ElementSet elements)
        {
            UIApplication uiapp = commandData.Application;
            UIDocument uidoc = uiapp.ActiveUIDocument;
            Application app = uiapp.Application;
            Document doc = uidoc.Document;

            if (Utilities.IsParentDocument(doc) == false)
                return Result.Cancelled;
            // マッピングテーブルの更新
            if (Utilities.UpdateMappingTable() == false)
                return Result.Cancelled;

            FsrpcConstructionData fsrpcConstructionData = App.thisApp.FsrpcConstructionData;
            OperationFlagModel op = App.thisApp.FsrpcOperationFlag.GetOperationFlag(doc);
            if (op == null)
            {
                op = new OperationFlagModel();
            }

            ProjectSettingModel projectSetting = fsrpcConstructionData.GetProjectSetting(doc);
            if (projectSetting == null)
            {
                // デフォルト情報生成
                projectSetting = new ProjectSettingModel(doc);
            }

            ProjectSettingDlg projectSettingDlg = new ProjectSettingDlg(projectSetting, doc, op);
            System.Windows.Interop.WindowInteropHelper x = new System.Windows.Interop.WindowInteropHelper(projectSettingDlg);
            x.Owner = Utils.Utilities.GetMainWindowHandle();
            projectSettingDlg.WindowStartupLocation = System.Windows.WindowStartupLocation.CenterOwner;

            if (projectSettingDlg.ShowDialog() == true)
            {
                using (TransactionGroup tg = new TransactionGroup(doc, Properties.Resources.TRANS_PROJECTSETTING))
                {
                    tg.Start();

                    try
                    {
                        fsrpcConstructionData.SetProjectSetting(doc, projectSetting);

                        // 処理フラグ更新
                        op.ProjectSetting = true;
                        App.thisApp.FsrpcOperationFlag.SetOperationFlag(doc, op);

                        // キープランシートの面取りを更新
                        FamilySymbol titleBlockSymbol = Utilities.GetLoadedFamilySymbol(doc, BuiltInCategory.OST_TitleBlocks, Const.KEYPLAN_TITLEBLOCK_FAMILYNAME, Const.KEYPLAN_TITLEBLOCK_FAMILYNAME);
                        if (titleBlockSymbol != null)
                        {
                            using (Transaction t = new Transaction(doc, Properties.Resources.TRANS_PROJECTSETTING))
                            {
                                t.Start();
                                titleBlockSymbol.LookupParameter(Const.TITLEBLOCK_PARAM_CHAMFERING).Set(projectSetting.CommonSetting.Chamfering ? 1 : 0);
                                t.Commit();
                            }
                        }
                        // ロード前なら更新しない。キープラン生成時に更新されるのでOK


                    }
                    catch (Exception e)
                    {
                        tg.RollBack();
                        Utilities.ShowExceptionMessage(e.Message);
                        return Result.Failed;
                    }

                    tg.Assimilate();
                }

            }

            return Result.Succeeded;
        }

    }
}
