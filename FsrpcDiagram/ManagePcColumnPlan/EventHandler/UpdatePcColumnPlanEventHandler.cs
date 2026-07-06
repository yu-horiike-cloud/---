using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using FsrpcDiagram.Models;
using FsrpcDiagram.Utils;
using System;
using System.Linq;
using System.Collections.Generic;

namespace FsrpcDiagram.ManagePcColumnPlan.EventHandler
{
    /// <summary>
    /// 部材図作成・更新ボタン押下イベント
    /// </summary>
    public class UpdatePcColumnPlanEventHandler : IExternalEventHandler
    {
        UIApplication _uiapp;
        UIDocument _uidoc;
        Autodesk.Revit.ApplicationServices.Application _app;
        Document _doc;

        public void Execute(UIApplication uiapp)
        {
            _uiapp = uiapp;
            _uidoc = uiapp.ActiveUIDocument;
            _app = uiapp.Application;
            _doc = uiapp.ActiveUIDocument.Document;

            if (!Utilities.IsParentDocument(_doc))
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
            // マッピングテーブルの更新
            if (Utilities.UpdateMappingTable() == false)
                return;

            // 現在の部材図rvtか基準レベル単位のrvtファイルを開いていたら確認メッセージ
            List<string> openList = GetOpenChildList();
            if (openList.Count > 0)
            {
                string msg = string.Empty;
                for (int i = 0; i < 10 && i < openList.Count; i++)
                {
                    if (msg != string.Empty)
                        msg += "\r\n";
                    msg += openList[i];
                }
                if (openList.Count > 10)
                {
                    msg += string.Format(Properties.Resources.ERRMSG_MORETHAN_10, openList.Count - 10);
                }
                msg = string.Format(Properties.Resources.ERRMSG_PCCOLUMNPLAN_OPENED, msg);
                Utilities.ShowErrorMessage(msg);
                return;
            }

            App.thisApp.IsUpdatingPcColumnPlan = true;
            try
            {
                DateTime startTime = DateTime.Now;
                UpdatePcColumnPlan updatePcColumnPlan = new UpdatePcColumnPlan(_doc, _app, opFlag);

                if (updatePcColumnPlan.Execute())
                {
                    // 部材図管理画面更新
                    App.thisApp.UpdateManagePcColumnPlanPane(_doc);

                    DateTime endTime = DateTime.Now;
#if DEBUG
                    TaskDialog.Show("debug", string.Format("開始時間：{0}\r\n終了時間：{1}", startTime.ToShortTimeString(), endTime.ToShortTimeString()));
#endif

                    Utilities.ShowInfoMessage(Properties.Resources.MSG_UPDATE_PCCOLUMNPLAN_FINISH);
                }
            }
            catch (Exception e)
            {
                Utilities.ShowExceptionMessage(e.Message + Environment.NewLine + e.StackTrace);
            }
            App.thisApp.IsUpdatingPcColumnPlan = false;
        }

        List<string> GetOpenChildList()
        {
            List<string> openList = new List<string>();

            // 開いているドキュメント一覧取得
            List<string> docList = (from Document doc in _app.Documents select doc.PathName).ToList();

            List<PcColumnPlanGroupSaveModel> childList = App.thisApp.FsrpcRelDiagram.GetChildList(_doc);

            string folder = FileManager.GetPcColumnPlanFolder(_doc.PathName);
            if (childList != null && childList.Count > 0)
            {
                foreach (PcColumnPlanGroupSaveModel child in childList)
                {
                    string path = System.IO.Path.Combine(folder, child.PcColumnFilePath);
                    if (docList.FindIndex(x => x == path) >= 0)
                        openList.Add(child.PcColumnFilePath);
                }
            }
            return openList;
        }

        public string GetName()
        {
            return nameof(UpdatePcColumnPlanEventHandler);
        }
    }
}
