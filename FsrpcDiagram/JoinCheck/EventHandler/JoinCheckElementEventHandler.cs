using Autodesk.Revit.DB;
using Autodesk.Revit.UI;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Controls;

namespace FsrpcDiagram.JointCheck.EventHandler
{
	/// <summary>
	/// 柱に取り付く梁を、Revitビュー上で選択状態にします
	/// </summary>
	public class JoinCheckElementEventHandler : IExternalEventHandler
	{
        UIApplication _uiapp;
        UIDocument _uidoc;
        Document _doc;

        List<ElementId> _elementIds;
        DataGrid _dataGrid;
		string _docPath;

		/// <summary>
		/// パラメータを設定
		/// </summary>
		/// <param name="elementIds"></param>
		/// <param name="dataGrid"></param>
		public void SetParam(List<ElementId> elementIds, DataGrid dataGrid, string docPath)
		{
			_elementIds = elementIds;
			_dataGrid = dataGrid;
			_docPath = docPath;
		}

		/// <summary>
		/// イベントを受信すると、指定した柱に取り付く梁が選択される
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

				// ビューリスト取得
				List<View3D> all3DViews = new FilteredElementCollector(this._doc).OfClass(typeof(View3D)).Cast<View3D>().ToList();

				foreach (View3D view in all3DViews)
				{
					// 3Dビューの場合、
					if (!view.IsTemplate && view.Name.Equals("{3D}"))
					{
						// 3Dビュー切り替え
						if (!this._uidoc.ActiveView.Name.Equals(view.Name))
						{
							this._uidoc.ActiveView = view;
						}

						// 指定した柱を設定
						this._uidoc.Selection.SetElementIds(this._elementIds);
						this._uidoc.RefreshActiveView();
						this._dataGrid.Focus();
						return;
					}
				}
			}
		}

		public string GetName()
		{
			return nameof(JoinCheckElementEventHandler);
		}
	}
}
