using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Autodesk.Windows;

using FsrpcDiagram.JointCheck.EventHandler;
using FsrpcDiagram.UI.ViewModel;
using FsrpcDiagram.Utils;

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using WINDLG = Microsoft.WindowsAPICodePack.Dialogs;

namespace FsrpcDiagram.UI
{
	/// <summary>
	/// JointCheckPane.xaml の相互作用ロジック
	/// </summary>
	public partial class JointCheckPane : Page, IDockablePaneProvider
	{
		/// <summary>
		/// 外部イベント
		/// </summary>
		ExternalEvent _selectJoinCheckElementEvent;
		JoinCheckElementEventHandler _selectJoinCheckElementEventHandler;
		ExternalEvent _setBottomOffsetEvent;
		SetBottomOffsetEventHandler _setBottomOffsetEventHandler;

		public static string PANE_GUID = "43A55D21-FEE3-4E5D-A13A-25AC7B6589CA";

		public ObservableCollection<ValidationError> ValidationErrors { get; private set; }

		/// <summary>
		/// アクティブドキュメントパス
		/// </summary>
		static string _activeDocPath;

		/// <summary>
		/// 現在開いているドキュメントのデータ
		/// </summary>
		static Dictionary<string, JointCheckViewModel> _vmDatas;

		static JointCheckViewModel _emptyData;

		public JointCheckPane()
		{
			InitializeComponent();

			// 外部イベント登録
			_selectJoinCheckElementEventHandler = new JoinCheckElementEventHandler();
			_selectJoinCheckElementEvent = ExternalEvent.Create(_selectJoinCheckElementEventHandler);

			_setBottomOffsetEventHandler = new SetBottomOffsetEventHandler();
			_setBottomOffsetEvent = ExternalEvent.Create(_setBottomOffsetEventHandler);

			ValidationErrors = new ObservableCollection<ValidationError>();

			_vmDatas = new Dictionary<string, JointCheckViewModel>();

			_emptyData = DataContext as JointCheckViewModel;

			this.dg_ColumnList.Tag = 0;
		}

		public void SetupDockablePane(DockablePaneProviderData data)
		{
			data.FrameworkElement = this as FrameworkElement;
			data.InitialState = new DockablePaneState();
			data.InitialState.DockPosition = DockPosition.Tabbed;
			data.InitialState.TabBehind = DockablePanes.BuiltInDockablePanes.ProjectBrowser;
		}

		private void Page_Loaded(object sender, RoutedEventArgs e)
		{
			EnableControl(false);
		}

		/// <summary>
		/// ドキュメント変更
		/// </summary>
		/// <param name="currentDoc"></param>
		public void SetCurrentDocument(Document currentDoc)
		{
			if (_activeDocPath != currentDoc.PathName)
			{
				// 表示更新
				_activeDocPath = currentDoc.PathName;
			}

			if (!App.thisApp._levelDataList.ContainsKey(_activeDocPath))
			{
				App.thisApp._levelDataList.Add(_activeDocPath, null);
			}

			App.thisApp._jointCheckPanel.ValidationErrors = new ObservableCollection<ValidationError>();

			// データ作成
			JointCheckViewModel data = new JointCheckViewModel(currentDoc);

			if (!_vmDatas.ContainsKey(_activeDocPath))
				_vmDatas.Add(_activeDocPath, data);
			else
				_vmDatas[_activeDocPath] = data;

			DataContext = _vmDatas[_activeDocPath];

			bool flag = data.JointCheckColumnList.Count > 0;

			EnableControl(flag);
		}

		/// <summary>
		/// ドキュメント変更
		/// </summary>
		/// <param name="parentPath"></param>
		public void SetParentDocumentIfOpened(string parentPath)
		{
			if (_activeDocPath == parentPath)
				return;

			if (_vmDatas.ContainsKey(parentPath))
			{
				_activeDocPath = parentPath;
				DataContext = _vmDatas[parentPath];
			}
		}

		/// <summary>
		/// 指定ドキュメントデータ削除
		/// </summary>
		/// <param name="docName"></param>
		public void RemoveData(string docName)
		{
			if (_vmDatas.ContainsKey(docName))
				_vmDatas.Remove(docName);

			if (_activeDocPath == docName)
			{
				_activeDocPath = string.Empty;

				DataContext = _emptyData;
			}
		}

		/// <summary>
		/// 接続梁確認ボタンを押すと、柱に取り付く梁を選択
		/// </summary>
		/// <param name="sender"></param>
		/// <param name="e"></param>
		private void btn_topElementCheck_Click(object sender, RoutedEventArgs e)
		{
			SelectJoinCheckElement(sender as Button, true);
		}

		/// <summary>
		/// 下端要素確認ボタンを押すと、下端要素を選択
		/// </summary>
		/// <param name="sender"></param>
		/// <param name="e"></param>
		private void btn_bottomElementCheck_Click(object sender, RoutedEventArgs e)
		{
			SelectJoinCheckElement(sender as Button, false);
		}

		/// <summary>
		/// エラー制御イベント
		/// </summary>
		/// <param name="sender"></param>
		/// <param name="e"></param>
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

			(this.DataContext as JointCheckViewModel).UpdateApplyEnable();
		}

		/// <summary>
		/// コントロール有無制御
		/// </summary>
		/// <param name="isEnable"></param>
		private void EnableControl(bool isEnable)
		{
			this.dg_ColumnList.IsEnabled = isEnable;
		}

		/// <summary>
		/// ボタンを押すと要素を選択
		/// </summary>
		/// <param name="btn"></param>
		/// <param name="isTop"></param>
		private void SelectJoinCheckElement(Button btn, bool isTop)
		{
			JointCheckColumnViewModel item = btn.DataContext as JointCheckColumnViewModel;

			if ((this.dg_ColumnList.Items.Count > 0) && (this.dg_ColumnList.Columns.Count > 0))
			{
				List<ElementId> lst_Element = new List<ElementId>();
				string mess = string.Empty;

				if (isTop)
				{
					lst_Element = item.TopElement;
					mess = Properties.Resources.MSG_JOINCHECK_TOPELEMENT;
				}
				else
				{
					lst_Element = item.BottomElement;
				}

				// パラメータを設定して、イベントを通知
				if (lst_Element.Count > 0)
				{
					_selectJoinCheckElementEventHandler.SetParam(lst_Element, this.dg_ColumnList, _activeDocPath);
					_selectJoinCheckElementEvent.Raise();

					//// Revitのイベントを実施するために、Rivitにフォーカスを設定
					IntPtr hBefore = Utilities.GetForegroundWindow();
					Utilities.SetForegroundWindow(ComponentManager.ApplicationWindow);
					Utilities.SetForegroundWindow(hBefore);
				}
				else
				{
					// メッセージを表示
					Utilities.ShowMessage(
						Properties.Resources.MSG_TITLE_INFO,
						mess,
						WINDLG.TaskDialogStandardButtons.Ok,
						WINDLG.TaskDialogStandardIcon.Warning);
				}
			}
		}

		/// <summary>
		/// データグリッド列のサイズを更新イベント
		/// </summary>
		/// <param name="sender"></param>
		/// <param name="e"></param>
		private void dg_ColumnList_LayoutUpdated(object sender, EventArgs e)
		{
			if (this.dg_ColumnList != null &&
				this.dg_ColumnList.Tag != null &&
				!this.dg_ColumnList.ActualWidth.Equals(this.dg_ColumnList.Tag) &&
				this.dg_ColumnList.Columns.Count > 0)
			{
				this.dg_ColumnList.Tag = this.dg_ColumnList.ActualWidth;
				this.dg_ColumnList.Columns[this.dg_ColumnList.Columns.Count - 1].Width = new DataGridLength(1, DataGridLengthUnitType.Star);

			}
		}

		/// <summary>
		/// 適用ボタンを押すと、編集された下端高さを格納
		/// </summary>
		/// <param name="sender"></param>
		/// <param name="e"></param>
		private void Btn_Apply_Click(object sender, RoutedEventArgs e)
		{
			if ((this.dg_ColumnList.Items.Count > 0) && (this.dg_ColumnList.Columns.Count > 0))
			{
				_setBottomOffsetEventHandler.SetParam(_activeDocPath);
				_setBottomOffsetEvent.Raise();
				
			}
		}
	}
}