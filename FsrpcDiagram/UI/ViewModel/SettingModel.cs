using System.Collections.Generic;

namespace FsrpcDiagram.UI.ViewModel
{
	public class ViewSettingModel : BaseViewModel
	{
		/// <summary>
		/// 寸法
		/// </summary>
		string _dimensionName;
		public string DimensionName
		{
			get { return _dimensionName; }
			set
			{
				_dimensionName = value;
				OnPropertyChanged(nameof(DimensionName));
			}
		}
	}

	public class KeyViewSettingModel : BaseViewModel
	{
		/// <summary>
		/// デフォルメ倍率
		/// </summary>
		double _zoomCoeff;
		public double ZoomCoeff
		{
			get { return _zoomCoeff; }
			set
			{
				_zoomCoeff = value;
				OnPropertyChanged(nameof(ZoomCoeff));
			}
		}

		ViewSettingModel _viewSetting;
		public ViewSettingModel ViewSetting
		{
			get { return _viewSetting;}
			set
			{
				_viewSetting = value;
				OnPropertyChanged(nameof(ViewSetting));
			}
		}

		/// <summary>
		/// コンストラクタ
		/// </summary>
		public KeyViewSettingModel()
		{
			ViewSetting = new ViewSettingModel();
		}
	}

	public class EleViewSettingModel  : BaseViewModel
	{
		public enum SCALE_TYPE
		{
			AUTO,
			USER,
		}


		/// <summary>
		/// 構造柱タグ
		/// </summary>
		string _columnMarkTag;
		public string ColumnMarkTag
		{
			get { return _columnMarkTag; }
			set
			{
				_columnMarkTag = value;
				OnPropertyChanged(nameof(ColumnMarkTag));
			}
		}

		/// <summary>
		/// 構造フレーム符号タグ
		/// </summary>
		string _framingMarkTag;
		public string FramingMarkTag
		{
			get { return _framingMarkTag; }
			set
			{
				_framingMarkTag = value;
				OnPropertyChanged(nameof(FramingMarkTag));
			}
		}

		/// <summary>
		/// 断面位置(通芯からの距離)mm
		/// </summary>
		double _viewLocation;
		public double ViewLocation
		{
			get { return _viewLocation; }
			set
			{
				_viewLocation = value;
				OnPropertyChanged(nameof(ViewLocation));
			}
		}

		/// <summary>
		/// ビューの奥行mm
		/// </summary>
		double _viewDepth;
		public double ViewDepth
		{
			get { return _viewDepth; }
			set
			{
				_viewDepth = value;
				OnPropertyChanged(nameof(ViewDepth));
			}
		}

		SCALE_TYPE _scaleType;
		public SCALE_TYPE ScaleType
		{
			get { return _scaleType; }
			set
			{
				_scaleType = value;
				OnPropertyChanged(nameof(ScaleType));
			}
		}

		int _scale;
		public int Scale
		{
			get { return _scale; }
			set
			{
				_scale = value;
				OnPropertyChanged(nameof(Scale));
			}
		}


		ViewSettingModel _viewSetting;
		public ViewSettingModel ViewSetting
		{
			get { return _viewSetting; }
			set
			{
				_viewSetting = value;
				OnPropertyChanged(nameof(ViewSetting));
			}
		}

		/// <summary>
		/// コンストラクタ
		/// </summary>
		public EleViewSettingModel()
		{
			ViewSetting = new ViewSettingModel();
		}

	}

	public class RebarViewSettingModel : ViewSettingModel
	{
		int _scale;
		public int Scale
		{
			get { return _scale; }
			set
			{
				_scale = value;
				OnPropertyChanged(nameof(Scale));
			}
		}

		ViewSettingModel _viewSetting;
		public ViewSettingModel ViewSetting
		{
			get { return _viewSetting; }
			set
			{
				_viewSetting = value;
				OnPropertyChanged(nameof(ViewSetting));
			}
		}

		/// <summary>
		/// コンストラクタ
		/// </summary>
		public RebarViewSettingModel()
		{
			ViewSetting = new ViewSettingModel();
		}

	}

	public class HistoryTemplateViewModel : BaseViewModel
	{
		string _template;
		public string Template
		{
			get { return _template; }
			set
			{
				_template = value;
				OnPropertyChanged(nameof(Template));
			}
		}
	}

	public class SettingModel : BaseViewModel
	{
		#region キープラン

		KeyViewSettingModel _keyViewSetting;
		public KeyViewSettingModel KeyViewSetting
		{
			get { return _keyViewSetting; }
			set
			{
				_keyViewSetting = value;
				OnPropertyChanged(nameof(KeyViewSetting));
			}
		}

		#endregion

		#region 軸組図

		EleViewSettingModel _eleViewSetting;
		public EleViewSettingModel EleViewSetting
		{
			get { return _eleViewSetting; }
			set
			{
				_eleViewSetting = value;
				OnPropertyChanged(nameof(EleViewSetting));
			}
		}

		#endregion

		#region 主筋計画図

		RebarViewSettingModel _rebarViewSetting;
		public RebarViewSettingModel RebarViewSetting
		{
			get { return _rebarViewSetting; }
			set
			{
				_rebarViewSetting = value;
				OnPropertyChanged(nameof(RebarViewSetting));
			}
		}
		#endregion

		string _printSetting;
		public string PrintSetting
		{
			get { return _printSetting; }
			set
			{
				_printSetting = value;
				OnPropertyChanged(nameof(PrintSetting));
			}
		}

		List<HistoryTemplateViewModel> _histoyTemplateList;
		public List<HistoryTemplateViewModel> HistoryTemplateList
		{
			get { return _histoyTemplateList; }
			set
			{
				_histoyTemplateList = value;
				OnPropertyChanged(nameof(HistoryTemplateList));
			}
		}

		/// <summary>
		/// コンストラクタ
		/// </summary>
		public SettingModel()
		{
			KeyViewSetting = new KeyViewSettingModel();
			EleViewSetting = new EleViewSettingModel();
			RebarViewSetting = new RebarViewSettingModel();
		}
		

	}
}
