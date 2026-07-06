using Autodesk.Revit.DB;
using FsrpcDiagram.ManagePcColumnPlan.Failure;
using FsrpcDiagram.Models;
using FsrpcDiagram.UI.SourceProvider;
using FsrpcDiagram.UI.ViewModel;
using FsrpcDiagram.Utils;
using System;
using System.Collections.Generic;
using System.Linq;

namespace FsrpcDiagram.ManagePcColumnPlan
{
    /// <summary>
    /// グローバルパラメータ設定クラス
    /// </summary>
    public class PcColumnPlanGlobalParam : PcColumnPlanOpeationBase
    {
        List<GlobalParameter> _paramList;

        public static readonly int OUTER_R_VAL = 4;
        public static readonly int INNER_R_VAL = 4;

        public PcColumnPlanGlobalParam(Document doc) : base(doc)
        {
            _doc = doc;
            _paramList =
                (from ElementId id in GlobalParametersManager.GetAllGlobalParameters(doc).ToList()
                 where (doc.GetElement(id) as GlobalParameter) != null
                 select (doc.GetElement(id) as GlobalParameter)).ToList();
        }

        /// <summary>
        /// プロジェクト単位で値が同じパラメータの設定
        /// </summary>
        /// <param name="commonSetting"></param>
        /// <returns></returns>
        public bool SetProjectGlobalParameter(CommonSettingModel commonSetting)
        {
            try
            {
                using (Transaction t = new Transaction(_doc, Properties.Resources.TRANS_SET_GLOBALPARAM))
                {
                    // Appでwarning削除しているので不要？
                    FailureHandlingOptions failureOpt = t.GetFailureHandlingOptions();
                    UpdatePcColumnPlanFailure failure = new UpdatePcColumnPlanFailure();
                    failureOpt.SetFailuresPreprocessor(failure);
                    t.SetFailureHandlingOptions(failureOpt);

                    t.Start();

                    SetRebarProject(commonSetting);

                    SetGraphicsProject(commonSetting);

                    t.Commit();
                }
            }
            catch (Exception e)
            {
                Utilities.ShowExceptionMessage(e.Message);
                return false;
            }

            return true;
        }

        void SetRebarProject(CommonSettingModel commonSetting)
        {
            object[] vals = new object[]
            {
                commonSetting.HoopTopCoverWidthInnerUnit,	//"帯筋：PC上端かぶり厚",

				commonSetting.HoopJointOuterRadius,			//"帯筋：継手部_外曲げR",
				commonSetting.HoopJointInnerRadius,			//"帯筋：継手部_中曲げR",

				//commonSetting.HoopBottomShearRebarW,		//"帯筋：最下部_せん断補強筋W本数",
				//commonSetting.HoopBottomShearRebarD,		//"帯筋：最下部_せん断補強筋D本数",
			};

            SetParams(REBAR_PROJECT, vals);
        }

        void SetGraphicsProject(CommonSettingModel commonSetting)
        {
            object[] vals = new object[]
            {
                commonSetting.FixedPlateName,       // "定着板：呼び名",
				commonSetting.Chamfering ? 1 : 0,	// "面取り：有無"
			};

            SetParams(GRAPHICS_PROJECT, vals);
        }



        #region　部材図単位

        /// <summary>
        /// 部材図単位で設定
        /// </summary>
        /// <param name="columnData"></param>
        /// <param name="commonSetting"></param>
        /// <returns></returns>
        public bool SetAllGlobalParameter(PcColumnPlanColumnModel columnData, CommonSettingModel commonSetting)
        {
            try
            {
                using (Transaction t = new Transaction(_doc, Properties.Resources.TRANS_SET_GLOBALPARAM))
                {
                    FailureHandlingOptions failureOpt = t.GetFailureHandlingOptions();
                    UpdatePcColumnPlanFailure failure = new UpdatePcColumnPlanFailure();
                    failureOpt.SetFailuresPreprocessor(failure);
                    t.SetFailureHandlingOptions(failureOpt);

                    t.Start();

                    // 拘束グループ設定
                    SetBind(columnData);

                    // 構築グループ設定
                    SetConstructure(columnData, commonSetting);

                    // 鉄筋セットグループ設定
                    SetRebar(columnData, commonSetting);

                    // グラフィックスグループ設定
                    SetGraphics(columnData);

                    // 構造グループ設定
                    SetStructure(columnData);

                    // 寸法グループ設定
                    SetDimension(columnData);

                    // データグループ設定
                    SetData(columnData);

                    t.Commit();
                }
            }
            catch (Exception e)
            {
                Utils.Utilities.ShowExceptionMessage(e.Message);
                return false;
            }

            return true;
        }

        /// <summary>
        /// 拘束グループ設定
        /// </summary>
        /// <param name="columnData"></param>
        void SetBind(PcColumnPlanColumnModel columnData)
        {
            // 下レベルの高さ
            double baseLevelElevation;
            if (columnData.IsSplitTopColumn)
            {
                // 上層柱なら、下層柱の下端を決定した要素のオフセット
                baseLevelElevation = -columnData.SplitBottomColumn.ConvertModel.BaseModel.Offset;
            }
            else
            {
                baseLevelElevation = -columnData.ConvertModel.BaseModel.Offset;
            }

            object[] vals = new object[]
            {
                columnData.UpperLevelElevation - (columnData.BaseLevelElevation - baseLevelElevation),     // FL～FL
			};

            SetParams(BIND, vals);
        }

        /// <summary>
        /// 構築グループ設定
        /// </summary>
        /// <param name="columnData"></param>
        void SetConstructure(PcColumnPlanColumnModel columnData, CommonSettingModel setting)
        {
            object[] vals = new object[]
            {
                columnData.MarkSetting.TopCheckerPlate ? 1 : 0,         // PC：上部チェッカープレート設置
				//columnData.MarkSetting.TopSheaCotterWidthInnerUnit,     // PC：上部シアコッターW
				columnData.MarkSetting.TopSheaCotterTaperInnerUnit,     // PC：上部シアコッターテーパ
				columnData.MarkSetting.TopSheaCotterHeightInnerUnit,    // PC：上部シアコッターH
				columnData.IsCastTopOrBottom ? ColumnUtilities.GetWidth(columnData.Column) : ColumnUtilities.GetDepth(columnData.Column),	// PC：幅	フカシ込み
				columnData.IsCastTopOrBottom ? ColumnUtilities.GetDepth(columnData.Column) : ColumnUtilities.GetWidth(columnData.Column),	// PC：奥行	フカシ込み
				ColumnUtilities.GetHeight(columnData.Column),			// PC：高さ
				UnitUtils.ConvertToInternalUnits(setting.FukashiSize, UnitTypeId.Millimeters),										// PC：フカシ
				//columnData.MarkSetting.BottomSheaCotterWidthInnerUnit,	// PC：下部シアコッターW
				//columnData.MarkSetting.BottomSheaCotterTaperInnerUnit,	// PC：下部シアコッターテーパ
				//columnData.MarkSetting.BottomSheaCotterHeightInnerUnt	// PC：下部シアコッターH

                //251008
				columnData.MarkSetting.SwallowLengthInnerUnit,    // PC：飲み込み長さ
			};

            SetParams(CONSTRUCTURE, vals);
        }

        /// <summary>
        /// 鉄筋セットグループ設定
        /// </summary>
        /// <param name="columnData"></param>
        void SetRebar(PcColumnPlanColumnModel columnData, CommonSettingModel commonSetting)
        {
            FamilySymbol symbol = columnData.Column.Symbol;
            //int hoopXCountTop = symbol.LookupParameter(Utilities.GetMappingTableValue(Const.COLUMN_PARAM_TOP_HOOPXCOUNT)).AsInteger();
            //int hoopYCountTop = symbol.LookupParameter(Utilities.GetMappingTableValue(Const.COLUMN_PARAM_TOP_HOOPYCOUNT)).AsInteger();

            //int hoopXCountBottom = symbol.LookupParameter(Utilities.GetMappingTableValue(Const.COLUMN_PARAM_BOTTOM_HOOPXCOUNT)).AsInteger();
            //int hoopYCountBottom = symbol.LookupParameter(Utilities.GetMappingTableValue(Const.COLUMN_PARAM_BOTTOM_HOOPYCOUNT)).AsInteger();

            // 設定する帯筋本数取得
            GetHoopCount(columnData, out int hoopXCountTopToSet, out int hoopYCountTopToSet, out int hoopXCountBottomToSet, out int hoopYCountBottomToSet);

            // 帯筋形状　帯筋X方向本数が奇数なら中子筋　偶数ならプロジェクト設定
            HOOPSHAPE_TYPE hoopShapeType = (hoopXCountTopToSet % 2 == 1) ? HOOPSHAPE_TYPE.TIE : commonSetting.HoopShapeType;

            object[] vals = new object[]
            {
                GetMainRebarCount(columnData),	//"主筋：本数",
				Utilities.GetRebarDiameter(symbol.LookupParameter(Utilities.GetMappingTableValue(columnData.IsSplitTopColumn ? Const.COLUMN_PARAM_TOP_REBARDIAMETER : Const.COLUMN_PARAM_BOTTOM_REBARDIAMETER)).AsString()),	//"主筋：呼び径", 分割柱の下層柱なら柱頭、その他は柱脚
				symbol.LookupParameter(Utilities.GetMappingTableValue( Const.COLUMN_PARAM_REBARTYPEX)).AsString(),	//"主筋：鉄筋種別",
				UnitUtils.ConvertToInternalUnits(100.0, UnitTypeId.Millimeters),    //"主筋：芯2～芯3_W側",		★ダミー
				UnitUtils.ConvertToInternalUnits(100.0, UnitTypeId.Millimeters),	//"主筋：芯3～芯4_W側",		★ダミー
				UnitUtils.ConvertToInternalUnits(100.0, UnitTypeId.Millimeters),	//"主筋：芯2～芯3_D側",		★ダミー
				UnitUtils.ConvertToInternalUnits(100.0, UnitTypeId.Millimeters),	//"主筋：芯3～芯4_D側",		★ダミー
				columnData.MarkSetting.JointType == Const.JOINT_TYPE.SUPER_UX_SA ? 1 : 0,	//"継手：スーパーUX(SA級)",
				columnData.MarkSetting.JointType == Const.JOINT_TYPE.NX2 ? 1 : 0,			//"継手：NXⅡ",
				//1,	//"継手：↓2-2塩ビ形状",		→設定対象外
				columnData.IsVinylDirectionTopAndBottomPcColumnPlan ? 0 : 1,	//"継手：↓2-2塩ビ向き", ON=左右
				columnData.MarkSetting.CenterDistanceInnerUnit,	//"継手：2-2塩ビ芯_距離",

				hoopShapeType == HOOPSHAPE_TYPE.TIE ? 1 : 0,	//"帯筋：形状_中子筋",		// 「帯筋：主筋部_せん断補強筋W本数」が奇数の場合は「形状_中子筋」となる
				hoopShapeType == HOOPSHAPE_TYPE.CLOSE ? 1 :0,	//"帯筋：形状_溶接閉鎖型",	// 「帯筋：主筋部_せん断補強筋W本数」が奇数の場合は「形状_中子筋」となる

				Utilities.GetRebarDiameter(symbol.LookupParameter(Utilities.GetMappingTableValue(Const.COLUMN_PARAM_TOP_HOOPDIAMETER)).AsString()),	//"帯筋：主筋部_呼び径",
				symbol.LookupParameter(Utilities.GetMappingTableValue(Const.COLUMN_PARAM_TOP_HOOPDIAMETER)).AsString(),	//"帯筋：主筋部_呼び径名",
				hoopXCountTopToSet,		//"帯筋：主筋部_せん断補強筋W本数",
				hoopYCountTopToSet,		//"帯筋：主筋部_せん断補強筋D本数",
				symbol.LookupParameter(Utilities.GetMappingTableValue(Const.COLUMN_PARAM_HOOPSTRENGTH)).AsString(),		//"帯筋：主筋部_鉄筋種別",
				UnitUtils.ConvertToInternalUnits(symbol.LookupParameter(Utilities.GetMappingTableValue(Const.COLUMN_PARAM_TOP_HOOPPITCH)).AsDouble(), UnitTypeId.Millimeters),	//"帯筋：主筋部_ピッチ",
				OUTER_R_VAL,	//"帯筋：主筋部_外曲げR",
				INNER_R_VAL,	//"帯筋：主筋部_中曲げR",

				Utilities.GetRebarDiameter(symbol.LookupParameter(Utilities.GetMappingTableValue(Const.COLUMN_PARAM_BOTTOM_HOOPDIAMETER)).AsString()),	//"帯筋：継手部_呼び径", 
				symbol.LookupParameter(Utilities.GetMappingTableValue(Const.COLUMN_PARAM_BOTTOM_HOOPDIAMETER)).AsString(),	//"帯筋：継手部_呼び径名",
				hoopXCountBottomToSet,	//"帯筋：継手部_せん断補強筋W本数",
				hoopYCountBottomToSet,	//"帯筋：継手部_せん断補強筋D本数",
				symbol.LookupParameter(Utilities.GetMappingTableValue(Const.COLUMN_PARAM_HOOPSTRENGTH)).AsString(),	//"帯筋：継手部_鉄筋種別",
				UnitUtils.ConvertToInternalUnits(symbol.LookupParameter(Utilities.GetMappingTableValue(Const.COLUMN_PARAM_BOTTOM_HOOPPITCH)).AsDouble(), UnitTypeId.Millimeters),	//"帯筋：継手部_ピッチ",

				(columnData.IsCastTopOrBottom ? commonSetting.HoopBottomShearRebarW : commonSetting.HoopBottomShearRebarD),	//"帯筋：最下部_せん断補強筋W本数",
				(columnData.IsCastTopOrBottom ? commonSetting.HoopBottomShearRebarD : commonSetting.HoopBottomShearRebarW), //"帯筋：最下部_せん断補強筋D本数",

				//columnData.MarkSetting.SupplementRebar ? 1 : 0,	//"補助：設置",
				columnData.MarkSetting.SupplementRebarDiameter,	//"補助：呼び径",
				columnData.MarkSetting.SupplementRebarType,	//"補助：鉄筋種別",
			};

            SetParams(REBAR, vals);
        }

        void GetHoopCount(PcColumnPlanColumnModel columnData, out int hoopXCountTopToSet, out int hoopYCountTopToSet, out int hoopXCountBottomToSet, out int hoopYCountBottomToSet)
        {
            FamilySymbol symbol = columnData.Column.Symbol;
            int hoopXCountTop = symbol.LookupParameter(Utilities.GetMappingTableValue(Const.COLUMN_PARAM_TOP_HOOPXCOUNT)).AsInteger();
            int hoopYCountTop = symbol.LookupParameter(Utilities.GetMappingTableValue(Const.COLUMN_PARAM_TOP_HOOPYCOUNT)).AsInteger();

            int hoopXCountBottom = symbol.LookupParameter(Utilities.GetMappingTableValue(Const.COLUMN_PARAM_BOTTOM_HOOPXCOUNT)).AsInteger();
            int hoopYCountBottom = symbol.LookupParameter(Utilities.GetMappingTableValue(Const.COLUMN_PARAM_BOTTOM_HOOPYCOUNT)).AsInteger();

            hoopXCountTopToSet = columnData.IsCastTopOrBottom ? hoopXCountTop : hoopYCountTop;
            hoopYCountTopToSet = columnData.IsCastTopOrBottom ? hoopYCountTop : hoopXCountTop;
            hoopXCountBottomToSet = columnData.IsCastTopOrBottom ? hoopXCountBottom : hoopYCountBottom;
            hoopYCountBottomToSet = columnData.IsCastTopOrBottom ? hoopYCountBottom : hoopXCountBottom;
        }

        /// <summary>
        /// 主筋本数合計
        /// </summary>
        /// <param name="columnData"></param>
        /// <returns></returns>
        int GetMainRebarCount(PcColumnPlanColumnModel columnData)
        {
            bool bTop = columnData.LayerType == Const.LAYER_TYPE.TOP;

            int X1 = columnData.Column.Symbol.LookupParameter(Utilities.GetMappingTableValue(bTop ? Const.COLUMN_PARAM_TOP_X1COUNT : Const.COLUMN_PARAM_BOTTOM_X1COUNT)).AsInteger();
            int Y1 = columnData.Column.Symbol.LookupParameter(Utilities.GetMappingTableValue(bTop ? Const.COLUMN_PARAM_TOP_Y1COUNT : Const.COLUMN_PARAM_BOTTOM_Y1COUNT)).AsInteger();
            int X2 = columnData.Column.Symbol.LookupParameter(Utilities.GetMappingTableValue(bTop ? Const.COLUMN_PARAM_TOP_X2COUNT : Const.COLUMN_PARAM_BOTTOM_X2COUNT)).AsInteger();
            int Y2 = columnData.Column.Symbol.LookupParameter(Utilities.GetMappingTableValue(bTop ? Const.COLUMN_PARAM_TOP_Y2COUNT : Const.COLUMN_PARAM_BOTTOM_Y2COUNT)).AsInteger();
            
            // 副主筋の本数を追加
            int XSub2 = columnData.Column.Symbol.LookupParameter(bTop ?  "柱頭_X方向2段副主筋本数" : "柱脚_X方向2段副主筋本数").AsInteger();
            int YSub2 = columnData.Column.Symbol.LookupParameter(bTop ?  "柱頭_Y方向2段副主筋本数" : "柱脚_Y方向2段副主筋本数").AsInteger();


            if (X2 == 2) {
                X2 += XSub2;
            }
            if (Y2 == 2) {
                Y2 += YSub2;
            }

            return X1 * 2 + Y1 * 2 - 4 +
                ((X2 > 2) ? (X2 - 2) * 2 : 0) +
                ((Y2 > 4) ? (Y2 - 4) * 2 : 0);

        }

        /// <summary>
        /// グラフィックスグループ設定
        /// </summary>
        /// <param name="columnData"></param>
        void SetGraphics(PcColumnPlanColumnModel columnData)
        {
            bool bFix = false;

            if (columnData.LayerType == Const.LAYER_TYPE.TOP)
                bFix = true;
            else if (columnData.OriginalLayerType == Const.LAYER_TYPE.BOTTOMANDTOP)
            {
                // 元の柱が最下層且つ最上層で
                // 分割柱の上層柱か、分割されていない柱→ON
                if (columnData.IsSplitTopColumn)
                    bFix = true;
                else if (!columnData.IsSplitTopColumn && !columnData.IsSplitBottomColumn)
                    bFix = true;
            }

            object[] vals = new object[]
            {
                bFix ? 1 :0,
            };
            SetParams(GRAPHICS, vals);
        }

        /// <summary>
        /// 構造グループ設定
        /// </summary>
        /// <param name="columnData"></param>
        void SetStructure(PcColumnPlanColumnModel columnData)
        {
            object[] vals = new object[]
            {
                columnData.Mark,								//"構造符号",
				columnData.IsCastTopOrBottom ? ColumnUtilities.GetWidth(columnData.Column) : ColumnUtilities.GetDepth(columnData.Column),	//"構造断面寸法W",
				columnData.IsCastTopOrBottom ? ColumnUtilities.GetDepth(columnData.Column) : ColumnUtilities.GetWidth(columnData.Column),	//"構造断面寸法D",
			};

            SetParams(STRUCTURE, vals);
        }

        /// <summary>
        /// 寸法グループ設定
        /// </summary>
        /// <param name="columnData"></param>
        void SetDimension(PcColumnPlanColumnModel columnData)
        {
            double throuthLength = columnData.Column.LookupParameter(Const.REBAR_PARAM_THROUGHLENGTH).AsDouble();
            double cutoffLength = columnData.Column.LookupParameter(Const.REBAR_PARAM_CUTOFFLENGTH).AsDouble();

            // 中止まり筋長さがない場合は通し筋長さを設定しておく。
            if (cutoffLength == 0)
                cutoffLength = throuthLength;

            object[] vals = new object[]
            {
                throuthLength,		//"主筋：1-1長さ",		// 通し筋長さ
				throuthLength,		//"主筋：2-1長さ",		// 通し筋長さ
				(columnData.Is3_1Cut == false) ? throuthLength : cutoffLength,//"主筋：3-1長さ",
				(columnData.Is3_2Cut == false) ? throuthLength : cutoffLength,//"主筋：3-2長さ",
				(columnData.Is4_1Cut == false) ? throuthLength : cutoffLength,//"主筋：4-1長さ",
				(columnData.Is4_2Cut == false) ? throuthLength : cutoffLength,//"主筋：4-2長さ",
				throuthLength,		//"主筋：1-2長さ",		// 通し筋長さ
				(columnData.Is2_2Cut == false) ? throuthLength : cutoffLength,//"主筋：2-2長さ",
				(columnData.Is1_3Cut == false) ? throuthLength : cutoffLength,//"主筋：1-3長さ",
				(columnData.Is1_4Cut == false) ? throuthLength : cutoffLength,//"主筋：1-4長さ",
				(columnData.Is2_3Cut == false) ? throuthLength : cutoffLength,//"主筋：2-3長さ",
				(columnData.Is2_4Cut == false) ? throuthLength : cutoffLength,//"主筋：2-4長さ",
				(columnData.IsX1CenterCut == false) ? throuthLength : cutoffLength,//"主筋：奇数時X1段筋_長さ",
				(columnData.IsX2CenterCut == false) ? throuthLength : cutoffLength,//"主筋：奇数時X2段筋_長さ",
				(columnData.IsY1CenterCut == false) ? throuthLength : cutoffLength,//"主筋：奇数時Y1段筋_長さ",
				(columnData.IsY2CenterCut == false) ? throuthLength : cutoffLength,//"主筋：奇数時Y2段筋_長さ",
			};

            SetParams(DIMENSION, vals);
        }

        /// <summary>
        ///  データグループ設定
        /// </summary>
        /// <param name="columnData"></param>
        void SetData(PcColumnPlanColumnModel columnData)
        {
            double offset = GetOffset(columnData);
            object[] vals = new object[]
            {
                offset + ColumnUtilities.GetHeight(columnData.Column)/2,//	"中間部断面位置",
				offset + ColumnUtilities.GetHeight(columnData.Column) - Const.PCCOLUMNPLAN_RABARTOPLEVELHEIGHT_FROMCOLUMNTOP, // "柱頭部断面高さ",
				offset + columnData.Column.LookupParameter(Const.REBAR_PARAM_THROUGHLENGTH).AsDouble() +Const.PCCOLUMNPLAN_TOPLEVELHEIGHT_ADJUST // "上面位置",
			};

            SetParams(DATA, vals);
        }
        #endregion

        #region グローバルパラメータ名称定義

        // 拘束
        public string[] BIND =
        {
            "FL～FL",
        };

        // 構築
        public static string[] CONSTRUCTURE =
        {
            "PC：上部チェッカープレート設置", // [0]
			//"PC：上部シアコッターW",       
			"PC：上部シアコッターテーパ",     // [1]
            "PC：上部シアコッターH",          // [2]
            "PC：幅",                         // [3]
            "PC：奥行",                       // [4]
            "PC：高さ",                       // [5]
            "PC：フカシ",                     // [6]
			//"PC：下部シアコッターW",
			//"PC：下部シアコッターテーパ",
			//"PC：下部シアコッターH",
		};

        // 鉄筋セット
        public static string[] REBAR =
        {
            "主筋：本数",                     //  [0]
            "主筋：呼び径",                   //  [1]
            "主筋：鉄筋種別",                 //  [2]
            "主筋：芯2～芯3_W側",             //  [3]
            "主筋：芯3～芯4_W側",             //  [4]
            "主筋：芯2～芯3_D側",             //  [5]
            "主筋：芯3～芯4_D側",             //  [6]
            "継手：スーパーUX(SA級)",         //  [7]
            "継手：NXⅡ",                     //  [8]
			//"継手：↓2-2塩ビ形状",
			"継手：↓2-2塩ビ向き",            //  [9]
            "継手：2-2塩ビ芯_距離",           // [10]

            "帯筋：形状_中子筋",		      // [11]  // 「帯筋：主筋部_せん断補強筋W本数」が奇数の場合は「形状_中子筋」となる
			"帯筋：形状_溶接閉鎖型",	      // [12]  // 「帯筋：主筋部_せん断補強筋W本数」が奇数の場合は「形状_中子筋」となる

			"帯筋：主筋部_呼び径",            // [13]
            "帯筋：主筋部_呼び径名",          // [14]
            "帯筋：主筋部_せん断補強筋W本数", // [15]
            "帯筋：主筋部_せん断補強筋D本数", // [16]
            "帯筋：主筋部_鉄筋種別",          // [17]
            "帯筋：主筋部_ピッチ",            // [18]
            "帯筋：主筋部_外曲げR",           // [19]
            "帯筋：主筋部_中曲げR",           // [20]

            "帯筋：継手部_呼び径",            // [21]
            "帯筋：継手部_呼び径名",          // [22]
            "帯筋：継手部_せん断補強筋W本数", // [23]
            "帯筋：継手部_せん断補強筋D本数", // [24]
            "帯筋：継手部_鉄筋種別",          // [25]
            "帯筋：継手部_ピッチ",            // [26]

            "帯筋：最下部_せん断補強筋W本数", // [27]
            "帯筋：最下部_せん断補強筋D本数", // [28]

            //"補助：設置",                     // [29]
            "補助：呼び径",                   // [30]
            "補助：鉄筋種別",                 // [31]
        };

        // 鉄筋セット　プロジェクト単位
        public string[] REBAR_PROJECT =
        {
            "帯筋：PC上端かぶり厚",           // [0]

            "帯筋：継手部_外曲げR",           // [1]
            "帯筋：継手部_中曲げR",           // [2]

			//"帯筋：最下部_せん断補強筋W本数",
			//"帯筋：最下部_せん断補強筋D本数",
		};

        // グラフィックス
        public string[] GRAPHICS =
        {
            "定着板：設置",
        };

        // グラフィックス　プロジェクト単位
        public string[] GRAPHICS_PROJECT =
        {
            "定着板：呼び名",                 // [0]
            "面取り：有無"                    // [1]
        };

        // 構造
        public string[] STRUCTURE =
        {
            "構造符号",                       // [0]
            "構造断面寸法W",                  // [1]
            "構造断面寸法D",                  // [2]
        };

        // 寸法
        public string[] DIMENSION =
        {
            "主筋：1-1長さ",                  //  [0]
            "主筋：2-1長さ",                  //  [1]
            "主筋：3-1長さ",                  //  [2]
            "主筋：3-2長さ",                  //  [3]
            "主筋：4-1長さ",                  //  [4]
            "主筋：4-2長さ",                  //  [5]
            "主筋：1-2長さ",                  //  [6]
            "主筋：2-2長さ",                  //  [7]
            "主筋：1-3長さ",                  //  [8]
            "主筋：1-4長さ",                  //  [9]
            "主筋：2-3長さ",                  // [10]
            "主筋：2-4長さ",                  // [11]
            "主筋：奇数時X1段筋_長さ",        // [12]
            "主筋：奇数時X2段筋_長さ",        // [13]
            "主筋：奇数時Y1段筋_長さ",        // [14]
            "主筋：奇数時Y2段筋_長さ",        // [15]
        };

        // データ
        public string[] DATA =
        {
            "中間部断面位置",                 // [0]
            "柱頭部断面高さ",                 // [1]
            "上面位置",                       // [2]
        };

        #endregion


        void SetParams(string[] paramNameList, object[] vals)
        {
            for (int i = 0; i < paramNameList.Length; i++)
            {
                GlobalParameter param = _paramList.Find(x => x.Name == paramNameList[i]);
                try
                {
                    if (vals[i].GetType() == typeof(double))
                    {
                        DoubleParameterValue dVal = new DoubleParameterValue((double)vals[i]);
                        param.SetValue(dVal);
                    }
                    else if (vals[i].GetType() == typeof(int))
                    {
                        IntegerParameterValue iVal = new IntegerParameterValue((int)vals[i]);
                        param.SetValue(iVal);
                    }
                    else if (vals[i].GetType() == typeof(string))
                    {
                        StringParameterValue sVal = new StringParameterValue((string)vals[i]);
                        param.SetValue(sVal);
                    }
                }
                catch (Exception e)
                {
                    Utilities.ShowExceptionMessage(e.Message);
#if DEBUG
					Utilities.ShowExceptionMessage(param.Name);
#endif
                }
            }
        }

        public int GetIntVal(string paramName)
        {
            GlobalParameter param = _paramList.Find(x => x.Name == paramName);
            if (param == null || param.GetValue() is IntegerParameterValue val == false)
                return default(int);
            return val.Value;
        }

        public double GetDoubleVal(string paramName)
        {
            GlobalParameter param = _paramList.Find(x => x.Name == paramName);
            if (param == null || param.GetValue() is DoubleParameterValue val == false)
                return default(double);
            return val.Value;
        }

        public string GetStringVal(string paramName)
        {
            GlobalParameter param = _paramList.Find(x => x.Name == paramName);
            if (param == null || param.GetValue() is StringParameterValue val == false)
                return string.Empty;
            return val.Value;
        }
    }
}
