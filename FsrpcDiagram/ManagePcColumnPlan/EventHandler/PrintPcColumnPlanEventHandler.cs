using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using FsrpcDiagram.Setting;
using FsrpcDiagram.UI.ViewModel;
using FsrpcDiagram.Utils;
using System.Collections.Generic;
using Autodesk.Revit.ApplicationServices;
using System;

namespace FsrpcDiagram.ManagePcColumnPlan.EventHandler
{
    class PrintPcColumnPlanEventHandler : IExternalEventHandler
    {
        /// <summary>
        /// 印刷設定の仮名称
        /// </summary>
        readonly string TEMP_VIEWSET_NAME = "FsrpcPC柱部材図ビューセット";
        readonly string TEMP_PRINTSETTING_NAME = "Fsrpc印刷設定";

        List<string> _files;
        string _folder;

        public void SetFiles(List<string> files, string folder)
        {
            _files = files;
            _folder = folder;
        }

        public void Execute(UIApplication uiapp)
        {
            // 親ファイルか
            Document doc = uiapp.ActiveUIDocument.Document;
            if (!App.thisApp.FsrpcRelDiagram.GetIsParent(doc))
            {
                Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_PCCOLUMNPLAN_PRINT_ACTIVEISNOTPARENT);
                return;
            }

            if (!GetPrintSetting(doc, out PrintSetting printSetting))
            {
                Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_PRINT_SETTING);
                return;
            }

            int size = _files.Count;
            int cnt = 1;
            foreach (string file in _files)
            {
                Utilities.SetStatusText(string.Format(Properties.Resources.STATUS_PRINTING_PCCOLUMNPLANSHEET, cnt++, size));

                // 印刷
                string fileName = System.IO.Path.Combine(_folder, file);
                if (!CreateAndPrintViewSet(uiapp.Application, fileName, printSetting))
                {
                    return;
                }
            }
            // 印刷正常終了
            Utilities.ShowInfoMessage(Properties.Resources.MSG_PRINT_PCCOLUMNPLANSHEET_FINISH);
        }

        bool CreateAndPrintViewSet(Application app, string fileName, PrintSetting printSetting)
        {
            Document pcColumnDoc = app.OpenDocumentFile(fileName);
            try
            {
                PrintManager printManager = pcColumnDoc.PrintManager;
                using (TransactionGroup tg = new TransactionGroup(pcColumnDoc, Properties.Resources.TRANS_PRINT_PCCOLUMNPLANSHEET))
                {
                    tg.Start();
                    ViewSet viewSet = new ViewSet();

                    viewSet.Insert(Utilities.GetViewByName(pcColumnDoc, Const.PCCOLUMNPLAN_SHEETNAME));
                    using (Transaction t = new Transaction(pcColumnDoc, Properties.Resources.TRANS_PRINT_PCCOLUMNPLANSHEET))
                    {
                        t.Start();

                        // プリント設定コピー
                        printManager.PrintSetup.CurrentPrintSetting = printSetting;

                        printManager.PrintRange = PrintRange.Select;

                        ViewSheetSetting viewSheetSetting = printManager.ViewSheetSetting;
                        viewSheetSetting.CurrentViewSheetSet.Views = viewSet;

                        // 仮名称保存
                        viewSheetSetting.SaveAs(TEMP_VIEWSET_NAME);
                        printManager.PrintSetup.SaveAs(TEMP_PRINTSETTING_NAME);

                        t.Commit();
                    }

                    printManager.SubmitPrint();

                    // ビューセットは保存しない
                    tg.RollBack();
                }

                pcColumnDoc.Close(false);
            }
            catch (Exception e)
            {
                pcColumnDoc.Close(false);
                Utilities.ShowExceptionMessage(e.Message);
                return false;
            }
            return true;
        }


        bool GetPrintSetting(Document doc, out PrintSetting printSetting)
        {
            printSetting = null;

            //　設定画面で設定している印刷設定があるか
            SettingFileXml xml = new SettingFileXml();
            if (!xml.LoadSetting(out SettingModel setting))
                return false;

            printSetting = Utilities.GetPrintSettingByName(doc, setting.PrintSetting);

            return printSetting != null;
        }

        public string GetName()
        {
            return nameof(PrintPcColumnPlanEventHandler);
        }
    }
}
