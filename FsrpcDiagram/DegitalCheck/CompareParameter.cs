#region
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using FsrpcDiagram.Utils;
using Microsoft.Office.Interop.Excel;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using static FsrpcProgress.ProgressConst;
using Application = Autodesk.Revit.ApplicationServices.Application;
#endregion

namespace FsrpcDiagram.DegitalCheck
{
    public class CompareParameter
    {
        /// <summary>ファイルパス</summary>
        public string _RvtPath;

        /// <summary>フォルダパス</summary>
        private string _FolderPath;

        /// <summary>Revitアプリケーション</summary>
        private Application _App;

        /// <summary>Revitドキュメント</summary>
        private Document _OriginalDoc;

        /// <summary>比較対象のRevitドキュメント</summary>
        private Document _TargetDoc;

        /// <summary>プログレスバー</summary>
        ProgressManager _progress;

        /// <summary>比較対象のパラメータ名リスト</summary>
        List<string> LstMappingTableNames = new List<string>(){
                "部材名",                                    //[0]
                "要素ID",                                    //[1]
                Const.COLUMN_PARAM_TOP_REBARDIAMETER,        //[2]
                Const.COLUMN_PARAM_TOP_HOOPDIAMETER,         //[3]
                Const.COLUMN_PARAM_TOP_X1COUNT,              //[4]
                Const.COLUMN_PARAM_TOP_X2COUNT,              //[5]
                Const.COLUMN_PARAM_TOP_Y1COUNT,              //[6]
                Const.COLUMN_PARAM_TOP_Y2COUNT,              //[7]
                Const.COLUMN_PARAM_BOTTOM_REBARDIAMETER,     //[8]
                Const.COLUMN_PARAM_BOTTOM_HOOPDIAMETER ,     //[9]
                Const.COLUMN_PARAM_BOTTOM_X1COUNT,           //[10]
                Const.COLUMN_PARAM_BOTTOM_X2COUNT,           //[11]
                Const.COLUMN_PARAM_BOTTOM_Y1COUNT,           //[12]
                Const.COLUMN_PARAM_BOTTOM_Y2COUNT,           //[13]
                Const.COLUMN_PARAM_TOP_HOOPXCOUNT,           //[14]
                Const.COLUMN_PARAM_TOP_HOOPYCOUNT,           //[15]
                Const.COLUMN_PARAM_TOP_HOOPPITCH ,           //[16]
                Const.COLUMN_PARAM_BOTTOM_HOOPXCOUNT,        //[17]
                Const.COLUMN_PARAM_BOTTOM_HOOPYCOUNT,        //[18]
                Const.COLUMN_PARAM_BOTTOM_HOOPPITCH ,        //[19]
                Const.COLUMN_PARAM_REBARTYPEX,               //[20]
                Const.COLUMN_PARAM_HOOPSTRENGTH,             //[21]
                Const.COLUMN_PARAM_CORECOUNT,                //[22]
                "コンクリートの断面寸法(D)",                 //[23]
                "コンクリートの断面寸法(W)",                 //[24]
                "コンクリート強度",                          //[25]
                "柱頭_X方向2段副主筋本数",                   //[26]
                "柱頭_Y方向2段副主筋本数",                   //[27]
                "柱脚_X方向2段副主筋本数",                   //[28]
                "柱脚_Y方向2段副主筋本数",                   //[29]
            };                                                     
                                                             
        /// <summary>
        /// コンストラクタ
        /// </summary>
        /// <param name="app"></param>
        /// <param name="doc"></param>
        public CompareParameter(Application app, Document doc)
        {
            _App = app;
            _OriginalDoc = doc;
        }

        /// <summary>
        /// デジタルチェックを実行する
        /// </summary>
        /// <returns>処理結果</returns>
        public bool ExeDegitalCheck()
        {
            Microsoft.Office.Interop.Excel.Application excelApp = new Microsoft.Office.Interop.Excel.Application();
            Workbook workbook = null;
            Worksheet worksheet = null;
            Workbooks workBooks = null;

            string rvtPath = _RvtPath;
            string excelPath = _FolderPath;
            Autodesk.Revit.DB.Document originalDoc = _OriginalDoc;
            Autodesk.Revit.DB.Document targetDoc = _TargetDoc;
            
            TaskDialog taskDialog = new TaskDialog(Properties.Resources.LABEL_CMD_DEGITALCHECK);
            // 同じrvtファイルを選択した場合
            if (originalDoc.PathName == targetDoc.PathName) {
                taskDialog.MainContent = Properties.Resources.ERRMSG_DEGITALCHECK_SAMEDOC;
                taskDialog.Show();
                return false;
            }

            // マッピングテーブルの更新
            if (Utilities.UpdateMappingTable() == false) {
                return false;
            }

            // デジタルチェック開始
            _progress = new ProgressManager(OPERATIONTYPE.DEGITALCHECK);
            _progress.Execute();

            List<FamilyInstance> colFamilys = Utilities.GetConvertTargetColumnList(originalDoc);
            List<FamilyInstance> compareColFamilys = Utilities.GetConvertTargetColumnList(targetDoc);
            if (colFamilys.Count() != compareColFamilys.Count()) {
                _progress.CloseProcess();
                taskDialog.MainContent = Properties.Resources.ERRMSG_DEGITALCHECK_DIFFERENCEMODEL;
                taskDialog.Show();
                return false;
            }

            // プロジェクト設定情報取得
            if (!_progress.UpdateCurrentNumber((int)DEGITALCHECK_SUBTYPE.PARAMETER, (int)DEGITALCHECK_SUBTYPE_DESIGNMODEL_TYPE.GET, (int)DEGITALCHECK_SUBTYPE_DESIGNMODEL_TYPE.SIZE)) {
                _progress.CloseProcess();
                return false;
            }

            // 比較するパラメータを取得する
            Dictionary<int, List<string>> colParams       = SetColumnParameters(LstMappingTableNames, colFamilys, false);
            Dictionary<int, List<string>> targetColParams = SetColumnParameters(LstMappingTableNames, compareColFamilys, true);

            if (colParams == null || targetColParams == null)
            {
                _progress.CloseProcess();
                taskDialog.MainContent = Properties.Resources.ERRMSG_DEGITALCHECK_CANNOTGETPARAM
                                        + "\r"
                                        + Properties.Resources.ERRMSG_DEGITALCHECK_MAPPINGTABLE;
                taskDialog.Show();
                return false;
            }

            // パラメータを比較する
            Dictionary<int, List<string>> conpareParams = ConpareParams(colFamilys, colParams, targetColParams);

            try {
                string originalPath = Path.Combine(FileManager.GetSettingFolderPath(), Const.FILES_TO_COPY.ElementAt(23));
                if (File.Exists(originalPath) == false) {
                    _progress.CloseProcess();
                    taskDialog.MainContent = Properties.Resources.ERRMSG_DEGITALCHECK_NOTEMPLATE;
                    taskDialog.Show();
                    return false;
                }

                if (File.Exists(excelPath)) {
                    File.Delete(excelPath);
                }
                
                System.IO.File.Copy(@originalPath, @excelPath, true);

                workbook = excelApp.Workbooks.Open(excelPath);
                worksheet = workbook.Worksheets[1];
            }
            catch {
                _progress.CloseProcess();
                if (workbook != null) {
                    workbook.Close(false);
                }
                CloseExcel(excelApp, workbook, workBooks, worksheet, false);
                return false;
            }

            try {
                string today = DateTime.Now.ToString();
                worksheet.Range["B1"].Value = today;
                worksheet.Range["B2"].Value = originalDoc.PathName;
                worksheet.Range["B3"].Value = targetDoc.PathName;

                // 結果をExcelに書き込む
                if (SetExcelList(workbook, worksheet, conpareParams)) {
                    _progress.CloseProcess();
                    taskDialog.MainContent = Properties.Resources.MSG_DEGITALCHECK_FINISH + "\r" + Properties.Resources.MSG_DEGITALCHECK_CONFIRMATION;
                    taskDialog.CommonButtons = TaskDialogCommonButtons.Yes | TaskDialogCommonButtons.No;
                    if (taskDialog.Show() == TaskDialogResult.Yes) {
                        try {
                            excelApp = new Microsoft.Office.Interop.Excel.Application();
                            excelApp.Visible = true;

                            workBooks = excelApp.Workbooks;
                            workbook = workBooks.Open(excelPath);
                            CloseExcel(excelApp, workbook, workBooks, worksheet, true);
                        }
                        catch {
                            CloseExcel(excelApp, workbook, workBooks, worksheet, false);
                        }
                    }
                    else {
                        CloseExcel(excelApp, workbook, workBooks, worksheet, false);
                    }
                    return true;
                }
                else {
                    _progress.CloseProcess();
                    workbook.Close(false);
                    CloseExcel(excelApp, workbook, workBooks, worksheet, false);
                return false;
                }
            }
            catch {
                _progress.CloseProcess();
                workbook.Close(false);
                CloseExcel(excelApp, workbook, workBooks, worksheet, false);

                taskDialog.MainContent = Properties.Resources.ERRMSG_DEGITALCHECK_FAILED;
                taskDialog.Show();
                
                return false;
            }
        }
        
        /// <summary>
        /// 選択したパスが正しいか確認
        /// </summary>
        /// <param name="rvtPath"></param>
        /// <returns>処理結果</returns>
        public bool CheckPath(string rvtPath, string folderPath)
        {
            _RvtPath = rvtPath;
            _FolderPath = folderPath;

            try {
                _TargetDoc = _App.OpenDocumentFile(rvtPath);
                return true;
            }
            catch {
                TaskDialog taskDialog = new TaskDialog(Properties.Resources.LABEL_CMD_DEGITALCHECK);
                taskDialog.MainContent = Properties.Resources.ERRMSG_DEGITALCHECK_SERRMSG_DEGITALCHECK_CANNOTOPENDOC;
                taskDialog.Show();
                return false;
            }
        }

        /// <summary>
        /// 部材ごとにパラメータをリスト化する
        /// </summary>
        /// <param name="lstMapName">タイプパラメータリスト</param>
        /// <param name="colFamilys">ファミリインスタンスリスト</param>
        /// <param name="IsTargetDoc">比較先か否か</param>
        /// <returns>処理結果</returns>
        private Dictionary<int, List<string>> SetColumnParameters(List<string> lstMapName, List<FamilyInstance> colFamilys, bool IsTargetDoc)
        {
            Dictionary<int, List<string>> retDic = new Dictionary<int, List<string>>();

            for (int i = 0; i < colFamilys.Count; i++) {
                Utilities.SetStatusText(string.Format(Properties.Resources.STATUS_DEGITALCHECK_SUB_UPDATEVAL, i + 1, colFamilys.Count));
                if (_progress.UpdateCurrentNumber((int)DEGITALCHECK_SUBTYPE.CHECKDATE_VAL, colFamilys.Count, i + 1) == false) {
                    continue;
                }
                List<string> listTypeParams = new List<string>();
                FamilyInstance col = colFamilys[i];
                string colName = col.Name;
                int colId = col.Id.IntegerValue;
                FamilySymbol symbol = col.Symbol;
                foreach (string typeName in lstMapName)
                {
                    if (typeName == "部材名") {
                        string pcName = ColumnUtilities.DefinePcName(col);
                        listTypeParams.Add(pcName);
                        continue;
                    }
                    if (typeName == "要素ID") {
                        listTypeParams.Add(colId.ToString());
                        continue;
                    }
                    if (typeName == "コンクリートの断面寸法(D)") {
                        Autodesk.Revit.DB.Parameter con = symbol.LookupParameter("幅");
                        if (con != null) {
                            string val = con.AsString();
                            if (val == "null" || val == String.Empty || val == null) {
                                listTypeParams.Add(con.AsValueString());
                            }
                            else {
                                listTypeParams.Add(con.AsString());
                            }
                        }
                        continue;
                    }
                    if (typeName == "コンクリートの断面寸法(W)") {
                        Autodesk.Revit.DB.Parameter con = symbol.LookupParameter("高さ");
                        if (con != null) {
                            string val = con.AsString();
                            if (val == "null" || val == String.Empty || val == null) {
                                listTypeParams.Add(con.AsValueString());
                            }
                            else {
                                listTypeParams.Add(con.AsString());
                            }
                        }
                        continue;
                    }
                    if (typeName == "コンクリート強度") {
                        Autodesk.Revit.DB.Parameter con = symbol.LookupParameter("構造マテリアル");
                        if (con != null) {
                            string val = con.AsString();
                            if (val == "null" || val == String.Empty || val == null) {
                                listTypeParams.Add(con.AsValueString());
                            }
                            else {
                                listTypeParams.Add(con.AsString());
                            }
                        }
                        continue;
                    }
                    
                    Autodesk.Revit.DB.Parameter p = symbol.LookupParameter(Utilities.GetMappingTableValue(typeName));
                    if (p != null) {
                        string val = p.AsString();
                        if (val == "null" || val == String.Empty || val == null) {
                            if (p.AsValueString() == null) {
                                listTypeParams.Add(p.AsDouble().ToString());
                            }
                            else {
                                listTypeParams.Add(p.AsValueString());
                            }
                        }
                        else {
                            listTypeParams.Add(p.AsString());
                        }
                    }
                    else
                    {
                        return null;
                    }
                }
                if (!IsTargetDoc) {
                    retDic.Add(colId, listTypeParams);
                    continue;
                }

                int coreCnt = Convert.ToInt32(listTypeParams[22]);

                if (coreCnt > 0 && coreCnt % 4 == 0) {
                    int updatedVal = (int)(coreCnt / 4) + 3;
                    listTypeParams[5] = Math.Min((int)(coreCnt / 4) + 3, updatedVal).ToString();
                    listTypeParams[7] = Math.Min((int)(coreCnt / 4) + 3, updatedVal).ToString();
                    listTypeParams[11] = Math.Min((int)(coreCnt / 4) + 3, updatedVal).ToString();
                    listTypeParams[13] = Math.Min((int)(coreCnt / 4) + 3, updatedVal).ToString();
                    listTypeParams[22] = "0";
                }
                else {
                    //listTypeParams[5]  = symbol.LookupParameter(Utilities.GetMappingTableValue(lstMapName[5])).ToString();
                    //listTypeParams[7]  = symbol.LookupParameter(Utilities.GetMappingTableValue(lstMapName[7])).ToString();
                    //listTypeParams[11] = symbol.LookupParameter(Utilities.GetMappingTableValue(lstMapName[11])).ToString();
                    //listTypeParams[13] = symbol.LookupParameter(Utilities.GetMappingTableValue(lstMapName[13])).ToString();
                    ////listTypeParams[22] = "0";
                }


                if (listTypeParams[5] == "0") {
                    listTypeParams[5] = "2";
                }
                if (listTypeParams[7] == "0") {
                    listTypeParams[7] = "2";
                }
                if (listTypeParams[11] == "0") {
                    listTypeParams[11] = "2";
                }
                if (listTypeParams[13] == "0") {
                    listTypeParams[13] = "2";
                }

                string strTopHoopDiameter = listTypeParams[3];
                int topHoopDiameter = Utilities.GetRebarDiameter(strTopHoopDiameter);
                if (topHoopDiameter >= 16) {
                    string strTopHoopDiameterPrefix = strTopHoopDiameter.Replace(topHoopDiameter.ToString(), string.Empty);
                    int index = Const.DIAMETERS.FindIndex(x => x == topHoopDiameter);
                    if (index == -1) {
                    }
                    else {
                        string strBtmHoopDiameter = listTypeParams[9];
                        int btmHoopDiameter = Utilities.GetRebarDiameter(strBtmHoopDiameter);
                        string strBtmHoopDiameterPrefix = strBtmHoopDiameter.Replace(btmHoopDiameter.ToString(), string.Empty);
                        listTypeParams[9] = string.Format("{0}{1}", strBtmHoopDiameterPrefix, Const.DIAMETERS[index - 1]);
                        listTypeParams[19] = (symbol.LookupParameter(Utilities.GetMappingTableValue(lstMapName[17])).AsDouble() / 2).ToString();
                    }
                }
                retDic.Add(colId, listTypeParams);
            }
            return retDic;
        }

        /// <summary>
        /// 部材ごとにパラメータを比較する
        /// </summary>
        /// <param name="colFamilys">ファミリインスタンスリスト</param>
        /// <param name="colParams">比較元の部材とパラメータ</param>
        /// <param name="targetColParams">比較先の部材とパラメータ</param>
        /// <returns>処理結果</returns>
        private Dictionary<int, List<string>> ConpareParams(List<FamilyInstance> colFamilys, Dictionary<int, List<string>> colParams, Dictionary<int, List<string>> targetColParams)
        {
            Dictionary<int, List<string>> retDic = new Dictionary<int, List<string>>();
            for (int i = 0; i < colParams.Keys.Count; i++) {
                Utilities.SetStatusText(string.Format(Properties.Resources.STATUS_DEGITALCHECK_SUB_COMPARE, i + 1, colFamilys.Count));
                if (_progress.UpdateCurrentNumber((int)DEGITALCHECK_SUBTYPE.COMPARE_VAL, colFamilys.Count, i + 1) == false) {
                    continue;
                }
                List<string> paraStrs = new List<string>();
                int familyId = colParams.Keys.ToList()[i];
                int targetFamilyId = targetColParams.Keys.ToList()[i];
                if (familyId == targetFamilyId)
                {
                    string param = colParams[familyId].ToList()[0];
                    for (int j = 0; j < LstMappingTableNames.Count; j++) {
                        if (j == 0)
                        {
                            paraStrs.Add(param);
                            continue;
                        }
                        if (j == 1)
                        {
                            paraStrs.Add(familyId.ToString());
                            continue;
                        }
                        string para = colParams[familyId].ToList()[j];
                        string para2 = targetColParams[familyId].ToList()[j];
                        if (para == null && para2 == null) {
                            paraStrs.Add("-");
                            continue;
                        }
                        if (para == para2) {
                            paraStrs.Add("一致");
                        }
                        else {
                            paraStrs.Add("不一致");
                        }
                    }
                    retDic.Add(familyId, paraStrs);
                }
            }

            return retDic;
        }

        /// <summary>
        /// 結果をExcelに書き込むために加工する
        /// </summary>
        /// <param name="conpareParams">結果のリスト</param>
        /// <returns>処理結果</returns>
        private bool SetExcelList(Workbook workbook, Worksheet worksheet, Dictionary<int, List<string>> conpareParams)
        {
            // 行数
            int rows = LstMappingTableNames.Count;

            // 列数
            int cols = conpareParams.Keys.Count;

            // 戻り値
            object[,] excelList = new object[rows, cols];

            int col = 0;
            int count = 1;
            foreach (int eID in conpareParams.Keys)
            {
                Utilities.SetStatusText(string.Format(Properties.Resources.STATUS_DEGITALCHECK_SUB_OUTPUT, count, conpareParams.Keys.Count));
                if (_progress.UpdateCurrentNumber((int)DEGITALCHECK_SUBTYPE.OUTPUT_VAL, conpareParams.Keys.Count, count) == false) {
                    return false;
                }
                int row = 0;

                foreach (string type in conpareParams[eID]) {
                    excelList[row, col] = type;
                    row++;
                }
                count++;
                col++;
            }

            try
            {
                Range range = worksheet.Cells[5, 3];
                range = range.get_Resize(rows, cols);
                range.Value = excelList;

                Range foundCell = range.Find("不一致",
                                             Type.Missing,
                                             Microsoft.Office.Interop.Excel.XlFindLookIn.xlValues,
                                             Microsoft.Office.Interop.Excel.XlLookAt.xlPart,
                                             Microsoft.Office.Interop.Excel.XlSearchOrder.xlByRows,
                                             Microsoft.Office.Interop.Excel.XlSearchDirection.xlNext,
                                             false,
                                             Type.Missing,
                                             Type.Missing);
                if (foundCell != null)
                {
                    string firstAddress = foundCell.Address;
                    while (foundCell != null) {
                        foundCell.Interior.ColorIndex = 6;

                        foundCell = range.FindNext(foundCell);

                        if (foundCell == null || foundCell.Address == firstAddress) {
                            break;
                        }
                    }
                }
                workbook.Save();
                workbook.Close();

                return true;
            }
            catch {
                return false;
            }
        }

        /// <summary>
        /// Excelを閉じる
        /// </summary>
        /// <param name="excelApp">ブック</param>
        /// <param name="workbook">ブック</param>
        /// <param name="workBooks">ブック</param>
        /// <returns>処理結果</returns>
        private void CloseExcel(Microsoft.Office.Interop.Excel.Application excelApp, Workbook workbook, Workbooks workBooks, Worksheet worksheet,  bool IsSave)
        {
            if (worksheet != null) {
                Marshal.ReleaseComObject(worksheet);
                System.Runtime.InteropServices.Marshal.ReleaseComObject(worksheet);
            }
            if (workbook != null) {
                Marshal.ReleaseComObject(workbook);
                System.Runtime.InteropServices.Marshal.ReleaseComObject(workbook);
            }
            if (workBooks != null) {
                Marshal.ReleaseComObject(workBooks);
                System.Runtime.InteropServices.Marshal.ReleaseComObject(workBooks);
            }

            // EXCELオブジェクトのガベージ コレクトを強制。
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();

            if (excelApp != null) {
                if (!IsSave) {
                    excelApp.Quit();
                }
                Marshal.ReleaseComObject(excelApp);
                System.Runtime.InteropServices.Marshal.ReleaseComObject(excelApp);
            }

            // Application オブジェクトのガベージ コレクトを強制。
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
        }
    }
}
