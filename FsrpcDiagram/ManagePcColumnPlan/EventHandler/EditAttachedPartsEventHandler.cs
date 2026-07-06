using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using FsrpcDiagram.Models;
using FsrpcDiagram.UI;
using FsrpcDiagram.UI.ViewModel;
using FsrpcDiagram.Utils;
using FsrpcDiagram.Utils.SelectionFilter;
using System;
using System.Collections.Generic;
using System.Linq;

namespace FsrpcDiagram.ManagePcColumnPlan.EventHandler
{
    /// <summary>
    /// 先付部品編集ボタン押下イベント
    /// </summary>
    public class EditAttachedPartsEventHandler : IExternalEventHandler
    {
        UIApplication _uiapp;
        UIDocument _uidoc;
        Autodesk.Revit.ApplicationServices.Application _app;
        Document _doc;

        /// <summary>
        /// コンストラクタ
        /// </summary>
        public EditAttachedPartsEventHandler()
        {

        }

        /// <summary>
        /// 外部イベント実行
        /// </summary>
        /// <param name="uiapp"></param>
        public void Execute(UIApplication uiapp)
        {
            _uiapp = uiapp;
            _uidoc = uiapp.ActiveUIDocument;
            _app = uiapp.Application;
            _doc = uiapp.ActiveUIDocument.Document;


            if (Utilities.IsParentDocument(_doc) == false)
                return;

            OperationFlagModel opFlag = App.thisApp.FsrpcOperationFlag.GetOperationFlag(_doc);
            if (opFlag == null || opFlag.MainRebar == false)
            {
                // 主筋計画図作成前
                Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_OPERATION_MAINREBAR_FALSE);
                return;
            }
            else if (opFlag.RegisterAttach == false)
            {
                // 先付部品登録前
                Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_OPERATION_REGISTERATTACH_FALSE);
                return;
            }

            // ビューモデルの生成
            try
            {
                EditAttachedPartsDlgViewModel vm = new EditAttachedPartsDlgViewModel(_doc);

                EditAttachedPartsDlg dlg = new EditAttachedPartsDlg(this, _uidoc, vm, opFlag);
                System.Windows.Interop.WindowInteropHelper x = new System.Windows.Interop.WindowInteropHelper(dlg)
                {
                    Owner = Utilities.GetMainWindowHandle(),
                };
                dlg.WindowStartupLocation = System.Windows.WindowStartupLocation.CenterOwner;

                dlg.SelectedIds = _uidoc.Selection.GetElementIds().ToList();

                // 画面表示
                App.thisApp.IsShowingEditAttachedPartsDlg = true;
                App.thisApp.EnableManagePcColumnPlanPane(false);
                dlg.ShowDialog();
                App.thisApp.EnableManagePcColumnPlanPane(true);
                App.thisApp.IsShowingEditAttachedPartsDlg = false;
            }
            catch (Exception)
            {
                Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_FAILED_OPEN_EDITATTACHEDPARTS);
                App.thisApp.EnableManagePcColumnPlanPane(true);
                App.thisApp.IsShowingEditAttachedPartsDlg = false;
            }
        }

        /// <summary>
        /// ダイアログで「ビューで選択」押下された
        /// </summary>
        public void SelectColumns(EditAttachedPartsDlg dlg, ElementId baseLevelId)
        {
            dlg.Hide();

            List<Element> elems = Utilities.GetSelectObjects(_uidoc, _doc, Properties.Resources.PROMPT_SELECT_COLUMNS, new ConvertTartgetColumnSelectionFilter(baseLevelId));

            if (elems != null)
            {
                List<ElementId> ids = elems.Select(x => x.Id).ToList();
                _uidoc.Selection.SetElementIds(ids);
                dlg.SelectedIds = ids;

            }
            dlg.ShowDialog();
            //dlg.Visibility = System.Windows.Visibility.Visible;
        }

        public string GetName()
        {
            return nameof(EditAttachedPartsEventHandler);
        }
    }
}
