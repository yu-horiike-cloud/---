using FsrpcDiagram.UI.ViewModel;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace FsrpcDiagram.UI
{
	/// <summary>
	/// ModelConvertSettingDlg.xaml の相互作用ロジック
	/// </summary>
	public partial class ModelConvertSettingDlg : Window
	{

		public ObservableCollection<ValidationError> ValidationErrors { get; private set; }

		public ModelConvertSettingDlg(ProjectSettingModel data)
		{
			InitializeComponent();

			ValidationErrors = new ObservableCollection<ValidationError>();

			this.DataContext = data;
		}

		private void BtnOk_Click(object sender, RoutedEventArgs e)
		{
			this.DialogResult = true;
			Close();
		}

		private void BtnCancel_Click(object sender, RoutedEventArgs e)
		{
			Close();
		}

		private void Window_Loaded(object sender, RoutedEventArgs e)
		{
			btnOk.IsEnabled = !HasError();
		}

		bool HasError()
		{
			return ValidationErrors.Count > 0; 
		}

		private void Window_Error(object sender, ValidationErrorEventArgs e)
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

			btnOk.IsEnabled = !HasError();
		}

		/// <summary>
		/// デフォルト適用
		/// </summary>
		/// <param name="sender"></param>
		/// <param name="e"></param>
		private void BtnApplyDefault_Click(object sender, RoutedEventArgs e)
		{
			// デフォルト値が正しく入っているか

			// すべての符号に設定
			ProjectSettingModel data = this.DataContext as ProjectSettingModel;

			foreach (MarkSettingModel mark in data.MarkSettingList)
			{
				mark.TopBandPlateHeight = data.CommonSetting.TopBandPlateHeightDefault;
				mark.BottomBandPlateHeight = data.CommonSetting.BottomBandPlateHeightDefault;
				mark.SpaceHeight = data.CommonSetting.SpaceHeightDefault;
				mark.SlabClearance = data.CommonSetting.SlabClearanceDefault;
			}

		}
	}
}
