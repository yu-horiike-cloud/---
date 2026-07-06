using Autodesk.Revit.ApplicationServices;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using FsrpcDiagram.Utils;
using System;
using System.Collections.Generic;
using System.Linq;
using static FsrpcProgress.ProgressConst;
using WINDLG = Microsoft.WindowsAPICodePack.Dialogs;

namespace FsrpcDiagram.PrepareInAdvance
{
    [Transaction(TransactionMode.Manual)]
    class PrepareInAdvanceCmd : IExternalCommand
    {
        /// <summary>プログレスバー</summary>
        ProgressManager _progress;

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            UIApplication uiapp = commandData.Application;
            UIDocument uidoc = uiapp.ActiveUIDocument;
            Application app = uiapp.Application;
            Document doc = uidoc.Document;

            if (Utilities.IsParentDocument(doc) == false)
            {
                return Result.Cancelled;
            }
            // マッピングテーブルの更新
            if (Utilities.UpdateMappingTable() == false)
            {
                return Result.Cancelled;
            }

            List<FamilyInstance> cols = Utilities.GetConvertTargetColumnList(doc);
            if (cols.Any() == false)
            {
                Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_TARGETCOLUMN_NOTEXIST);
                return Result.Cancelled;
            }

#if DEBUG
            // 時間取得
            DateTime startTime = DateTime.Now;
#endif
            _progress = new ProgressManager(OPERATIONTYPE.PREPAREINADVANCE);
            _progress.Execute();
            List<FamilySymbol> coreCntErr = new List<FamilySymbol>();
            List<FamilySymbol> xy2CntErr = new List<FamilySymbol>();
            List<FamilySymbol> hoopDiameterErr = new List<FamilySymbol>();
            using (Transaction t = new Transaction(doc, Properties.Resources.TRANS_PREPAREINADVANCE))
            {
                t.Start();
                List<ElementId> processedSymbolIds = new List<ElementId>();
                for (int i = 0; i < cols.Count; i++)
                {
                    Utilities.SetStatusText(string.Format(Properties.Resources.STATUS_PREPAREINADVANCE_SUB_UPDATEVAL, i + 1, cols.Count));
                    if (_progress.UpdateCurrentNumber((int)PREPAREINADVANCE_SUBTYPE.UPDATE_VAL, cols.Count, i + 1) == false)
                    {
                        return Result.Cancelled;
                    }
                    FamilyInstance col = cols[i];
                    FamilySymbol symbol = col.Symbol;
                    if (processedSymbolIds.Contains(symbol.Id))
                    {
                        continue;
                    }
                    int coreCnt = symbol.LookupParameter(Utilities.GetMappingTableValue(Const.COLUMN_PARAM_CORECOUNT)).AsInteger();
                    if (coreCnt > 0)
                    {
                        if (coreCnt % 4 == 0)
                        {
                            int updatedVal = (int)(coreCnt / 4) + 3;
                            int x1Top = symbol.LookupParameter(Utilities.GetMappingTableValue(Const.COLUMN_PARAM_TOP_X1COUNT)).AsInteger();
                            int y1Top = symbol.LookupParameter(Utilities.GetMappingTableValue(Const.COLUMN_PARAM_TOP_Y1COUNT)).AsInteger();
                            int x1Btm = symbol.LookupParameter(Utilities.GetMappingTableValue(Const.COLUMN_PARAM_BOTTOM_X1COUNT)).AsInteger();
                            int y1Btm = symbol.LookupParameter(Utilities.GetMappingTableValue(Const.COLUMN_PARAM_BOTTOM_Y1COUNT)).AsInteger();
                            if (x1Top < updatedVal || y1Top < updatedVal || x1Btm < updatedVal || y1Btm < updatedVal)
                            {
                                xy2CntErr.Add(symbol);
                            }
                            else {
                                symbol.LookupParameter(Utilities.GetMappingTableValue(Const.COLUMN_PARAM_TOP_X2COUNT)).Set(Math.Min((int)(coreCnt / 4) + 3, updatedVal));
                                symbol.LookupParameter(Utilities.GetMappingTableValue(Const.COLUMN_PARAM_TOP_Y2COUNT)).Set(Math.Min((int)(coreCnt / 4) + 3, updatedVal));
                                symbol.LookupParameter(Utilities.GetMappingTableValue(Const.COLUMN_PARAM_BOTTOM_X2COUNT)).Set(Math.Min((int)(coreCnt / 4) + 3, updatedVal));
                                symbol.LookupParameter(Utilities.GetMappingTableValue(Const.COLUMN_PARAM_BOTTOM_Y2COUNT)).Set(Math.Min((int)(coreCnt / 4) + 3, updatedVal));
                                symbol.LookupParameter(Utilities.GetMappingTableValue(Const.COLUMN_PARAM_CORECOUNT)).Set(0);
                            }
                        }
                        else
                        {
                            coreCntErr.Add(symbol);
                        }
                    }

                    int topX2 = symbol.LookupParameter(Utilities.GetMappingTableValue(Const.COLUMN_PARAM_TOP_X2COUNT)).AsInteger();
                    int topY2 = symbol.LookupParameter(Utilities.GetMappingTableValue(Const.COLUMN_PARAM_TOP_Y2COUNT)).AsInteger();
                    int bottomX2 = symbol.LookupParameter(Utilities.GetMappingTableValue(Const.COLUMN_PARAM_BOTTOM_X2COUNT)).AsInteger();
                    int bottomY2 = symbol.LookupParameter(Utilities.GetMappingTableValue(Const.COLUMN_PARAM_BOTTOM_Y2COUNT)).AsInteger();

                    //// 副主筋の本数を追加する
                    //int topXSub2 = symbol.LookupParameter(Utilities.GetMappingTableValue("柱頭_X方向2段副主筋本数")).AsInteger();
                    //int topYSub2 = symbol.LookupParameter(Utilities.GetMappingTableValue("柱頭_Y方向2段副主筋本数")).AsInteger();
                    //int bottomXSub2 = symbol.LookupParameter(Utilities.GetMappingTableValue("柱脚_X方向2段副主筋本数")).AsInteger();
                    //int bottomYSub2 = symbol.LookupParameter(Utilities.GetMappingTableValue("柱脚_Y方向2段副主筋本数")).AsInteger();

                    if (topX2 == 0)
                    {
                        symbol.LookupParameter(Utilities.GetMappingTableValue(Const.COLUMN_PARAM_TOP_X2COUNT)).Set(2);
                    }
                    if (topY2 == 0)
                    {
                        symbol.LookupParameter(Utilities.GetMappingTableValue(Const.COLUMN_PARAM_TOP_Y2COUNT)).Set(2);
                    }
                    if (bottomX2 == 0)
                    {
                        symbol.LookupParameter(Utilities.GetMappingTableValue(Const.COLUMN_PARAM_BOTTOM_X2COUNT)).Set(2);
                    }
                    if (bottomY2 == 0)
                    {
                        symbol.LookupParameter(Utilities.GetMappingTableValue(Const.COLUMN_PARAM_BOTTOM_Y2COUNT)).Set(2);
                    }


                    string strTopHoopDiameter = symbol.LookupParameter(Utilities.GetMappingTableValue(Const.COLUMN_PARAM_TOP_HOOPDIAMETER)).AsString();
                    int topHoopDiameter = Utilities.GetRebarDiameter(strTopHoopDiameter);
                    if (topHoopDiameter == 0)
                        hoopDiameterErr.Add(symbol);
                    else if (topHoopDiameter >= 16)
                    {
                        string strTopHoopDiameterPrefix = strTopHoopDiameter.Replace(topHoopDiameter.ToString(), string.Empty);
                        int index = Const.DIAMETERS.FindIndex(x => x == topHoopDiameter);
                        if (index == -1)
                            hoopDiameterErr.Add(symbol);
                        else
                        {
                            string strBtmHoopDiameter = symbol.LookupParameter(Utilities.GetMappingTableValue(Const.COLUMN_PARAM_BOTTOM_HOOPDIAMETER)).AsString();
                            int btmHoopDiameter = Utilities.GetRebarDiameter(strBtmHoopDiameter);
                            string strBtmHoopDiameterPrefix = strBtmHoopDiameter.Replace(btmHoopDiameter.ToString(), string.Empty);
                            symbol.LookupParameter(Utilities.GetMappingTableValue(Const.COLUMN_PARAM_BOTTOM_HOOPDIAMETER)).Set(string.Format("{0}{1}", strBtmHoopDiameterPrefix, Const.DIAMETERS[index - 1]));
                            symbol.LookupParameter(Utilities.GetMappingTableValue(Const.COLUMN_PARAM_BOTTOM_HOOPPITCH)).Set(symbol.LookupParameter(Utilities.GetMappingTableValue(Const.COLUMN_PARAM_TOP_HOOPPITCH)).AsDouble() / 2);
                        }
                    }
                    processedSymbolIds.Add(symbol.Id);
                }
                t.Commit();
            }
            _progress.CloseProcess();
            if (coreCntErr.Any() == false && xy2CntErr.Any() == false && hoopDiameterErr.Any() == false)
            {
                // 正常終了
                Utilities.ShowMessage(
                    Properties.Resources.MSG_TITLE_INFO,
                    Properties.Resources.MSG_PREPAREINADVANCE_FINISH,
                    WINDLG.TaskDialogStandardButtons.Ok,
                    WINDLG.TaskDialogStandardIcon.Information);
            }
            else
            {
                List<string> errMsgs = new List<string>();
                if (coreCntErr.Any())
                {
                    errMsgs.Add(string.Format(Properties.Resources.ERRMSG_PREPAREINADVANCE_CORECNTNOTMULTIPLEOF4, string.Join(", ", coreCntErr.OrderBy(x => x.Name).Select(x => x.Name))));
                }
                if (xy2CntErr.Any())
                {
                    errMsgs.Add(string.Format(Properties.Resources.ERRMSG_PREPAREINADVANCE_XY2CNTGREATERTHANXY1, string.Join(", ", xy2CntErr.OrderBy(x => x.Name).Select(x => x.Name))));
                }
                if (hoopDiameterErr.Any())
                {
                    errMsgs.Add(string.Format(Properties.Resources.ERRMSG_PREPAREINADVANCE_INCORRECTHOOPDIAMETER, string.Join(", ", hoopDiameterErr.OrderBy(x => x.Name).Select(x => x.Name))));
                }
                // 警告メッセージ表示
                Utilities.ShowErrorMessage(string.Join(Environment.NewLine, errMsgs));
            }

            Utilities.SetStatusText(Properties.Resources.STATUS_OPERATION_FINISH);
#if DEBUG
            DateTime endTime = DateTime.Now;
            TaskDialog.Show("debug", string.Format("開始時間：{0}\r\n終了時間：{1}", startTime.ToShortTimeString(), endTime.ToShortTimeString()));
#endif
            return Result.Succeeded;
        }
    }
}
