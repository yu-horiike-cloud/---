using Autodesk.Revit.DB;
using Autodesk.Revit.UI;

using FsrpcDiagram.ExtensibleStorage;
using FsrpcDiagram.Models;
using FsrpcDiagram.UI.ViewModel;
using FsrpcDiagram.Utils;

using System.Collections.Generic;

using WINDLG = Microsoft.WindowsAPICodePack.Dialogs;

namespace FsrpcDiagram.JointCheck.EventHandler
{
	/// <summary>
	/// イベントを受信すると、下端高さ更新を行う
	/// </summary>
	public class SetBottomOffsetEventHandler : IExternalEventHandler
    {
        UIApplication _uiapp;
        UIDocument _uidoc;
        Document _doc;

        string _docPath;

        /// <summary>
        /// パラメータを設定
        /// </summary>
        /// <param name="docPath"></param>
        public void SetParam(string docPath)
        {
            _docPath = docPath;
        }

		/// <summary>
		/// イベントを受信すると、下端高さ更新を行う
		/// </summary>
		/// <param name="uiapp"></param>
		public void Execute(UIApplication uiapp)
        {
            this._uiapp = uiapp;
            this._uidoc = this._uiapp.ActiveUIDocument;

            // UIドキュメントがないかチェック
            if (this._uidoc != null)
            {
                this._doc = this._uidoc.Document;

                if (!this._docPath.Equals(this._doc.PathName))
                {
                    this._uiapp.OpenAndActivateDocument(this._docPath);
                    this._uidoc = this._uiapp.ActiveUIDocument;
                    this._doc = this._uidoc.Document;
                }
            }

            // 情報保存
            FsrpcColumnData fsrpcColumnData = App.thisApp.FsrpcColumnData;
			JointCheckViewModel jvm = App.thisApp._jointCheckPanel.DataContext as JointCheckViewModel;
			List<JointCheckColumnViewModel> lst_Cols = jvm.JointCheckColumnList.FindAll(x => !x.IsBottomOffsetSameToDefault);

            if (lst_Cols != null && lst_Cols.Count > 0)
            {
#if DEBUG
                LogUtility log = new LogUtility(FileManager.GetInstallFolderPath()
                    , string.Format(LogUtility.FILENAME_FORMAT, nameof(FsrpcDiagram), System.DateTime.Now.ToString(LogUtility.FILENAME_DATE_FORMAT))
                    , LogUtility.DAYS_LIMIT);
#endif
                foreach (JointCheckColumnViewModel item in lst_Cols)
                {
                    try
                    {
                        Element element = this._doc.GetElement(item.ColumnId);
                        ColumnConvertModel col = fsrpcColumnData.GetColumnData(this._doc, element);

                        if (col != null && col.BaseModel != null &&
                            ConvertUtilities.FeetToMilli(col.BaseModel.ColumnBaselevelOffset) != item.Bottom)
                        {
                            col.BaseModel.ColumnBaselevelOffset = ConvertUtilities.MilliToFeet(item.Bottom);
                            fsrpcColumnData.SetColumnData(this._doc, element, col);
#if DEBUG
                            log.WriteLog(string.Format("構造柱(ID={0})の変換情報({1})を設定します。", element.Id, col.ToString()));
#endif
                        }
                    }
                    catch (System.Exception)
                    {
                        // メッセージを表示
                        Utilities.ShowMessage(
                            Properties.Resources.MSG_TITLE_INFO,
							Properties.Resources.ERRMSG_JOINCHECK_UPDATE_COLUMN_BASELEVELOFFSET,
                            WINDLG.TaskDialogStandardButtons.Ok,
                            WINDLG.TaskDialogStandardIcon.Error);
                        return;
                    }
                }

				foreach (JointCheckColumnViewModel item in jvm.JointCheckColumnList)
				{
					item.OldOffset = item.Bottom;
				}

				App.thisApp._jointCheckPanel.DataContext = jvm;
			}

            // メッセージを表示
            Utilities.ShowMessage(
                Properties.Resources.MSG_TITLE_INFO,
				Properties.Resources.MSG_JOINCHECK_UPDATE_COLUMN_BASELEVELOFFSET_FINISH,
                WINDLG.TaskDialogStandardButtons.Ok,
                WINDLG.TaskDialogStandardIcon.Information);
		}

        public string GetName()
        {
            return nameof(SetBottomOffsetEventHandler);
        }
    }
}
