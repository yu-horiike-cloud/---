using Autodesk.Revit.DB;

using FsrpcDiagram.ExtensibleStorage;
using FsrpcDiagram.Models;
using FsrpcDiagram.Utils;

using System.Collections.Generic;
using System.Linq;

namespace FsrpcDiagram.UI.ViewModel
{
	public class JointCheckColumnViewModel : BaseViewModel
	{
		string _level;
		public string Level
		{
			get
			{
				return _level;
			}
			set
			{
				_level = value;
				OnPropertyChanged(nameof(Level));
			}
		}

		string _pcName;
		public string PcName
		{
			get
			{
				return _pcName;
			}
			set
			{
				_pcName = value;
				OnPropertyChanged(nameof(PcName));
				OnPropertyChanged(nameof(IsBottomNull));
			}
		}

		double _bottom;
		public double Bottom
		{
			get
			{
				return _bottom;
			}
			set
			{
				_bottom = value;
				OnPropertyChanged(nameof(Bottom));
				OnPropertyChanged(nameof(IsBottomOffsetSameToDefault));
				if (Parent != null)
					Parent.UpdateApplyEnable();

			}
		}

		/// <summary>
		/// 下端高さがデフォルトと同じか
		/// </summary>
		public bool IsBottomOffsetSameToDefault
		{
			get
			{
				return _oldBottom == _bottom;
			}
		}

		double _oldBottom;
		public double OldBottom
		{
			get
			{
				return _oldBottom;
			}
			set
			{
				_oldBottom = value;
				OnPropertyChanged(nameof(OldBottom));
			}
		}

		List<ElementId> _topElement;
		public List<ElementId> TopElement
		{
			get
			{
				return _topElement;
			}
			set
			{
				_topElement = value;
				OnPropertyChanged(nameof(TopElement));
			}
		}

		List<ElementId> _bottomElement;
		public List<ElementId> BottomElement
		{
			get
			{
				return _bottomElement;
			}
			set
			{
				_bottomElement = value;
				OnPropertyChanged(nameof(BottomElement));
				OnPropertyChanged(nameof(IsBottomNull));
			}
		}

		/// <summary>
		/// 下端決定要素がないか
		/// </summary>
		public bool IsBottomNull
		{
			get
			{
				return _bottomElement.Count <= 0;
			}
		}

		ElementId _columnId;
		public ElementId ColumnId
		{
			get
			{
				return _columnId;
			}
			set
			{
				_columnId = value;
				OnPropertyChanged(nameof(ColumnId));
			}
		}

		bool _isConvert;
		public bool IsConvert
		{
			get
			{
				return _isConvert;
			}
			set
			{
				_isConvert = value;
				OnPropertyChanged(nameof(IsConvert));
			}
		}

		double _oldOffset;
		/// <summary>
		/// ユーザーが編集された下端高さ
		/// </summary>
		public double OldOffset
		{
			get
			{
				return _oldOffset;
			}
			set
			{
				_oldOffset = value;
				OnPropertyChanged(nameof(OldOffset));
				if (Parent != null)
					Parent.UpdateApplyEnable();
			}
		}

		public JointCheckViewModel Parent;
	}

	public class JointCheckViewModel : BaseViewModel
	{
		List<JointCheckColumnViewModel> _jointCheckColumnList;

		public List<JointCheckColumnViewModel> JointCheckColumnList
		{
			get
			{
				return _jointCheckColumnList;
			}
			set
			{
				_jointCheckColumnList = value;
				OnPropertyChanged(nameof(JointCheckColumnList));
			}
		}

		/// <summary>
		/// 柱脚高さ確認のデータを作成
		/// </summary>
		/// <param name="doc"></param>
		public JointCheckViewModel(Document doc)
		{
			OperationFlagModel opFlag = App.thisApp.FsrpcOperationFlag.GetOperationFlag(doc);

			JointCheckColumnList = new List<JointCheckColumnViewModel>();

			// 柱脚高さ確認を実施するかどうかチェック
			if (opFlag != null && opFlag.JoinCheck)
			{
				// 対象構造リスト取得
				Dictionary<Level, List<FamilyInstance>> columnMap = Utilities.GetConvertTargetColumnListByTopLevel(doc);

				// 拡張ストレージ
				FsrpcConstructionData fsrpcConstructionData = App.thisApp.FsrpcConstructionData;
				ProjectSettingModel projectSetting = fsrpcConstructionData.GetProjectSetting(doc);

				// 全てのレベルを取得
				List<Level> levelList = Utilities.GetLevelList(doc, false);

				List<LevelJointModel> levelJointList = new List<LevelJointModel>();
				JointCheckColumnViewModel jvm;

				bool joinListFlag = App.thisApp._levelDataList[doc.PathName] == null;

				foreach (KeyValuePair<Level, List<FamilyInstance>> item in columnMap)
				{
					List<ColumnGirderJointModel> lst_columnGirder = new List<ColumnGirderJointModel>();

					foreach (FamilyInstance instance in item.Value)
					{
						// 柱脚高さ確認画面のデータを作成
						jvm = new JointCheckColumnViewModel();
						jvm.Parent = this;
						jvm.Level = ColumnUtilities.GetBaseLevel(instance).Name;

						jvm.PcName = ColumnUtilities.GetPcName(instance);
						if (string.IsNullOrEmpty(jvm.PcName))
						{
							jvm.PcName = ColumnUtilities.DefinePcName(instance);
						}

						jvm.ColumnId = instance.Id;
						jvm.TopElement = new List<ElementId>();
						jvm.BottomElement = new List<ElementId>();
						jvm.IsConvert = opFlag.Convert;

						// 格納されたデータを取得
						ColumnConvertModel data = App.thisApp.FsrpcColumnData.GetColumnData(doc, instance);

						// データがある場合、
						if (data != null)
						{
							jvm.Bottom = ConvertUtilities.FeetToMilli(data.BaseModel.ColumnBaselevelOffset);
							jvm.OldBottom = ConvertUtilities.FeetToMilli(data.BaseModel.OldColumnBaselevelOffset);
							jvm.OldOffset = jvm.Bottom;

							foreach (ColumnGirderConvertModel girder in data.ColumnGirderConvertArray)
							{
								if (girder != null && girder.GirderId != -1)
								{
									jvm.TopElement.Add(new ElementId(girder.GirderId));
								}
							}

							if (data.BaseModel.ColumnBelowElementId != -1)
							{
								jvm.BottomElement.Add(new ElementId(data.BaseModel.ColumnBelowElementId));
							}

							// モデル変換用のデータがない場合、作成する
							if (joinListFlag)
							{
								ColumnGirderJointModel columnGirder = new ColumnGirderJointModel();
								columnGirder.BaseElementId = new ElementId(data.BaseModel.BaseElementId);
								columnGirder.BaseElemType = data.BaseModel.BaseElemType;
								columnGirder.BaseFloorOffset = data.BaseModel.Offset;
								columnGirder.ColumnWidth = data.BaseModel.ColumnWidth;
								columnGirder.ColumnDepth = data.BaseModel.ColumnDepth;
								columnGirder.ColumnBaseLevelOffset = data.BaseModel.ColumnBaselevelOffset;
								columnGirder.ColumnTopLevelOffset = data.BaseModel.ColumnToplevelOffset;
								columnGirder.StiffenerHeight = data.BaseModel.StiffenerHeight;
								columnGirder.BaseLevelOffset = data.BaseModel.BaseLevelOffset;
								columnGirder.ColumnBelowId = new ElementId(data.BaseModel.ColumnBelowElementId);
								columnGirder.Column = instance;
								columnGirder.OldColumnBaseLevelOffset = data.BaseModel.OldColumnBaselevelOffset;

								for (int i = 0; i < data.ColumnGirderConvertArray.Count; i++)
								{
									ColumnGirderConvertModel girder = data.ColumnGirderConvertArray[i];
									if (girder != null)
									{
										columnGirder.GirderJointArray[i] = new GirderJointModel()
										{
											Girder = doc.GetElement(new ElementId(girder.GirderId)) as FamilyInstance,
											Height = girder.Height,
											Offset = girder.Offset,
											JointLength = girder.JointLength,
											IsStart = girder.IsStart,
										};
									}
								}

                                // 「NameMembers」の代わりに構造柱のファミリタイプ名に変更
                                string mark = instance.Symbol.Name;
								columnGirder.MarkSettingModel = projectSetting.MarkSettingList.Find(x => x.Mark == mark);

								lst_columnGirder.Add(columnGirder);
							}
						}

						JointCheckColumnList.Add(jvm);
					}

					if (joinListFlag)
					{
						// 梁天端フロア作成
						string levelName = string.Format(Const.BEAMTOP_LEVEL_NAMEFMT, item.Key.Name);
						Level topLevel = levelList.FindAll(x => x.Name.Equals(levelName)).FirstOrDefault();

						levelJointList.Add(new LevelJointModel(item.Key, topLevel, lst_columnGirder));
					}
				}

				if (joinListFlag)
				{
					App.thisApp._levelDataList[doc.PathName] = levelJointList;
				}
			}
		}

		public JointCheckViewModel()
		{
		}

		public bool IsApplyEnable
		{
			get
			{
				if (App.thisApp._jointCheckPanel == null ||
					App.thisApp._jointCheckPanel.DataContext == null ||
					(App.thisApp._jointCheckPanel.DataContext as JointCheckViewModel).JointCheckColumnList == null ||
					(App.thisApp._jointCheckPanel.DataContext as JointCheckViewModel).JointCheckColumnList.Count == 0)
				{
					return false;
				}
				else if (App.thisApp._jointCheckPanel.ValidationErrors.Count > 0)
				{
					return false;
				}
				else
				{
					return (App.thisApp._jointCheckPanel.DataContext as JointCheckViewModel).JointCheckColumnList.FindAll(x => x.OldOffset != x.Bottom).Count > 0;
				}

			}
		}

		public void UpdateApplyEnable()
		{
			OnPropertyChanged(nameof(IsApplyEnable));
		}
	}
}