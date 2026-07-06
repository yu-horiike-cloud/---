using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using FsrpcDiagram.ManagePcColumnPlan.EventHandler;
using FsrpcDiagram.Models;
using FsrpcDiagram.UI.EditAttchedPartsDlgCtrl;
using FsrpcDiagram.UI.ViewModel;
using FsrpcDiagram.Utils;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using WINDLG = Microsoft.WindowsAPICodePack.Dialogs;

namespace FsrpcDiagram.UI
{
	/// <summary>
	/// EditAttachedPartsDlg.xaml の相互作用ロジック
	/// </summary>
	public partial class EditAttachedPartsDlg : Window
	{
		readonly string DATAGRID_SCROLLVIEWER_NAME = "DG_ScrollViewer";

		public enum GRIDCOLUMN_COLUMN
		{
			MARK = 0,
			PCCOLUMNPLANID,
			GRIDLOCATION,
			CONCRETELENGTH,
			BASELEVELOFFSET,
			TOPLEVELOFFSET,
			CASTDIRECTION,

			CORNER_RIGHTTOP,
			CORNER_RIGHTBOTTOM,
			CORNER_LEFTTOP,
			CORNER_LEFTBOTTOM,
			CORNER_HEIGHT,
			CORNER_BOTTOMHEIGHT,
		};

		public enum DLG_CTRL_TYPE
		{
			NEW_INSERT,
			NEW_CONDUCTOR,
			EDIT_INSERT,
			EDIT_CONDUCTOR,
			EDIT_CORNERGUARD,
		}

		/// <summary>
		/// 呼び出し元の親
		/// </summary>
		EditAttachedPartsEventHandler _parent;
		
		public List<ElementId> SelectedIds;

		Document _doc;
		UIDocument _uidoc;

		/// <summary>
		/// プロジェクトのコーナーガード下端からの高さ
		/// mm
		/// </summary>
		double _cornerBottomHeightDefault;

		PreviewControl _viewPreviewControl;


		// 新規配置タブ
		EditInsertCtrl _newInsertCtrl;
		EditConductorCtrl _newConductorCtrl;

		// 編集タブ
		EditInsertCtrl _editInsertCtrl;
		EditConductorCtrl _editConductorCtrl;
		EditCornerguardCtrl _editCornerguardCtrl;

		public OperationFlagModel OpFlag;
		

		public EditAttachedPartsDlg(EditAttachedPartsEventHandler parent, UIDocument uidoc, EditAttachedPartsDlgViewModel vm, OperationFlagModel opFlag)
		{
			InitializeComponent();
			_parent = parent;
			_uidoc = uidoc;
			_doc = _uidoc.Document;
			this.DataContext = vm;

			_cornerBottomHeightDefault = App.thisApp.FsrpcConstructionData.GetCommonSetting(_doc).CornerGuardBottom;
 

			OpFlag = opFlag;

			// コントロール追加

			// 新規配置　インサート
			_newInsertCtrl = new EditInsertCtrl(this, _doc, DLG_CTRL_TYPE.NEW_INSERT);
			_newInsertCtrl.DataContext = vm.NewAttahedPartsData.EditInsertData;
			gridNewInsertLocation.Children.Add(_newInsertCtrl);

			// 新規配置　避雷導体用電線
			_newConductorCtrl = new EditConductorCtrl(this, _doc, DLG_CTRL_TYPE.NEW_CONDUCTOR, vm.NewAttahedPartsData.ConductorList.First());
			_newConductorCtrl.DataContext = vm.NewAttahedPartsData.EditConductorData;
			gridNewConductorLocation.Children.Add(_newConductorCtrl);

			// 編集　インサート
			_editInsertCtrl = new EditInsertCtrl(this, _doc, DLG_CTRL_TYPE.EDIT_INSERT);
			_editInsertCtrl.DataContext = vm.EditAttachedPartsData.EditInsertData;
			gridEditInsertLocation.Children.Add(_editInsertCtrl);

			// 編集　避雷導体用電線
			_editConductorCtrl = new EditConductorCtrl(this, _doc, DLG_CTRL_TYPE.EDIT_CONDUCTOR, vm.NewAttahedPartsData.ConductorList.First());
			_editConductorCtrl.DataContext = vm.EditAttachedPartsData.EditConductorData;
			gridEditConductorLocation.Children.Add(_editConductorCtrl);

			// 編集　コーナーガード
			_editCornerguardCtrl = new EditCornerguardCtrl(this, _doc, DLG_CTRL_TYPE.EDIT_CORNERGUARD);
			_editCornerguardCtrl.DataContext = vm.EditAttachedPartsData.EditCornerguardData;
			gridEditCornerguardLocation.Children.Add(_editCornerguardCtrl);
		}

		/// <summary>
		/// ビューで選択ボタン押下
		/// </summary>
		/// <param name="sender"></param>
		/// <param name="e"></param>
		private void BtnSelectColumnOnView_Click(object sender, RoutedEventArgs e)
		{
			viewGrid.Children.Clear();

			EditAttachedPartsDlgViewModel vm = this.DataContext as EditAttachedPartsDlgViewModel;

			//_isSelecting = true;
			_parent.SelectColumns(this, vm.SelectedLevelId);
			//_isSelecting = false;
		}

		/// <summary>
		/// 表示・非表示変更イベント
		/// </summary>
		/// <param name="sender"></param>
		/// <param name="e"></param>
		private void Window_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
		{
			if (Visibility == System.Windows.Visibility.Visible)
			{
				EditAttachedPartsDlgViewModel vm = this.DataContext as EditAttachedPartsDlgViewModel;
				if (vm.ViewDic.ContainsKey(_doc.ActiveView.Id))
				{
					comboViewName.SelectedValue = _doc.ActiveView.Id;
				}
				else if (comboViewName.SelectedValue == null)
				{
					comboViewName.SelectedValue = vm.ViewDic.FirstOrDefault().Key;
				}
				UpdatePreviewControl(comboViewName.SelectedValue as ElementId);

				// 柱リストの選択状態を更新
				UpdateColumnGridSelection();

			}
		}

		void UpdatePreviewControl(ElementId viewId)
		{
			viewGrid.Children.Clear();

			if (_viewPreviewControl != null)
				_viewPreviewControl.Dispose();

			_viewPreviewControl = new PreviewControl(_doc, viewId);

			viewGrid.Children.Add(_viewPreviewControl);


			if (_uidoc.ActiveView.Id != viewId)
			{
				_uidoc.ActiveView = _doc.GetElement(viewId) as View;
			}
		}

		void UpdateColumnGridSelection()
		{
			gridColumn.SelectedItems.Clear();

			// ビュー上で選択中の要素ID取得
			//List<ElementId> ids = _uidoc.Selection.GetElementIds().ToList();

			EditAttachedPartsDlgViewModel vm = this.DataContext as EditAttachedPartsDlgViewModel;

			List<EditAttachedPartsColumnViewModel> selectList = vm.ColumnDic[vm.SelectedLevelId].FindAll(x => SelectedIds.FindIndex(y => x.Column.Id == y) >= 0);

			foreach (EditAttachedPartsColumnViewModel columnData in selectList)
			{
				gridColumn.SelectedItems.Add(columnData);
			}
			// 編集タブのインサート情報更新
			UpdateEditAttachedParts();
		}

		/// <summary>
		/// 閉じるボタン押下
		/// </summary>
		/// <param name="sender"></param>
		/// <param name="e"></param>
		private void BtnClose_Click(object sender, RoutedEventArgs e)
		{
			this.Close();
		}

		/// <summary>
		/// ビュー選択コンボボックス変更イベント
		/// </summary>
		/// <param name="sender"></param>
		/// <param name="e"></param>
		private void ComboViewName_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
		{
			ElementId id = comboViewName.SelectedValue as ElementId;
			if (id == null)
				return;
			UpdatePreviewControl(id);
		}

		/// <summary>
		/// 構造柱リストの選択変更イベント
		/// </summary>
		/// <param name="sender"></param>
		/// <param name="e"></param>
		private void GridColumn_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
		{
			List<ElementId> ids = new List<ElementId>();

			foreach (EditAttachedPartsColumnViewModel item in gridColumn.SelectedItems)
			{
				ids.Add(item.Column.Id);
			}

			_uidoc.Selection.SetElementIds(ids);

			// 編集タブの先付部品情報更新
			UpdateEditAttachedParts();
		}



		#region 編集タブ

		/// <summary>
		/// 配置済み先付部品情報更新
		/// </summary>
		public void UpdateEditAttachedParts()
		{
			EditAttachedPartsDlgViewModel vm = this.DataContext as EditAttachedPartsDlgViewModel;
			UpdateEditInsertList(vm);

			UpdateEditConductorList(vm);
			UpdateEditConductorData();

			UpdateEditCornerguard(vm);
		}

		/// <summary>
		/// 配置済みインサートリスト更新
		/// </summary>
		/// <param name="vm"></param>
		public void UpdateEditInsertList(EditAttachedPartsDlgViewModel vm)
		{
			List<EditInsertViewModel> list = new List<EditInsertViewModel>();

			// 選択中柱取得
			List<EditAttachedPartsColumnViewModel> columnList = gridColumn.SelectedItems.Cast<EditAttachedPartsColumnViewModel>().ToList();
			if (columnList == null || columnList.Count == 0)
			{
				vm.EditAttachedPartsData.EditInsertDataList = list;
				return;
			}
			// 最初の選択柱のインサート情報取得
			List<EditInsertViewModel> firstColumnInsertList = columnList.First().PlacedInsertDataList;

			// 選択中柱が1つならすべて表示
			if (columnList.Count == 1)
			{
				firstColumnInsertList.ForEach(x => list.Add(x));
			}
			else
			{
				// 1つ目と他の柱すべてが同じ情報を持っているか
				foreach (EditInsertViewModel insertData in firstColumnInsertList)
				{
					bool bAllSame = true;
					for (int i = 1; i < columnList.Count; i++)
					{
						if (columnList[i].PlacedInsertDataList.FindIndex(x => x.IsSame(insertData)) < 0)
						{
							bAllSame = false;
							break;
						}
					}

					if (bAllSame)
						list.Add(insertData);
				}
			}

			vm.EditAttachedPartsData.EditInsertDataList = list;
		}

		/// <summary>
		/// 配置済み避雷導体用電線情報更新
		/// </summary>
		/// <param name="vm"></param>
		public void UpdateEditConductorList(EditAttachedPartsDlgViewModel vm)
		{
			List<EditConductorViewModel> list = new List<EditConductorViewModel>();

			// 選択中柱取得
			List<EditAttachedPartsColumnViewModel> columnList = gridColumn.SelectedItems.Cast<EditAttachedPartsColumnViewModel>().ToList();
			if (columnList == null || columnList.Count == 0)
			{
				vm.EditAttachedPartsData.EditConductorDataList = list;				
				return;
			}
			// 最初の選択柱のインサート情報取得
			EditConductorViewModel firstColumnConductorData = columnList.First().PlacedConductorData;
			if (firstColumnConductorData == null)
			{
				vm.EditAttachedPartsData.EditConductorDataList = list;
				return;
			}

			// 選択中柱が1つならそれを表示
			if (columnList.Count == 1)
			{
				list.Add(firstColumnConductorData);
			}
			else
			{
				// 1つ目と他の柱すべてが同じ情報を持っているか
				bool bAllSame = true;
				for (int i = 1; i < columnList.Count; i++)
				{
					if (columnList[i].PlacedConductorData == null ||
						!columnList[i].PlacedConductorData.IsSame(firstColumnConductorData))
					{
						bAllSame = false;
						break;
					}
				}
				if (bAllSame)
					list.Add(firstColumnConductorData);				
			}

			vm.EditAttachedPartsData.EditConductorDataList = list;

		}


		/// <summary>
		/// コーナーガード下端高さの情報更新
		/// </summary>
		/// <param name="vm"></param>
		public void UpdateEditCornerguard(EditAttachedPartsDlgViewModel vm)
		{
			// 選択中柱取得
			List<EditAttachedPartsColumnViewModel> columnList = gridColumn.SelectedItems.Cast<EditAttachedPartsColumnViewModel>().ToList();
			if (columnList == null || columnList.Count == 0)
			{
				return;
			}
			double firstVal = columnList.First().CornerBottomHeight;

			// 選択中柱が1つならそれを表示
			if (columnList.Count == 1)
			{
				vm.EditAttachedPartsData.EditCornerguardData.VerPos = firstVal == -1 ? _cornerBottomHeightDefault : firstVal;
			}
			else
			{
				// 1つ目と他の柱すべてが同じ情報を持っているか
				bool bAllSame = true;
				for (int i = 1; i < columnList.Count; i++)
				{
					if (columnList[i].CornerBottomHeight != firstVal)
					{ 
						bAllSame = false;
						break;
					}
				}
				if (bAllSame)
					vm.EditAttachedPartsData.EditCornerguardData.VerPos = firstVal == -1 ? _cornerBottomHeightDefault : firstVal;
			}
		}

		/// <summary>
		/// インサート編集更新
		/// </summary>
		public void UpdateEditInsertData()
		{
			EditAttachedPartsDlgViewModel vm = this.DataContext as EditAttachedPartsDlgViewModel;

			EditInsertViewModel selectItem = gridEditInsert.SelectedItem as EditInsertViewModel;
			if (selectItem != null)
			{
				vm.EditAttachedPartsData.EditInsertData.DeepCopy(selectItem);
				vm.EditAttachedPartsData.IsEditInsertEnable = true;
			}
			else
				vm.EditAttachedPartsData.IsEditInsertEnable = false;
		}

		/// <summary>
		/// 避雷導体用電線編集更新
		/// </summary>
		public void UpdateEditConductorData()
		{
			// リストに情報があればそれを更新
			EditAttachedPartsDlgViewModel vm = this.DataContext as EditAttachedPartsDlgViewModel;

			if (vm.EditAttachedPartsData.EditConductorDataList.Count > 0)
			{
				vm.EditAttachedPartsData.EditConductorData.DeepCopy(vm.EditAttachedPartsData.EditConductorDataList.First());
				vm.EditAttachedPartsData.IsEditCondutorEnable = true;
			}
			else
				vm.EditAttachedPartsData.IsEditCondutorEnable = false;
		}

		/// <summary>
		/// インサート編集グリッド選択行変更イベント
		/// </summary>
		/// <param name="sender"></param>
		/// <param name="e"></param>
		private void GridEditInsert_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
		{
			UpdateEditInsertData();
		}

		/// <summary>
		/// 配置済みインサート削除
		/// </summary>
		/// <param name="sender"></param>
		/// <param name="e"></param>
		private void BtnDeleteInsert_Click(object sender, RoutedEventArgs e)
		{
			_editInsertCtrl.DeleteInsert();
		}

		/// <summary>
		/// 避雷導体用電線編集グリッド選択行変更イベント
		/// </summary>
		/// <param name="sender"></param>
		/// <param name="e"></param>
		private void GridEditConductor_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
		{
			UpdateEditConductorData();
		}


		/// <summary>
		/// 配置済み電線削除
		/// </summary>
		/// <param name="sender"></param>
		/// <param name="e"></param>
		private void BtnDeleteConductor_Click(object sender, RoutedEventArgs e)
		{
			_editConductorCtrl.DeleteConductor();
		}


		#endregion


		public IntPtr GetWindowHandler()
		{
			return new WindowInteropHelper(this).Handle;
		}

		#region 柱リストカラム処理

		private ScrollViewer sv;

		private void GridColumn_LayoutUpdated(object sender, EventArgs e)
		{
			double offset = 0;
			GetScrollViewer(gridColumn);
			if (sv != null && sv.ComputedHorizontalScrollBarVisibility == System.Windows.Visibility.Visible)
			{
				offset = sv.ContentHorizontalOffset;
			}

			gridColumnHeader.Margin = new Thickness(gridColumn.RowHeaderActualWidth, 0, 0, 0);

			double w = 0;
			for (int i = (int)GRIDCOLUMN_COLUMN.MARK; i <= (int)GRIDCOLUMN_COLUMN.CASTDIRECTION; i++)
				w += gridColumn.Columns[i].ActualWidth;
			w -= offset;
			gridColumnHeaderEmpty.Width = w < 0 ? 0 : w;

			double w2 = 0;
			for (int i = (int)GRIDCOLUMN_COLUMN.CORNER_RIGHTTOP; i <= (int)GRIDCOLUMN_COLUMN.CORNER_BOTTOMHEIGHT; i++)
				w2 += gridColumn.Columns[i].ActualWidth;

			gridCOlumnHeaderCorner.Width = w2;
		}

		private void GetScrollViewer(DependencyObject obj)
		{
			if (sv != null)
			{
				return;
			}

			var tmp = obj as ScrollViewer;
			if (tmp != null)
			{
				if (tmp.Name.Equals(DATAGRID_SCROLLVIEWER_NAME))
				{
					sv = tmp;
				}
				else
				{
					// Recursive call for each visual child
					for (int i = 0; i < VisualTreeHelper.GetChildrenCount(obj); i++)
					{
						GetScrollViewer(VisualTreeHelper.GetChild(obj, i));
					}
				}
			}
			else
			{
				// Recursive call for each visual child
				for (int i = 0; i < VisualTreeHelper.GetChildrenCount(obj); i++)
				{
					GetScrollViewer(VisualTreeHelper.GetChild(obj, i));
				}
			}
		}

		#endregion
	}
}
