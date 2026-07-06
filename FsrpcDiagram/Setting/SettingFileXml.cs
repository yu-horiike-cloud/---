using FsrpcDiagram.UI.ViewModel;
using FsrpcDiagram.Utils;
using System.IO;
using System.Xml;

namespace FsrpcDiagram.Setting
{
	class SettingFileXml : XmlFile
	{
		#region 定数

		//readonly string FILENAME = "SettingFile.xml";

		readonly string ELEM_ROOT = "FsrpcDiagramSetting";
		readonly string ELEM_KEYPLAN = "Keyplan";
		readonly string ELEM_ELEVATION = "Elevation";
		readonly string ELEM_REBAR = "Rebar";
		readonly string ELEM_PCCOLUMNPLAN = "PcColumnPlan";

		//readonly string ELEM_VIEWTEMPLATE = "ViewTemplate";
		//readonly string ELEM_TITLEBLOCK = "TitleBlock";
		readonly string ELEM_DIMENSION = "Dimension";

		readonly string ELEM_ZOOMCOEFF = "ZoomCoeff";

		readonly string ELEM_COLUMNTAG = "ColumnTag";
		readonly string ELEM_FRAMINGTAG = "FramingTag";
		readonly string ELEM_VIEWLOCATION = "ViewLocation";
		readonly string ELEM_VIEWDEPTH = "ViewDepth";

		readonly string ELEM_SCALETYPE = "ScaleType";
		readonly string ELEM_SCALE = "Scale";

		readonly string ELEM_PRINTSETTING = "PrintSetting";

		#endregion


		public bool LoadSetting(out SettingModel setting)
		{
			setting = new SettingModel();

			if(!OpenFile(GetFileName(), ELEM_ROOT, out XmlDocument xmlDoc, out XmlElement root))
				return false;

			// キープラン情報
			if (!LoadKeyplanSetting(root.SelectSingleNode(ELEM_KEYPLAN), out KeyViewSettingModel keySetting))
				return false;
			setting.KeyViewSetting = keySetting;

			// 軸組図情報
			if (!LoadElevationSetting(root.SelectSingleNode(ELEM_ELEVATION), out EleViewSettingModel eleSetting))
				return false;
			setting.EleViewSetting = eleSetting;

			// 主筋計画図情報
			if (!LoadRebarSetting(root.SelectSingleNode(ELEM_REBAR), out RebarViewSettingModel rebarSetting))
				return false;
			setting.RebarViewSetting = rebarSetting;

			// PC柱製作図情報
			if (!LoadPcColumnPlanSetting(root.SelectSingleNode(ELEM_PCCOLUMNPLAN), out string printSetting))
				return false;
			setting.PrintSetting = printSetting;


			return true;
		}

		bool LoadKeyplanSetting(XmlNode parent, out KeyViewSettingModel keySetting)
		{
			keySetting = new KeyViewSettingModel();
			
			// デフォルメ倍率
			keySetting.ZoomCoeff = GetElementAsDouble(parent, ELEM_ZOOMCOEFF);

			if (!LoadViewSetting(parent, out ViewSettingModel viewSetting))
				return false;

			keySetting.ViewSetting = viewSetting;

			return true;
		}

		bool LoadElevationSetting(XmlNode parent, out EleViewSettingModel eleSetting)
		{
			eleSetting = new EleViewSettingModel();

			// 構造柱タグ
			eleSetting.ColumnMarkTag = GetElementAsString(parent, ELEM_COLUMNTAG);

			// 構造フレームタグ
			eleSetting.FramingMarkTag = GetElementAsString(parent, ELEM_FRAMINGTAG);

			// 断面位置
			eleSetting.ViewLocation = GetElementAsDouble(parent, ELEM_VIEWLOCATION);

			// ビュー奥行
			eleSetting.ViewDepth = GetElementAsDouble(parent, ELEM_VIEWDEPTH);

			// 縮尺タイプ
			eleSetting.ScaleType = (EleViewSettingModel.SCALE_TYPE)GetElementAsInt(parent, ELEM_SCALETYPE);

			// 縮尺
			eleSetting.Scale = GetElementAsInt(parent, ELEM_SCALE);
	

			if (!LoadViewSetting(parent, out ViewSettingModel viewSetting))
				return false;

			eleSetting.ViewSetting = viewSetting;
			return true;
		}

		bool LoadRebarSetting(XmlNode parent, out RebarViewSettingModel rebarSetting)
		{
			rebarSetting = new RebarViewSettingModel();

			// 縮尺
			rebarSetting.Scale = GetElementAsInt(parent, ELEM_SCALE);

			if (!LoadViewSetting(parent, out ViewSettingModel viewSetting))
				return false;
			rebarSetting.ViewSetting = viewSetting;

			return true;
		}

		bool LoadViewSetting(XmlNode parent, out ViewSettingModel viewSetting)
		{
			viewSetting = new ViewSettingModel();

			// 寸法
			viewSetting.DimensionName = GetElementAsString(parent, ELEM_DIMENSION);

			return true;
		}

		bool LoadPcColumnPlanSetting(XmlNode parent, out string printSetting)
		{
			printSetting = GetElementAsString(parent, ELEM_PRINTSETTING);

			return true;
		}


		public bool SaveSetting(SettingModel setting)
		{
			string fileName = GetFileName();

			if (!CreateFile(fileName, out XmlDocument xmlDoc, out XmlElement root))
				return false;

			// ROOT下の要素を全削除
			root.RemoveAll();

			// キープラン情報保存
			if (!SaveKeyplanSetting(xmlDoc, root, setting.KeyViewSetting))
				return false;
			
			// 軸組図情報保存
			if (!SaveElevationSetting(xmlDoc, root, setting.EleViewSetting))
				return false;

			// 主筋計画図情報保存
			if (!SaveRebarSetting(xmlDoc, root, setting.RebarViewSetting))
				return false;

			// PC柱製作図情報保存
			if (!SavePcColumnPlanSetting(xmlDoc, root, setting.PrintSetting))
				return false;

			xmlDoc.Save(fileName);

			return true;
		}

		bool SaveKeyplanSetting(XmlDocument xmlDoc, XmlElement root, KeyViewSettingModel keySetting)
		{
			XmlElement keyElem = xmlDoc.CreateElement(ELEM_KEYPLAN);
			root.AppendChild(keyElem);

			// デフォルメ
			AppendElement(xmlDoc, keyElem, ELEM_ZOOMCOEFF, keySetting.ZoomCoeff);

			return SaveViewSetting(xmlDoc, keyElem, keySetting.ViewSetting); ;
		}

		bool SaveElevationSetting(XmlDocument xmlDoc, XmlElement root, EleViewSettingModel eleSetting)
		{
			XmlElement eleElem = xmlDoc.CreateElement(ELEM_ELEVATION);
			root.AppendChild(eleElem);

			// 構造柱タグ
			AppendElement(xmlDoc, eleElem, ELEM_COLUMNTAG, eleSetting.ColumnMarkTag);

			// 構造フレームタグ
			AppendElement(xmlDoc, eleElem, ELEM_FRAMINGTAG, eleSetting.FramingMarkTag);

			// 断面位置
			AppendElement(xmlDoc, eleElem, ELEM_VIEWLOCATION, eleSetting.ViewLocation);

			// ビュー奥行
			AppendElement(xmlDoc, eleElem, ELEM_VIEWDEPTH, eleSetting.ViewDepth);

			// 縮尺タイプ
			AppendElement(xmlDoc, eleElem, ELEM_SCALETYPE, (int)eleSetting.ScaleType);

			// 縮尺
			AppendElement(xmlDoc, eleElem, ELEM_SCALE, eleSetting.Scale);


			return SaveViewSetting(xmlDoc, eleElem, eleSetting.ViewSetting);
		}

		bool SaveRebarSetting(XmlDocument xmlDoc, XmlElement root, RebarViewSettingModel rebarSetting)
		{
			XmlElement rebarElem = xmlDoc.CreateElement(ELEM_REBAR);
			root.AppendChild(rebarElem);

			// 縮尺
			AppendElement(xmlDoc, rebarElem, ELEM_SCALE, rebarSetting.Scale);

			return SaveViewSetting(xmlDoc, rebarElem, rebarSetting.ViewSetting);
		}

		bool SaveViewSetting(XmlDocument xmlDoc, XmlElement elem, ViewSettingModel viewSetting)
		{
			//// ビューテンプレート
			//AppendElement(xmlDoc, elem, ELEM_VIEWTEMPLATE, viewSetting.ViewTemp);

			//// 図面枠
			//AppendElement(xmlDoc, elem, ELEM_TITLEBLOCK, viewSetting.TitleBlock);

			// 寸法
			AppendElement(xmlDoc, elem, ELEM_DIMENSION, viewSetting.DimensionName);

			return true;
		}

		bool SavePcColumnPlanSetting(XmlDocument xmlDoc, XmlElement root, string printSetting)
		{
			XmlElement pcColumnElem = xmlDoc.CreateElement(ELEM_PCCOLUMNPLAN);
			root.AppendChild(pcColumnElem);

			AppendElement(xmlDoc, pcColumnElem, ELEM_PRINTSETTING, printSetting);

			return true;
		}

		bool CreateFile(string fileName, out XmlDocument xmlDoc, out XmlElement root)
		{
			if (File.Exists(fileName))
			{
				return OpenFile(fileName, ELEM_ROOT, out xmlDoc, out root);
			}

			xmlDoc = new XmlDocument();
			XmlDeclaration xmlDec = xmlDoc.CreateXmlDeclaration("1.0", "UTF-8", null);
			xmlDoc.AppendChild(xmlDec);

			root = xmlDoc.CreateElement(ELEM_ROOT);
			xmlDoc.AppendChild(root);

			return true;
		}

		public bool CreateEmptyIfNotExist()
		{
			string fileName = GetFileName();

			if (!CreateFile(fileName, out XmlDocument xmlDoc, out XmlElement root))
				return false;

			xmlDoc.Save(fileName);

			return true;
		}

		string GetFileName()
		{
			return Path.Combine(FileManager.GetSettingFolderPath(), Const.SETTINGFILE_NAME);
		}

	}
}
