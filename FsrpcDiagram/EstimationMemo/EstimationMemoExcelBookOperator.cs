using FsrpcDiagram.Models;
using FsrpcDiagram.Utils;
using FsrpcDiagram.Utils.ExcelCommon;
using Microsoft.Office.Interop.Excel;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using static FsrpcProgress.ProgressConst;

namespace FsrpcDiagram.EstimationMemo
{
    class EstimationMemoExcelBookOperator : BookManagerBase
    {
        /// <summary>
        /// Excelファイルのフォルダ
        /// </summary>
        string _relativeFolder;

        public bool Open(string fileName, IntPtr parent)
        {
            _relativeFolder = Path.GetDirectoryName(fileName);
            try
            {
                OpenSheets(fileName);

                // 「NewSheet」シートがあるか確認
                foreach (Worksheet sheet in _sheets)
                {
                    if (sheet.Name == Properties.Resources.EXCEL_SHEET_ESTIMATIONMEMO_NAME)
                    {
                        _sheetOperator = new EstimationMemoExcelSheetOperator(sheet);
                        return true;
                    }
                }

                // 「NewSheet」シートがない→エラー
                Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_ESTIMATIONMEMOEXCEL_SHEETNOTEXIST, parent);

                Close(false);
                return false;
            }
            catch (Exception e)
            {
                Utilities.ShowExceptionMessage(e.Message);
                Close(false);
                return false;
            }
        }

        public bool ExportSheets(ProgressManager progress, List<EstimationMemoColumnModel> memos)
        {
            Worksheet templateSheet = _sheets[Properties.Resources.EXCEL_SHEET_ESTIMATIONMEMO_NAME];
            for (int i = 0; i < memos.Count; i++)
            {
                Utilities.SetStatusText(string.Format(Properties.Resources.STATUS_ESTIMATIONMEMOEXPORT_SUB_EXPORTESTIMATIONMEMO, i + 1, memos.Count));
                if (progress.UpdateCurrentNumber((int)ESTIMATIONMEMOEXPORT_SUBTYPE.EXPORT_ESTIMATIONMEMO, memos.Count, i + 1) == false)
                {
                    ReleaseObject(templateSheet);
                    return false;
                }

                EstimationMemoColumnModel memo = memos[i];
                Utilities.SetStatusText(string.Format(Properties.Resources.STATUS_CREATING_ESTIMATIONMEMOSHEET, i + 1, memos.Count));
                templateSheet.Copy(templateSheet);
                Worksheet sheet = _sheets[templateSheet.Index - 1];
                sheet.Name = memo.SheetName;
                var sheetOperator = new EstimationMemoExcelSheetOperator(sheet);
                sheetOperator.ExportSheet(memo);
                ReleaseObject(sheet);
            }
            _sheets[memos.First().SheetName].Activate();
            templateSheet.Visible = XlSheetVisibility.xlSheetHidden;
            ReleaseObject(templateSheet);
            return true;
        }
    }
}
