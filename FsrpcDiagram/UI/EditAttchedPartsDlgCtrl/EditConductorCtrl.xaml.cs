using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Structure;
using FsrpcDiagram.ManagePcColumnPlan;
using FsrpcDiagram.UI.ViewModel;
using FsrpcDiagram.Utils;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using static FsrpcDiagram.UI.EditAttachedPartsDlg;
using static FsrpcDiagram.UI.ViewModel.EditAttachedPartsColumnViewModel;
using static FsrpcDiagram.Utils.Const;
using WINDLG = Microsoft.WindowsAPICodePack.Dialogs;

namespace FsrpcDiagram.UI.EditAttchedPartsDlgCtrl
{
	/// <summary>
	/// EditConductorCtrl.xaml の相互作用ロジック
	/// </summary>
	public partial class EditConductorCtrl : UserControl
	{
		EditAttachedPartsDlg _parent;
		Document _doc;
		DLG_CTRL_TYPE _ctrlType;
		EditAttachedPartViewModel _conductorData;

		List<MarkSettingModel> _markSettingList;

		public EditConductorCtrl(EditAttachedPartsDlg parent, Document doc, DLG_CTRL_TYPE ctrlType, EditAttachedPartViewModel conductorData)
		{
			InitializeComponent();

			_parent = parent;
			_doc = doc;
			_ctrlType = ctrlType;
			_conductorData = conductorData;

			_markSettingList = App.thisApp.FsrpcConstructionData.GetMarkSettingList(_doc);

			imagePlane.Source = new BitmapImage(new Uri(@"..\Assets\insert_topbottom_one.png", UriKind.Relative));
			imageSide.Source = new BitmapImage(new Uri(@"..\Assets\conductor_side.png", UriKind.Relative));
			
		}

		/// <summary>
		/// 避雷導体用電線配置適用ボタン押下イベント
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
			// 最小幅　最小奥行取得
			double minWidth = columnList.Min(x => x.Width);
			double minDepth = columnList.Min(x => x.Depth);

			double minHeight = columnList.Min(x => x.ConcreteLength);

			EditConductorViewModel vm = this.DataContext as EditConductorViewModel;

			if (_ctrlType == DLG_CTRL_TYPE.NEW_CONDUCTOR)
			{

				// 入力チェック
				if (HasError(vm, minWidth, minDepth))
					return;

				// 選択中柱に避雷導体用電線が配置済みでないか
				if(HasPlacedConductor(columnList, out List<EditAttachedPartsColumnViewModel> hasList))
				{
					if (Utilities.ShowConfirmMessage(Properties.Resources.MSG_CONFIRM_REPLACE_CONDUCTOR, _parent.GetWindowHandler()) != WINDLG.TaskDialogResult.Ok)
						return;
				}

				bool bRet = false;
				if (hasList.Count == 0)
					bRet = PlaceConductor(columnList, vm);
				else
					bRet = EditPlacedConductor(columnList, vm, Properties.Resources.TRANS_PLACE_CONDUCTOR);

				if (bRet)
				{
					// 編集画面更新
					_parent.UpdateEditAttachedParts();
					Utilities.ShowInfoMessage(Properties.Resources.MSG_PLACE_CONDUCTOR_FINISH, _parent.GetWindowHandler());
				}
			}
			// 編集
			else
			{
				// 編集確認メッセージ
				if (Utilities.ShowConfirmMessage(Properties.Resources.MSG_CONFIRM_EDIT_CONDUCTOR, _parent.GetWindowHandler()) == WINDLG.TaskDialogResult.Ok)
				{
					// 入力チェック
					if (HasError(vm, minWidth, minDepth))
					{
						return;
					}

					// 編集開始
					if (EditPlacedConductor(columnList, vm, Properties.Resources.TRANS_EDIT_CONDUCTOR))
					{
						// 表示更新
						_parent.UpdateEditConductorList(_parent.DataContext as EditAttachedPartsDlgViewModel);
						_parent.UpdateEditConductorData();
						Utilities.ShowInfoMessage(Properties.Resources.MSG_EDIT_CONDUCTOR_FINISH, _parent.GetWindowHandler());
					}
				}				
			}
		}

		bool HasPlacedConductor(List<EditAttachedPartsColumnViewModel> columnList, out List<EditAttachedPartsColumnViewModel> hasList)
		{
			hasList = new List<EditAttachedPartsColumnViewModel>();
			foreach (EditAttachedPartsColumnViewModel columnData in columnList)
			{
				EditConductorViewModel placedConductor = columnData.PlacedConductorData;
				if (placedConductor == null)
					continue;

				hasList.Add(columnData);
			}

			return hasList.Count > 0;
		}

		bool EditPlacedConductor(List<EditAttachedPartsColumnViewModel> columnList, EditConductorViewModel vm, string trans)
		{
			using (TransactionGroup tg = new TransactionGroup(_doc, trans))
			{
				tg.Start();

				try
				{
					// 配置済みのものを削除
					if (!DeleteConductor(columnList))
					{
						tg.RollBack();
						return false;
					}

					// 新規配置
					if (!PlaceConductor(columnList, vm))
					{
						tg.RollBack();
						return false;
					}

					if (!UpdatePlacedCondutorInfo(columnList))
					{
						tg.RollBack();
						return false;
					}

					// 処理フラグ更新
					_parent.OpFlag.EditAttach = true;
					App.thisApp.FsrpcOperationFlag.SetOperationFlag(_doc, _parent.OpFlag);

					tg.Assimilate();
				}
				catch (Exception e)
				{
					tg.RollBack();
					Utilities.ShowExceptionMessage(e.Message);
					return false;
				}
			}

			return true;
		}


		/// <summary>
		/// 電線配置
		/// </summary>
		/// <param name="columnList"></param>
		/// <param name="vm"></param>
		/// <returns></returns>
		bool PlaceConductor(List<EditAttachedPartsColumnViewModel> columnList, EditConductorViewModel vm)
		{
			using (TransactionGroup tg = new TransactionGroup(_doc, Properties.Resources.TRANS_PLACE_CONDUCTOR))
			{
				try
				{
					tg.Start();

					using (Transaction t = new Transaction(_doc, Properties.Resources.TRANS_PLACE_CONDUCTOR))
					{
						t.Start();

						if (!_conductorData.Symbol.IsActive)
							_conductorData.Symbol.Activate();

	
						foreach(EditAttachedPartsColumnViewModel columnData in columnList)
						{
							List<int> elementIdList = new List<int>();

							// どの面に配置か決定
							COLUMN_FACE faceType = GetSideFaceToPlaceConductor(columnData, vm, out XYZ pos, out double distance);
							FamilyInstance instance = _doc.Create.NewFamilyInstance(pos, _conductorData.Symbol, columnData.BaseLevel, StructuralType.NonStructural);

							Line line = Line.CreateBound(pos, new XYZ(pos.X, pos.Y, pos.Z + 10));

							switch(faceType)
							{
								case COLUMN_FACE.SIDE1:
									instance.Location.Rotate(line, -Math.PI / 2);
									break;
								case COLUMN_FACE.SIDE2:
									// 回転無し
									break;
								case COLUMN_FACE.SIDE3:
									instance.Location.Rotate(line, Math.PI / 2);
									break;

								case COLUMN_FACE.SIDE4:
									instance.Location.Rotate(line, Math.PI);
									break;	
							}

							// PC高さ
							instance.LookupParameter(Const.CONDUCTOR_PARAM_PCHEIGHT).Set(columnData.ConcreteLengthInnerUnit);

							// 上下突き出し長さ
							instance.LookupParameter(Const.CONDUCTOR_PARAM_TOPLENGTH).Set(vm.TopLengthInnerUnit);
							instance.LookupParameter(Const.CONDUCTOR_PARAM_BOTTOMLENGTH).Set(vm.BottomLengthInnerUnit);

							// 柱面からの距離(ボイド位置の調整)
							instance.LookupParameter(Const.CONDUCTOR_PARAM_DISTANCETOCOLUMNFACE).Set(distance);

                            // オフセットを下端決定した要素の高さに更新
                            //instance.get_Parameter(BuiltInParameter.INSTANCE_FREE_HOST_OFFSET_PARAM).Set(columnData.BaseElementOffsetInnerUnit);
                            // オフセットを、柱下端-クリアランスの高さに更新
                            // 「NameMembers」の代わりに構造柱のファミリタイプ名に変更
                            double offset = UnitUtils.ConvertToInternalUnits(columnData.BaseLevelOffset, UnitTypeId.Millimeters) - 
								_markSettingList.Find(x => x.Mark == columnData.Column.Symbol.Name).SlabClearanceInternalUnits;

							instance.get_Parameter(BuiltInParameter.INSTANCE_FREE_HOST_OFFSET_PARAM).Set(offset);

							// 床クリアランス 追加されていない可能性があるのでtry
							try
							{
                                // 「NameMembers」の代わりに構造柱のファミリタイプ名に変更
                                instance.LookupParameter(Const.CONDUCTOR_PARAM_CLEARANCE).Set(_markSettingList.Find(x => x.Mark == columnData.Column.Symbol.Name).SlabClearanceInternalUnits);
							}
							catch (Exception)
							{ }

							elementIdList.Add(instance.Id.IntegerValue);

							// 配置済み情報作成
							EditConductorViewModel placedConductorData = new EditConductorViewModel();
							placedConductorData.DeepCopy(vm);
							placedConductorData.FamilyName = _conductorData.FamilyName;
							placedConductorData.TypeName = _conductorData.TypeName;
							placedConductorData.AttachedPartsNo = _conductorData.AttachedPartsNo;
							placedConductorData.ElementIdList = elementIdList;
							columnData.PlacedConductorData = placedConductorData;
						}
						t.Commit();

						if(!UpdatePlacedCondutorInfo(columnList))
						{
							tg.RollBack();
							return false;
						}
					}
					tg.Assimilate();
				}

				catch(Exception e)
				{
					tg.RollBack();
					Utilities.ShowExceptionMessage(e.Message, _parent.GetWindowHandler());
					return false;
				}
			}
			return true;
		}




		/// <summary>
		/// ポイントが一番近い面取得
		/// </summary>
		/// <param name="columnData"></param>
		/// <param name="vm"></param>
		/// <returns></returns>
		COLUMN_FACE GetSideFaceToPlaceConductor(EditAttachedPartsColumnViewModel columnData, EditConductorViewModel vm, out XYZ pos, out double min)
		{
			XYZ columnPos = (columnData.Column.Location as LocationPoint).Point;
			//pos = new XYZ(columnPos.X + vm.HoriPosInnerUnit, columnPos.Y + vm.VerPosInnerUnit, columnData.BaseLevelOffset);
			pos = new XYZ(columnPos.X + vm.HoriPosInnerUnit, columnPos.Y + vm.VerPosInnerUnit, 0);

			COLUMN_FACE sideFaecType = COLUMN_FACE.SIDE1;
			min = 0;

			for (int i = (int)COLUMN_FACE.SIDE1; i <= (int)COLUMN_FACE.SIDE4; i++)
			{
				double distance = GeomUtilities.GetDistance(columnData.Faces[i], pos);

				if (min == 0 || min > distance)
				{
					min = distance;
					sideFaecType = (COLUMN_FACE)i;
				}
			}

			return sideFaecType;
		}


		#region エラーチェック

		bool HasError(EditConductorViewModel vm, double minWidth, double minDepth)
		{
			if(!EditAttachedPartsUtils.IsTextDoubleInRange(textHoriPos, -minWidth/2, minWidth/2) ||
				!EditAttachedPartsUtils.IsTextDoubleInRange(textVerPos, -minDepth/2, minDepth/2) ||
				!EditAttachedPartsUtils.IsTextDoubleBiggerThanZero(textTopLength) ||
				!EditAttachedPartsUtils.IsTextDoubleBiggerThanZero(textBottomLength))
			{
				Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_EDIT_ATTACHEDPARTS_INPUTERROR, _parent.GetWindowHandler());
				return true;
			}
			return false;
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
		#endregion


		#region 削除

		/// <summary>
		/// 避雷導体用電線削除
		/// ボタン押下イベント
		/// </summary>
		/// <returns></returns>
		public bool DeleteConductor()
		{
			// 選択中柱取得
			List<EditAttachedPartsColumnViewModel> columnList = _parent.gridColumn.SelectedItems.Cast<EditAttachedPartsColumnViewModel>().ToList();
			
			// 削除確認メッセージ
			if (Utilities.ShowConfirmMessage(Properties.Resources.MSG_CONFIRM_DELETE_CONDUCTOR, _parent.GetWindowHandler()) != WINDLG.TaskDialogResult.Ok)
				return false;

			using (TransactionGroup tg = new TransactionGroup(_doc, Properties.Resources.TRANS_DELETE_INSERT))
			{
				tg.Start();

				try
				{
					if (!DeleteConductor(columnList))
					{
						tg.RollBack();
						return false;
					}

					if (!UpdatePlacedCondutorInfo(columnList))
					{
						tg.RollBack();
						return false;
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
			// 表示更新
			_parent.UpdateEditConductorList(_parent.DataContext as EditAttachedPartsDlgViewModel);
			_parent.UpdateEditConductorData();
			Utilities.ShowInfoMessage(Properties.Resources.MSG_DELETE_CONDUCTOR_FINISH, _parent.GetWindowHandler());

			return true;
		}


		/// <summary>
		/// インサート削除
		/// </summary>
		/// <param name="columnList"></param>
		/// <param name="insertData"></param>
		/// <returns></returns>
		bool DeleteConductor(List<EditAttachedPartsColumnViewModel> columnList)
		{
			using (Transaction t = new Transaction(_doc, Properties.Resources.TRANS_DELETE_CONDUCTOR))
			{
				try
				{
					t.Start();
					foreach (EditAttachedPartsColumnViewModel columnData in columnList)
					{
						EditConductorViewModel delItem = columnData.PlacedConductorData;
						if (delItem == null)
							continue;

						List<ElementId> delIds = new List<ElementId>();
						foreach (int id in delItem.ElementIdList)
						{
							ElementId elemId = new ElementId(id);
							Element elem = _doc.GetElement(elemId);
							if (elem != null && elem.IsValidObject)
								delIds.Add(elemId);
						}
						//delItem.ElementIdList.ForEach(x => delIds.Add(new ElementId(x)));

						_doc.Delete(delIds);

						columnData.PlacedConductorData = null;
					}

					t.Commit();
				}
				catch (Exception e)
				{
					t.RollBack();
					Utilities.ShowExceptionMessage(e.Message, _parent.GetWindowHandler());
					return false;
				}
			}
			return true;
		}
		#endregion



		/// <summary>
		/// 拡張ストレージ更新
		/// </summary>
		/// <param name="columnList"></param>
		/// <returns></returns>
		bool UpdatePlacedCondutorInfo(List<EditAttachedPartsColumnViewModel> columnList)
		{
			foreach (EditAttachedPartsColumnViewModel columnData in columnList)
			{
				App.thisApp.FsrpcColumnData.SetConductorData(_doc, columnData.Column, columnData.PlacedConductorData);
			}
			return true;
		}
	}
}
