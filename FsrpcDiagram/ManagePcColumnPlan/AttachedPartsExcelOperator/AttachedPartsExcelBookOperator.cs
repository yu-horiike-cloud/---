using FsrpcDiagram.UI.ViewModel;
using FsrpcDiagram.Utils;
using FsrpcDiagram.Utils.ExcelCommon;
using Microsoft.Office.Interop.Excel;
using System;
using System.Collections.Generic;
using System.IO;

namespace FsrpcDiagram.ManagePcColumnPlan.AttachedPartsExcelOperator
{
	class AttachedPartsExcelBookOperator : BookManagerBase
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

				// 「先付部品」シートがあるか確認
				foreach (Worksheet sheet in _sheets)
				{
					if (sheet.Name == Properties.Resources.EXCEL_SHEET_ATTACHEDPARTS_NAME)
					{
						_sheetOperator = new AttachedPartsExcelSheetOperator(sheet);
						return true;
					}
				}

				// 「先付部品」シートがない→エラー
				Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_ATTACHEDPARTSEXCEL_SHEETNOTEXIST, parent);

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

		public List<AttachedPartModel> LoadAttachedPartsList(out List<int> errRowList)
		{
			return (_sheetOperator as AttachedPartsExcelSheetOperator).LoadAttachedPartsList(_relativeFolder, out errRowList);
		}

	}
}
