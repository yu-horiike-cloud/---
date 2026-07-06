using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using FsrpcDiagram.ExtensibleStorage;
using FsrpcDiagram.UI;
using FsrpcDiagram.UI.ViewModel;
using FsrpcDiagram.Utils;
using System;
using System.Collections.Generic;

namespace FsrpcDiagram.ManagePcColumnPlan.EventHandler
{
    class SetAttachedPartsEventHandler : IExternalEventHandler
    {
        public void Execute(UIApplication uiapp)
        {
            Document doc = uiapp.ActiveUIDocument.Document;

            if (!Utilities.IsParentDocument(doc))
                return;

            try
            {
                // 共有パラメータ設定
                SharedParameterManager sharedParameterManager = new SharedParameterManager(doc);
                sharedParameterManager.SetPcColumnPlanParam();

                FsrpcConstructionData fsrpcConstructionData = App.thisApp.FsrpcConstructionData;

                List<AttachedPartModel> attachedPartModels = fsrpcConstructionData.GetAttachedPartsInfo(doc);
                if (attachedPartModels == null)
                {
                    attachedPartModels = new List<AttachedPartModel>();
                }

                SetAttachedPartsDlg dlg = new SetAttachedPartsDlg(attachedPartModels, uiapp, doc);
                System.Windows.Interop.WindowInteropHelper x = new System.Windows.Interop.WindowInteropHelper(dlg);
                x.Owner = Utilities.GetMainWindowHandle();
                dlg.WindowStartupLocation = System.Windows.WindowStartupLocation.CenterOwner;

                // 画面表示
                App.thisApp.EnableManagePcColumnPlanPane(false);
                dlg.ShowDialog();
                App.thisApp.EnableManagePcColumnPlanPane(true);
            }
            catch (Exception e)
            {
                App.thisApp.EnableManagePcColumnPlanPane(true);
                Utilities.ShowExceptionMessage(e.Message);
            }
        }

        public string GetName()
        {
            return nameof(SetAttachedPartsEventHandler);
        }
    }
}
