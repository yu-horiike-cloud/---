using Autodesk.Revit.DB;
using FsrpcDiagram.UI.ViewModel;
using FsrpcDiagram.Utils;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using static FsrpcDiagram.UI.EditAttachedPartsDlg;

namespace FsrpcDiagram.UI.EditAttchedPartsDlgCtrl
{
	/// <summary>
	/// EditCornerguardCtrl.xaml の相互作用ロジック
	/// </summary>
	public partial class EditCornerguardCtrl : UserControl
	{
		EditAttachedPartsDlg _parent;
		Document _doc;
		DLG_CTRL_TYPE _ctrlType;

		List<FamilyInstance> _keyColumnList;

		public EditCornerguardCtrl(EditAttachedPartsDlg parent, Document doc, DLG_CTRL_TYPE ctrlType)
		{
			InitializeComponent();

			_parent = parent;
			_doc = doc;
			_ctrlType = ctrlType;

			_keyColumnList = Utilities.GetFamilyInstanceList(_doc, BuiltInCategory.OST_DetailComponents, Const.KEYPLAN_COLUMN_FAMILYNAME);

			imageSide.Source = new BitmapImage(new Uri(@"..\Assets\cornerguard_side.png", UriKind.Relative));
		}

		/// <summary>
		/// コーナーガード適用ボタン押下イベント
		/// </summary>
		/// <param name="sender"></param>
		/// <param name="e"></param>
		private void BtnApply_Click(object sender, System.Windows.RoutedEventArgs e)
		{          
			// 選択中柱取得
			List<EditAttachedPartsColumnViewModel> columnList = _parent.gridColumn.SelectedItems.Cast<EditAttachedPartsColumnViewModel>().ToList();
			if (columnList == null || columnList.Count == 0)
			{
				Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_EDIT_ATTACHEDPARTS_COLUMN_NOTSELECTED, _parent.GetWindowHandler());
				return;
			}

			if(!EditAttachedPartsUtils.IsTextDoubleBiggerOrEqualToZero(textVerPos))
			{
				Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_EDIT_ATTACHEDPARTS_INPUTERROR, _parent.GetWindowHandler());
				return ;
			}

			if(EditCornerguardHeight(columnList, DataContext as EditCornerguardViewModel))
			{
				Utilities.ShowInfoMessage(Properties.Resources.MSG_EDIT_CORNERGUARDBOTTOMHEIGHT_FINISH, _parent.GetWindowHandler());
			}
		}

		bool EditCornerguardHeight(List<EditAttachedPartsColumnViewModel> columnList, EditCornerguardViewModel vm)
		{		

			using(TransactionGroup tg = new TransactionGroup(_doc, Properties.Resources.TRANS_EDIT_CORNERGUARD))
			{
				tg.Start();

				try
				{
					//using (Transaction t = new Transaction(_doc, Properties.Resources.TRANS_EDIT_CORNERGUARD))
					//{
					//	//t.Start();

					//	//foreach (EditAttachedPartsColumnViewModel column in columnList)
					//	//{
					//		//FamilyInstance keyColumn = _keyColumnList.Find(x => x.LookupParameter(Const.KEYPLAN_PARAM_LINKCOLUMNID).AsString() == column.Column.Id.ToString());
					//		//if(keyColumn != null)
					//		//{
					//		//	keyColumn.LookupParameter(Const.KEYPLAN_PARAM_CORNER_HEIGHT).Set(vm.VerPosInnerUnit);
					//		//	column.CornerHeight = vm.VerPos;								
					//		//}
					//	//}
					//	//t.Commit();

					//	// 最終更新日の更新

					//}
					foreach (EditAttachedPartsColumnViewModel column in columnList)
					{
						column.CornerBottomHeight = vm.VerPos;
						App.thisApp.FsrpcColumnData.SetCornerGuardData(_doc, column.Column, vm.VerPos);
					}
					
					
					tg.Assimilate();

				}
				catch (Exception e)
				{
					tg.RollBack();
					Utilities.ShowExceptionMessage(e.Message, _parent.GetWindowHandler());
					return false;

				}
			}

			return true;
		}


		public ObservableCollection<ValidationError> ValidationErrors { get; private set; }
		private void UserControl_Error(object sender, ValidationErrorEventArgs e)
		{
			if (ValidationErrors == null)
				ValidationErrors = new ObservableCollection<ValidationError>();

			if (e.Action == ValidationErrorEventAction.Added)
			{
				ValidationErrors.Add(e.Error);
			}
			else
			{
				ValidationErrors.Remove(e.Error);
			}
		}
	}
}
