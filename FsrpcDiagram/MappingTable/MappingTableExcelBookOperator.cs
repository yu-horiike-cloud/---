using FsrpcDiagram.Utils;
using FsrpcDiagram.Utils.ExcelCommon;
using Microsoft.Office.Interop.Excel;
using System;
using System.Collections.Generic;
using System.IO;

namespace FsrpcDiagram.MappingTable
{
    class MappingTableExcelBookOperator : BookManagerBase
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

                // 「MappingTable」シートがあるか確認
                foreach (Worksheet sheet in _sheets)
                {
                    if (sheet.Name == Properties.Resources.EXCEL_SHEET_MAPPINGTABLE_NAME)
                    {
                        _sheetOperator = new MappingTableExcelSheetOperator(sheet);
                        return true;
                    }
                }

                // 「MappingTable」シートがない→エラー
                Utilities.ShowErrorMessage(string.Format(Properties.Resources.ERRMSG_MAPPINGTABLEEXCEL_SHEETNOTEXIST, Properties.Resources.EXCEL_SHEET_MAPPINGTABLE_NAME), parent);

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

        public void UpdateMappingTable(Dictionary<string, string> dicParams)
        {
            try
            {
                Worksheet sheet = _sheets[Properties.Resources.EXCEL_SHEET_MAPPINGTABLE_NAME];
                var sheetOperator = new MappingTableExcelSheetOperator(sheet);
                sheetOperator.UpdateMappingTable(dicParams);
                ReleaseObject(sheet);
                Close(false);
            }
            catch (Exception e)
            {
                Close(false);
            }
        }
    }
}
