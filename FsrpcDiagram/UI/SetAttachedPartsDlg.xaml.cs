using Autodesk.Revit.DB;
using FsrpcDiagram.ManagePcColumnPlan;
using FsrpcDiagram.ManagePcColumnPlan.AttachedPartsExcelOperator;
using FsrpcDiagram.UI.ViewModel;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Forms;
using FsrpcDiagram.Utils;
using WINDLG = Microsoft.WindowsAPICodePack.Dialogs;
using APP = Autodesk.Revit.ApplicationServices.Application;
using System;
using System.Windows.Interop;
using System.IO;
using Autodesk.Revit.UI;
using FsrpcDiagram.Models;

namespace FsrpcDiagram.UI
{
	/// <summary>
	/// SetAttachedPartsDlg.xaml の相互作用ロジック
	/// </summary>
	public partial class SetAttachedPartsDlg : Window
	{
		UIApplication _uiapp;
		Document _doc;
		OperationFlagModel _opFlag;

		public SetAttachedPartsDlg(List<AttachedPartModel> attachedPartModels, UIApplication uiapp, Document doc)
		{
			InitializeComponent();

			_uiapp = uiapp;
			_doc = doc;

			SetAttachedPartsViewModel vm = this.DataContext as SetAttachedPartsViewModel;
			vm.AttachedPartsList = attachedPartModels;

			_opFlag = App.thisApp.FsrpcOperationFlag.GetOperationFlag(doc);
			if (_opFlag == null)
				_opFlag = new OperationFlagModel();

			if(!_opFlag.RegisterAttach)
			{
				btnOpenTemplate.IsEnabled = false;
			}
		}

		/// <summary>
		/// Excel取り込みボタン押下
		/// </summary>
		/// <param name="sender"></param>
		/// <param name="e"></param>
		private void BtnExcel_Click(object sender, RoutedEventArgs e)
		{
			OpenFileDialog dlg = new OpenFileDialog()
			{
				Filter = Properties.Resources.LABEL_SELECTEXCEL_ATTACHEDPARTS_FILTER,
			};
			if(dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK)
			{
				AttachedPartsExcelBookOperator bookOperator = new AttachedPartsExcelBookOperator();
				if(bookOperator.Open(dlg.FileName, GetWindowHandler()))
				{
					List<AttachedPartModel> attachedPartsList = bookOperator.LoadAttachedPartsList(out List<int> errRowList);
					bookOperator.Close(false);

					// 読み込みデータ表示
					SetAttachedPartsViewModel vm = this.DataContext as SetAttachedPartsViewModel;
					vm.AttachedPartsList.Clear();
					vm.AttachedPartsList = attachedPartsList;

					// 適用前→「部材図テンプレート開く」ボタン押下不可
					btnOpenTemplate.IsEnabled = false;

					if (errRowList.Count > 0)
					{
						// エラーがあった場合行番号を表示
						string errMsg = Properties.Resources.ERRMSG_ATTRACHEDPARTS_EXCEL_MSG;

						for(int i = 0; i < errRowList.Count && i < 10; i++)
						{
							errMsg += "\r\n" + errRowList[i];
						}
						if (errRowList.Count > 10)
							errMsg += string.Format(Properties.Resources.ERRMSG_MORETHAN_10, errRowList.Count - 10);

						Utilities.ShowErrorMessage(errMsg, GetWindowHandler());
					}
				}
			}
		}

		/// <summary>
		/// 削除ボタン押下
		/// </summary>
		/// <param name="sender"></param>
		/// <param name="e"></param>
		private void BtnDelete_Click(object sender, RoutedEventArgs e)
		{
			List<AttachedPartModel> vmList = (DataContext as SetAttachedPartsViewModel).AttachedPartsList;

			// 選択行の削除
			foreach (AttachedPartModel item in gridAttachedParts.SelectedItems)
			{
				vmList.Remove(item);

				// 適用前→「部材図テンプレート開く」ボタン押下不可
				btnOpenTemplate.IsEnabled = false;
			}
			(DataContext as SetAttachedPartsViewModel).AttachedPartsList = vmList;
			gridAttachedParts.Items.Refresh();
		}

		/// <summary>
		/// 適用ボタン押下
		/// </summary>
		/// <param name="sender"></param>
		/// <param name="e"></param>
		private void BtnApply_Click(object sender, RoutedEventArgs e)
		{
			if (_opFlag.EditAttach)
			{
				// 先付部品編集済み→警告メッセージ
				if (Utilities.ShowConfirmMessage(Properties.Resources.WARNMSG_OPERATION_EDITATTACH_TRUE, GetWindowHandler()) != WINDLG.TaskDialogResult.Ok)
					return;
			}

			List<AttachedPartModel> vmList = (DataContext as SetAttachedPartsViewModel).AttachedPartsList;

			// コーナーガードが1つか
			if(vmList.FindAll(x => x.AttachedType == Const.ATTACHEDPARTS_TYPE.CORNERGUARD).Count  != 1)
			{
				Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_SETATTACHEDPARTS_CORNERGUARD_NUM, GetWindowHandler());
				return;
			}

			// 避雷導体用電線が1つか
			if(vmList.FindAll(x => x.AttachedType == Const.ATTACHEDPARTS_TYPE.CONDUCTOR).Count != 1)
			{
				Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_SETATTACHEDPARTS_CONDUCTOR_NUM, GetWindowHandler());
				return;
			}

			// 先付部品登録数が15以下か
			if(vmList.Count > Const.ATTACHEDPARTS_SET_MAXNUM)
			{
				Utilities.ShowErrorMessage(string.Format(Properties.Resources.ERRMSG_SETATTACHEDPARTS_MAX_NUM, Const.ATTACHEDPARTS_SET_MAXNUM), GetWindowHandler());
				return;
			}

			// 先付部品適用処理
			ApplyAttachedPartsInfo applyAttachedPartsInfo = new ApplyAttachedPartsInfo(GetWindowHandler());
			if (applyAttachedPartsInfo.Execute(_doc, _uiapp.Application, vmList, _opFlag))
			{
				Utilities.ShowMessage(
					Properties.Resources.MSG_TITLE_INFO,
					Properties.Resources.MSG_SETATTACHEDPARTS_FINISH,
					WINDLG.TaskDialogStandardButtons.Ok,
					WINDLG.TaskDialogStandardIcon.Information,
					GetWindowHandler());

				// 適用済み→「部材図テンプレート開く」ボタン押下可能
				btnOpenTemplate.IsEnabled = true;
			}
		}

		/// <summary>
		/// 部材図テンプレート開くボタン押下
		/// </summary>
		/// <param name="sender"></param>
		/// <param name="e"></param>
		private void BtnOpenTemplate_Click(object sender, RoutedEventArgs e)
		{
			string tempPath = FileManager.GetPcColumnPlanTemplateForPrj(_doc.PathName);
			if (File.Exists(tempPath))
			{
				_uiapp.OpenAndActivateDocument(tempPath);
				Close();
			}
			else
				Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_PCCOLUMNTEMP_NOTEXIST, GetWindowHandler());
		}

		/// <summary>
		/// 閉じるボタン押下
		/// </summary>
		/// <param name="sender"></param>
		/// <param name="e"></param>
		private void BtnClose_Click(object sender, RoutedEventArgs e)
		{
			Close();
		}

		IntPtr GetWindowHandler()
		{
			return new WindowInteropHelper(this).Handle;
		}
	}
}
