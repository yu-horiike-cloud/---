using FsrpcDiagram.UI.ViewModel;
using FsrpcDiagram.Utils.ExcelCommon;
using Microsoft.Office.Interop.Excel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FsrpcDiagram.ProjectSetting.MarkExcelOperator
{
	class MarkExcelBookOperator : BookManagerBase
	{
		public bool Open(string fileName, IntPtr parent)
		{
			try
			{
				OpenSheets(fileName);

				// 「符号」シートがあるか確認
				foreach (Worksheet sheet in _sheets)
				{
					if (sheet.Name == Properties.Resources.EXCEL_SHEET_NAME)
					{
						_sheetOperator = new MarkExcelSheetOperator(sheet);
						return true;
					}
				}

				// 「符号」シートがない→エラー
				Utils.Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_LOADEXCEL_SHEETNOTEXIST, parent);

				Close(false);
				return false;
			}
			catch(Exception e)
			{
				Utils.Utilities.ShowExceptionMessage(e.Message);
				Close(false);
				return false;
			}
		}

		/// <summary>
		/// 符号情報読み込み
		/// </summary>
		/// <param name="common"></param>
		/// <param name="errMarkList"></param>
		/// <returns></returns>
		public List<MarkSettingModel> LoadMarkSettingList(CommonSettingModel common, out List<string> errMarkList)
		{
			return (_sheetOperator as MarkExcelSheetOperator).LoadMarkSettingList(common, out errMarkList);		
		}
	}
}
