using FsrpcDiagram.Utils.ExcelCommon;
using Microsoft.Office.Interop.Excel;
using System.Collections.Generic;

namespace FsrpcDiagram.MappingTable
{
    class MappingTableExcelSheetOperator : SheetManagerBase
    {
        const int END_ROW = 56;
        const int TARGETROW_COL_NO = 3;
        const int KEY_COL_NO = 5;
        const int VALUE_COL_NO = 6;
        string TARGET_ROW = "〇";
        public MappingTableExcelSheetOperator(Worksheet sheet) : base(sheet)
        {
        }

        public void UpdateMappingTable(Dictionary<string, string> dicParams)
        {
            object[,] data = GetValues(1, 1, END_ROW, VALUE_COL_NO);
            for (int i = 1; i <= END_ROW; i++)
            {
                if (data[i, TARGETROW_COL_NO] == null || data[i, TARGETROW_COL_NO].ToString() != TARGET_ROW)
                    continue;
                string key = data[i, KEY_COL_NO].ToString().Trim();
                string val = data[i, VALUE_COL_NO].ToString().Trim();
                if (dicParams.ContainsKey(key))
                    dicParams[key] = val;
            }
        }
    }
}
