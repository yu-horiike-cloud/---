using Microsoft.Office.Interop.Excel;
using System;
using System.Collections.Generic;

namespace FsrpcDiagram.Utils.ExcelCommon
{

    class SheetManagerBase : ManageComObject
	{
		string[] COLUMN_LETTERS =
		{
			"",
			"A",
			"B",
			"C",
			"D",
			"E",
			"F",
			"G",
			"H",
			"I",
			"J",
			"K",
			"L",
			"M",
			"N",
			"O",
			"P",
			"Q",
			"R",
			"S",
			"T",
			"U",
			"V",
			"W",
			"X",
			"Y",
			"Z",
			"AA",
			"AB",
			"AC",
			"AD",
			"AE",
			"AF",
			"AG",
			"AH",
			"AI",
			"AJ",
			"AK",
			"AL",
			"AM",
			"AN",
			"AO",
			"AP",
			"AQ",
			"AR",
			"AS",
			"AT",
			"AU",
			"AV",
			"AW",
			"AX",
			"AY",
			"AZ",

		};

		/// <summary>
		/// Excelシート
		/// </summary>
		protected Worksheet _worksheet;

		protected string _sheetName;

		/// <summary>
		/// コンストラクタ
		/// </summary>
		/// <param name="sheet"></param>
		public SheetManagerBase(Worksheet sheet)
		{
			_worksheet = sheet;
			_sheetName = sheet.Name;
		}

		public void InsertRowsWithCopyingFormula(int rowNo, int size)
		{
			Range srcRange = _worksheet.Rows[rowNo];

			object[,] vals = srcRange.Formula;

			for (int i = 0; i < size; i++)
			{
				try
				{
					srcRange.Insert(XlInsertShiftDirection.xlShiftDown);
					Range insertRange = _worksheet.Rows[rowNo + i];
					SetFormulas(vals, rowNo + i, 1);

					ReleaseObject((object)insertRange);
				}
				catch (Exception e)
				{
					Utilities.ShowExceptionMessage(e.Message, Utilities.GetMainWindowHandle());
				}
			}
			ReleaseObject((object)srcRange);
		}

		public void InsertRows(int rowNo, int size)
		{
			Range range = GetRange(rowNo, 1, rowNo + size - 1, GetLastUsedColumn());

			range.Insert(XlInsertShiftDirection.xlShiftDown);

			ReleaseObject((object)range);
		}

		/// <summary>
		/// 指定セルに値設定
		/// </summary>
		/// <param name="val"></param>
		/// <param name="rowNo"></param>
		/// <param name="columnNo"></param>
		/// <returns></returns>
		protected bool SetValue(object val, int rowNo, int columnNo)
		{
			(_worksheet.Cells[rowNo, columnNo] as Range).Value = val;
			return true;
		}

		protected bool SetValues(object[] vals, int rowNo, int startColumnNo)
		{
			Range range = GetRange(rowNo, startColumnNo, rowNo, startColumnNo + vals.Length - 1);
			range.Value = vals;
			ReleaseObject((object)range);
			return true;

		}

		/// <summary>
		/// 指定セルから指定サイズ分値設定
		/// </summary>
		/// <param name="vals"></param>
		/// <param name="startRowNo"></param>
		/// <param name="startColumnNo"></param>
		/// <returns></returns>
		protected bool SetValues(object[,] vals, int startRowNo, int startColumnNo)
		{
			Range range = GetRange(startRowNo, startColumnNo, startRowNo + vals.GetLength(0) - 1, startColumnNo + vals.GetLength(1) - 1);
			range.Value = vals;
			ReleaseObject((object)range);
			return true;
		}

		/// <summary>
		/// 指定セルに計算式設定
		/// </summary>
		/// <param name="val"></param>
		/// <param name="rowNo"></param>
		/// <param name="columnNo"></param>
		/// <returns></returns>
		protected bool SetFormula(object val, int rowNo, int columnNo)
		{
			(_worksheet.Cells[rowNo, columnNo] as Range).Formula = val;
			return true;
		}

		/// <summary>
		/// 指定セルから指定サイズ分計算式設定
		/// </summary>
		/// <param name="vals"></param>
		/// <param name="startRowNo"></param>
		/// <param name="startColumnNo"></param>
		/// <returns></returns>
		protected bool SetFormulas(object[,] vals, int startRowNo, int startColumnNo)
		{
			Range range = GetRange(startRowNo, startColumnNo, startRowNo + vals.GetLength(0) - 1, startColumnNo + vals.GetLength(1) - 1);
			range.Formula = vals;
			ReleaseObject((object)range);
			return true;
		}

		/// <summary>
		/// 指定セルから値取得
		/// </summary>
		/// <param name="rowNo"></param>
		/// <param name="columnNo"></param>
		/// <returns></returns>
		protected string GetValue(int rowNo, int columnNo)
		{
			Range range = _worksheet.Cells[rowNo, columnNo];
			object val = range.Value;

			ReleaseObject((object)range);

			return ConvertToString(val);
		}

		/// <summary>
		/// 指定セルからdouble値取得
		/// </summary>
		/// <param name="rowNo"></param>
		/// <param name="columnNo"></param>
		/// <returns></returns>
		protected double GetValueAsDouble(int rowNo, int columnNo)
		{
			Range range = _worksheet.Cells[rowNo, columnNo];
			object val = range.Value;

			ReleaseObject((object)range);

			return ConvertToDouble(val);
		}

		/// <summary>
		/// 指定セルから指定サイズ分値取得
		/// vals[1,1]からスタート
		/// </summary>
		/// <param name="startRowNo"></param>
		/// <param name="startColumnNo"></param>
		/// <param name="endRowNo"></param>
		/// <param name="endColumnNo"></param>
		/// <returns></returns>
		protected object[,] GetValues(int startRowNo, int startColumnNo, int endRowNo, int endColumnNo)
		{
			Range range = _worksheet.Range[_worksheet.Cells[startRowNo, startColumnNo], _worksheet.Cells[endRowNo, endColumnNo]];
			object[,] vals = range.Value;

			ReleaseObject((object)range);

			return vals;
		}

		/// <summary>
		/// 指定セルから指定サイズ分string値取得
		/// sVals[0,0]からスタート
		/// </summary>
		/// <param name="startRowNo"></param>
		/// <param name="startColumnNo"></param>
		/// <param name="endRowNo"></param>
		/// <param name="endColumnNo"></param>
		/// <returns></returns>
		protected string[,] GetValuesAsString(int startRowNo, int startColumnNo, int endRowNo, int endColumnNo)
		{
			object[,] vals = GetValues(startRowNo, startColumnNo, endRowNo, endColumnNo);

			// stringに変換
			string[,] sVals = new string[vals.GetLength(0), vals.GetLength(1)];

			for (int i = 0; i < vals.GetLength(0); i++)
			{
				for (int j = 0; j < vals.GetLength(1); j++)
				{
					sVals[i, j] = ConvertToString(vals[i + 1, j + 1]);
				}
			}

			return sVals;
		}

		/// <summary>
		/// 指定セルから指定サイズ分double値取得
		/// dVals[1,1]からスタート
		/// </summary>
		/// <param name="startRowNo"></param>
		/// <param name="startColumnNo"></param>
		/// <param name="endRowNo"></param>
		/// <param name="endColumnNo"></param>
		/// <returns></returns>
		protected double[,] GetValuesAsDouble(int startRowNo, int startColumnNo, int endRowNo, int endColumnNo)
		{
			object[,] vals = GetValues(startRowNo, startColumnNo, endRowNo, endColumnNo);

			// doubleに変換
			double[,] dVals = new double[vals.GetLength(0), vals.GetLength(1)];

			for (int i = 0; i < vals.GetLength(0); i++)
			{
				for (int j = 0; j < vals.GetLength(1); j++)
				{
					dVals[i, j] = ConvertToDouble(vals[i + 1, j + 1]);
				}
			}

			return dVals;
		}

		protected object[,] GetFormulas(int startRowNo, int startColumnNo, int endRowNo, int endColumnNo)
		{
			Range range = _worksheet.Range[_worksheet.Cells[startRowNo, startColumnNo], _worksheet.Cells[endRowNo, endColumnNo]];
			object[,] formulas = range.Formula;

			ReleaseObject((object)range);

			return formulas;
		}

		/// <summary>
		/// stringに変換
		/// </summary>
		/// <param name="val"></param>
		/// <returns></returns>
		string ConvertToString(object val)
		{
			if (val == null)
				return string.Empty;
			else if (val.GetType() == typeof(string))
				return val as string;
			else
				return val.ToString();
		}

		/// <summary>
		/// doubleに変換
		/// </summary>
		/// <param name="val"></param>
		/// <returns></returns>
		double ConvertToDouble(object val)
		{
			if (val == null)
				return double.NaN;
			else if (val.GetType() == typeof(double))
				return (double)val;
			else if (val.GetType() == typeof(string))
			{
				double dVal;
				if (double.TryParse(val as string, out dVal))
					return dVal;
			}
			return double.NaN;
		}

		/// <summary>
		/// 指定行から下を初期化
		/// </summary>
		/// <param name="startRow"></param>
		protected void InitializeSheet(int startRow = 1)
		{
			if (_worksheet.UsedRange == null)
				return;

			Range rangeToDelete = GetRange(startRow, 1, GetLastUsedRow(), GetLastUsedColumn());
			rangeToDelete.Delete();

			ReleaseObject(rangeToDelete);
		}

		/// <summary>
		/// 使用中最後の行数取得
		/// ※1行目が使用中前提
		/// </summary>
		/// <returns></returns>
		protected int GetLastUsedRow()
		{
			Range used = _worksheet.UsedRange;
			int cnt = used.Rows.Count;
			ReleaseObject((object)used);
			return cnt;
		}

		/// <summary>
		/// 使用中最後の列数取得
		/// </summary>
		/// <returns></returns>
		protected int GetLastUsedColumn()
		{
			Range used = _worksheet.UsedRange;
			int cnt = used.Columns.Count;
			ReleaseObject((object)used);
			return cnt;
		}

		/// <summary>
		/// セルマージ
		/// </summary>
		/// <param name="startRow"></param>
		/// <param name="endRow"></param>
		/// <param name="column"></param>
		protected void MergeRowsAtColumn(int startRow, int endRow, int column)
		{
			Range range = GetRange(startRow, column, endRow, column);
			range.Merge();

			ReleaseObject((object)range);
		}

		protected void MergeColumnsAtRow(int row, int startColumn, int endColumn)
		{
			Range range = GetRange(row, startColumn, row, endColumn);
			range.Merge();

			ReleaseObject((object)range);
		}

		/// <summary>
		/// 行削除
		/// </summary>
		/// <param name="startRow"></param>
		/// <param name="endRow"></param>
		/// <returns>削除行数</returns>
		protected int DeleteRows(int startRow, int endRow = -1)
		{
			Range range = GetRange(startRow, 1, (endRow == -1) ? GetLastUsedRow() : endRow, GetLastUsedColumn());
			int cnt = range.Rows.Count;
			range.Delete(XlDeleteShiftDirection.xlShiftUp);
			ReleaseObject(range);
			return cnt;
		}

		/// <summary>
		/// 枠線設定
		/// </summary>
		/// <param name="startRow"></param>
		/// <param name="startColumn"></param>
		/// <param name="endRow"></param>
		/// <param name="endColumn"></param>
		protected void SetBorderLine(int startRow, int startColumn, int endRow, int endColumn, bool bTop = true, bool bDoulbeLineAtBottom = false)
		{
			Range range = GetRange(startRow, startColumn, endRow, endColumn);
			Borders borders = range.Borders;

			borders[XlBordersIndex.xlEdgeLeft].LineStyle = XlLineStyle.xlContinuous;
			borders[XlBordersIndex.xlEdgeRight].LineStyle = XlLineStyle.xlContinuous;
			if (bTop)
				borders[XlBordersIndex.xlEdgeTop].LineStyle = XlLineStyle.xlContinuous;

			if (bDoulbeLineAtBottom)
				borders[XlBordersIndex.xlEdgeBottom].LineStyle = XlLineStyle.xlDouble;
			else
				borders[XlBordersIndex.xlEdgeBottom].LineStyle = XlLineStyle.xlContinuous;

			borders[XlBordersIndex.xlInsideHorizontal].LineStyle = XlLineStyle.xlContinuous;
			borders[XlBordersIndex.xlInsideVertical].LineStyle = XlLineStyle.xlContinuous;

			//borders.Color = Color.black;

			ReleaseObject(range);
			ReleaseObject(borders);
		}

		/// <summary>
		/// 斜め線設定
		/// </summary>
		/// <param name="startRow"></param>
		/// <param name="startColumn"></param>
		/// <param name="endRow"></param>
		/// <param name="endColumn"></param>
		protected void SetDiagonalLine(int startRow, int startColumn, int endRow, int endColumn)
		{
			Range range = GetRange(startRow, startColumn, endRow, endColumn);
			Borders borders = range.Borders;

			borders[XlBordersIndex.xlDiagonalUp].LineStyle = XlLineStyle.xlContinuous;
			//borders.Color = Color.black;

			ReleaseObject(range);
			ReleaseObject(borders);

		}

		/// <summary>
		/// 指定行下に二重線設定
		/// </summary>
		/// <param name="row"></param>
		/// <param name="startColumn"></param>
		/// <param name="endColumn"></param>
		protected void SetDoubleLineUnderRow(int row, int startColumn, int endColumn)
		{
			Range range = GetRange(row, startColumn, row, endColumn);
			Borders borders = range.Borders;

			borders[XlBordersIndex.xlEdgeBottom].LineStyle = XlLineStyle.xlDouble;
			//borders.Color = Color.black;

			ReleaseObject(range);
			ReleaseObject(borders);
		}

		/// <summary>
		/// ボールド設定
		/// </summary>
		/// <param name="startRow"></param>
		/// <param name="startColumn"></param>
		/// <param name="endRow"></param>
		/// <param name="endColumn"></param>
		protected void SetBold(int startRow, int startColumn, int endRow, int endColumn)
		{
			Range range = GetRange(startRow, startColumn, endRow, endColumn);
			range.Font.Bold = true;

			ReleaseObject(range);
		}

		/// <summary>
		/// カラム幅調整
		/// </summary>
		/// <param name="startColumn"></param>
		/// <param name="endColumn"></param>
		protected void AdjustColumnWidth(int startColumn, int endColumn)
		{
			Range range = GetRange(1, startColumn, GetLastUsedRow(), endColumn);
			range.Columns.AutoFit();

			ReleaseObject(range);
		}

		protected void HideRows(int startRow, int endRow)
		{
			Range range = GetRange(startRow, 1, endRow, GetLastUsedColumn());
			range.EntireRow.Hidden = true;

			ReleaseObject(range);
		}

		protected void ShowRows(int startRow, int endRow)
		{
			Range range = GetRange(startRow, 1, endRow, GetLastUsedColumn());
			range.EntireRow.Hidden = false;

			ReleaseObject(range);
		}

		protected void HorizontalAlignment(int startRow, int startColumn, int endRow, int endColumn, XlHAlign val)
		{
			Range range = GetRange(startRow, startColumn, endRow, endColumn);
			range.HorizontalAlignment = val;

			ReleaseObject(range);
		}

		protected void UpdatePrintArea(int startRow, int startColumn, int endRow, int endColumn)
		{
			Range range = GetRange(startRow, startColumn, endRow, endColumn);
			_worksheet.PageSetup.PrintArea = range.Address;

			ReleaseObject(range);
		}

		/// <summary>
		/// 範囲取得
		/// </summary>
		/// <param name="startRow"></param>
		/// <param name="startColumn"></param>
		/// <param name="endRow"></param>
		/// <param name="endColumn"></param>
		/// <returns></returns>
		protected Range GetRange(int startRow, int startColumn, int endRow, int endColumn)
		{
			return _worksheet.Range[_worksheet.Cells[startRow, startColumn], _worksheet.Cells[endRow, endColumn]];
		}

		/// <summary>
		/// セルアドレス取得
		/// </summary>
		/// <param name="row"></param>
		/// <param name="column"></param>
		/// <returns></returns>
		protected string GetCellAddress(int row, int column)
		{
			return COLUMN_LETTERS[column] + row.ToString();
		}

		/// <summary>
		/// セル参照文字列取得
		/// </summary>
		/// <param name="row"></param>
		/// <param name="column"></param>
		/// <returns></returns>
		protected string GetReferCellFormula(int row, int column)
		{
			return "=" + GetCellAddress(row, column);
		}

		/// <summary>
		/// セルアドレス取得(シート名込み)
		/// </summary>
		/// <param name="sheetName"></param>
		/// <param name="row"></param>
		/// <param name="column"></param>
		/// <returns></returns>
		protected string GetCellAddress(string sheetName, int row, int column)
		{
			return "\'" + sheetName + "\'" + "!" + COLUMN_LETTERS[column] + row.ToString();
		}

		/// <summary>
		/// セル参照文字列取得(シート名込み)
		/// </summary>
		/// <param name="sheetName"></param>
		/// <param name="row"></param>
		/// <param name="column"></param>
		/// <returns></returns>
		protected string GetReferCellFormula(string sheetName, int row, int column)
		{
			return "=" + GetCellAddress(sheetName, row, column);
		}

		protected List<string> GetCellAddressList(int row, int startColumn, int endColumn)
		{
			List<string> addressList = new List<string>();

			for (int i = startColumn; i <= endColumn; i++)
			{
				addressList.Add(GetCellAddress(_sheetName, row, i));
			}
			return addressList;
		}

		/// <summary>
		/// SUM公式生成
		/// </summary>
		/// <param name="startRow"></param>
		/// <param name="endRow"></param>
		/// <param name="column"></param>
		/// <returns></returns>
		protected string CreateSumFormula(int startRow, int endRow, int column)
		{
			return "SUM(" + GetCellAddress(startRow, column) + ":" + GetCellAddress(endRow, column) + ")";
		}

		public void DisposeSheet()
		{
			ReleaseObject(_worksheet);
		}

	}
}
