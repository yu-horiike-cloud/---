using Microsoft.Office.Interop.Excel;

namespace FsrpcDiagram.Utils.ExcelCommon
{
    class BookManagerBase : ManageComObject
	{
		#region Excelオブジェクト
		protected Application _app;
		protected Workbooks _books;
		protected Workbook _book;
		protected Sheets _sheets;
		#endregion

		protected SheetManagerBase _sheetOperator;

		protected void OpenSheets(string fileName)
		{
			_app = new Application() { Visible = false, IgnoreRemoteRequests = true };

			// Bookを開く
			_books = _app.Workbooks;
			_book = _books.Open(fileName);

			// シートを開く
			_sheets = _book.Worksheets;
		}


		/// <summary>
		/// Excelファイル閉じる
		/// </summary>
		/// <param name="bSave"></param>
		public void Close(bool bSave)
		{
			if (_sheetOperator != null)
				_sheetOperator.DisposeSheet();

			if (_sheets == null &&
				_books == null &&
				_book == null &&
				_app == null)
				return;

			if (bSave)
				_book.Save();

			_book.Close();

			_app.IgnoreRemoteRequests = false;

			ReleaseObject((object)_sheets);
			ReleaseObject((object)_books);
			ReleaseObject((object)_book);

			_app.Application.Quit();
			_app.Quit();
			ReleaseObject((object)_app);
		}
	}
}
