
using Autodesk.Revit.DB;
using System.Collections.Generic;

namespace FsrpcDiagram.Utils
{
    public static class Const
    {
        #region 共有パラメータ

        public static string SHAREDPARAM_FILENAME = "FsrpcSharedParam.txt";
        public static string SHAREDPARAM_GROUP_KEYPLAN = "keyplan";
        public static string SHAREDPARAM_GROUP_REBAR = "rebar";
        public static string SHAREDPARAM_GROUP_PCCOLUMNPLAN = "pccolumnplan";
        #endregion

        public static string COLUMN_PARAM_MARK = "符号";
        public static string COLUMN_PARAM_MARK2 = "符号2";
        public static string COLUMN_PARAM_GROUP_MEMBER = "■";
        public static string COLUMN_PARAM_NOT_GROUP_MEMBER = "□";
        public static string PCNAME_UPPER_COLUMN = "A";
        public static string PCNAME_LOWER_COLUMN = "B";
        public static string HIGH_STRENGTH_HOOP = "S";

        /// <summary>
        /// 構造柱鉄筋径パラメータ
        /// </summary>
        public static string COLUMN_PARAM_TOP_REBARDIAMETER = "柱頭_主筋径";
        //public static string COLUMN_PARAM_TOP_SUBREBARDIAMETER = "柱頭_副主筋径";
        public static string COLUMN_PARAM_TOP_HOOPDIAMETER = "柱頭_帯筋径";
        public static string COLUMN_PARAM_TOP_X1COUNT = "柱頭_X方向1段主筋本数";
        public static string COLUMN_PARAM_TOP_X2COUNT = "柱頭_X方向2段主筋本数";
        public static string COLUMN_PARAM_TOP_SUBX2COUNT = "柱頭_X方向2段副主筋本数";
        public static string COLUMN_PARAM_TOP_Y1COUNT = "柱頭_Y方向1段主筋本数";
        public static string COLUMN_PARAM_TOP_Y2COUNT = "柱頭_Y方向2段主筋本数";
        public static string COLUMN_PARAM_TOP_SUBY2COUNT = "柱頭_Y方向2段副主筋本数";

        public static string COLUMN_PARAM_BOTTOM_REBARDIAMETER = "柱脚_主筋径";
        //public static string COLUMN_PARAM_BOTTOM_SUBREBARDIAMETER = "柱脚_副主筋径";
        public static string COLUMN_PARAM_BOTTOM_HOOPDIAMETER = "柱脚_帯筋径";
        public static string COLUMN_PARAM_BOTTOM_X1COUNT = "柱脚_X方向1段主筋本数";
        public static string COLUMN_PARAM_BOTTOM_X2COUNT = "柱脚_X方向2段主筋本数";
        public static string COLUMN_PARAM_BOTTOM_SUBX2COUNT = "柱脚_X方向2段副主筋本数";
        public static string COLUMN_PARAM_BOTTOM_Y1COUNT = "柱脚_Y方向1段主筋本数";
        public static string COLUMN_PARAM_BOTTOM_Y2COUNT = "柱脚_Y方向2段主筋本数";
        public static string COLUMN_PARAM_BOTTOM_SUBY2COUNT = "柱脚_Y方向2段副主筋本数";


        public static string COLUMN_PARAM_TOP_HOOPXCOUNT = "柱頭_帯筋X方向本数";
        public static string COLUMN_PARAM_TOP_HOOPYCOUNT = "柱頭_帯筋Y方向本数";
        public static string COLUMN_PARAM_TOP_HOOPPITCH = "柱頭_帯筋ピッチ";

        public static string COLUMN_PARAM_BOTTOM_HOOPXCOUNT = "柱脚_帯筋X方向本数";
        public static string COLUMN_PARAM_BOTTOM_HOOPYCOUNT = "柱脚_帯筋Y方向本数";
        public static string COLUMN_PARAM_BOTTOM_HOOPPITCH = "柱脚_帯筋ピッチ";

        public static string COLUMN_PARAM_REBARTYPEX = "主筋_種類の記号";
        //public static string COLUMN_PARAM_SUBREBARTYPEX = "副主筋_種類の記号";
        public static string COLUMN_PARAM_HOOPSTRENGTH = "帯筋_種類の記号";

        public static string COLUMN_PARAM_CORECOUNT = "芯鉄筋本数";

        /// <summary>
        /// 寸法作成間隔
        /// </summary>
        public static double DIMENSION_INTERVAL = UnitUtils.ConvertToInternalUnits(5, UnitTypeId.Millimeters);

        #region キープラン関連

        /// <summary>
        /// キープランビュー名称フォーマット
        /// {0}：階名称
        /// </summary>
        public static string KEYPLAN_VIEWNAME_FMT = "キープラン_{0}";

        /// <summary>
        /// キープランシート名称フォーマット
        /// {0}：シート番号
        /// </summary>
        public static string KEYPLAN_SHEETNO_FMT = "キープラン{0:D3}";

        /// <summary>
        /// キープランシート発行目的
        /// </summary>
        public static string KEYPLAN_SHEET_PURPOSE = "キープラン";

        /// <summary>
        /// キープランビュー用ファミリ
        /// </summary>
        public static string KEYPLAN_COLUMN_FAMILYNAME = "FSRPC_キープラン_柱";
        public static string KEYPLAN_TAG_FAMILYNAME = "FSRPC_キープラン_柱タグ";
        public static string KEYPLAN_MARKTAG_FAMILYNAME = "FSRPC_キープラン_柱符号タグ";
        public static string KEYPLAN_TITLEBLOCK_FAMILYNAME = "FSRPC_キープラン_図面枠";

        /// <summary>
        /// キープランビュー用ビューテンプレート名称
        /// </summary>
        public static string KEYPLAN_VIEWTEMPLATENAME = "FSRPC_キープラン";
        public static string COLUMNMAINREBAR_KEYPLAN_VIEWTEMPLATENAME = "FSRPC_主筋計画図キープラン";

        /// <summary>
        /// 通芯非表示フィルタ名称
        /// </summary>
        public static string KEYPLAN_GRID_FILTERNAME = "FSRPC_キープラン_通芯フィルタ";

        /// <summary>
        /// キープランシート枠サイズ
        /// </summary>
        public static BoundingBoxXYZ KEYPLAN_TITLEBLOCK_BOX = new BoundingBoxXYZ()
        {
            Min = new XYZ(0.0419947395554842, 0.0710483928934793, 0),
            Max = new XYZ(1.35439141707823, 0.940690352418249, 0)
        };

        /// <summary>
        /// キープランシートのビュー貼り付け位置
        /// </summary>
        public static XYZ KEYPLAN_VIEW_SHEETPOSITION = new XYZ(
            (KEYPLAN_TITLEBLOCK_BOX.Max.X + KEYPLAN_TITLEBLOCK_BOX.Min.X) / 2,
            (KEYPLAN_TITLEBLOCK_BOX.Max.Y + KEYPLAN_TITLEBLOCK_BOX.Min.Y) / 2,
            0);

        /// <summary>
        /// キープランビューの縮尺使用可能タイプ
        /// </summary>
        public static int[] KEYPLAN_SCALE_TYPE =
        {
            400,
            500,
            600,
            700,
            800,
            900,
            1000
        };

        public static double KEYPLAN_SCALE_MULTIPLE_MIN = 2.5;
        public static double KEYPLAN_SCALE_MULTIPLE_MAX = 12.5;
        public static double KEYPLAN_SCALE_MULTIPLE_STEP = 0.25;

        public static string KEYPLAN_COLUMN_FAMILYTYPE_CASTTOP = "打設方向_上";
        public static string KEYPLAN_COLUMN_FAMILYTYPE_CASTBOTTOM = "打設方向_下";
        public static string KEYPLAN_COLUMN_FAMILYTYPE_CASTLEFT = "打設方向_左";
        public static string KEYPLAN_COLUMN_FAMILYTYPE_CASTRIGHT = "打設方向_右";

        public static string KEYPLAN_PARAM_CAST_TOP = "・上";
        public static string KEYPLAN_PARAM_CAST_LEFT = "・左";
        public static string KEYPLAN_PARAM_CAST_BOTTOM = "・下";
        public static string KEYPLAN_PARAM_CAST_RIGHT = "・右";

        public static string KEYPLAN_PARAM_CORNER_LEFTTOP = "・左上";
        public static string KEYPLAN_PARAM_CORNER_RIGHTTOP = "・右上";
        public static string KEYPLAN_PARAM_CORNER_LEFTBOTTOM = "・左下";
        public static string KEYPLAN_PARAM_CORNER_RIGHTBOTTOM = "・右下";

        public static string KEYPLAN_PARAM_WIDTH = "幅";
        public static string KEYPLAN_PARAM_LENGTH = "奥行";
        public static string KEYPLAN_PARAM_CORNER_LENGTH = "コーナーガード一辺";
        public static string KEYPLAN_PARAM_CAST_SIZE = "打設方向サイズ調整";

        public static string KEYPLAN_PARAM_CORNER_HEIGHT = "コーナーガード高さ";

        public static string KEYPLAN_PARAM_PCNAME = "部材名称";
        public static string KEYPLAN_PARAM_PCNAME_TAG = "部材名称_表示";

        public static string KEYPLAN_PARAM_LINKCOLUMNID = "リンク構造柱ID";

        // 上下に分割用
        public static string KEYPLAN_PARAM_COLUMNSPLIT = "上下に分割";
        public static string KEYPLAN_PARAM_SPLITHEIGHT = "分割高さ";

        public static string COLUMN_PARAM_CASTDIRECTION = "打設方向";

        public static string COLUMN_PARAM_CORNER_LEFTTOP = "コーナーガード左上";
        public static string COLUMN_PARAM_CORNER_RIGHTTOP = "コーナーガード右上";
        public static string COLUMN_PARAM_CORNER_LEFTBOTTOM = "コーナーガード左下";
        public static string COLUMN_PARAM_CORNER_RIGHTBOTTOM = "コーナーガード右下";

        // 打設方向の値
        public static string COLUMN_PARAMVAL_CASTDIRECTION_TOP = "上";
        public static string COLUMN_PARAMVAL_CASTDIRECTION_LEFT = "左";
        public static string COLUMN_PARAMVAL_CASTDIRECTION_BOTTOM = "下";
        public static string COLUMN_PARAMVAL_CASTDIRECTION_RIGHT = "右";

        /// <summary>
        /// 打設方向
        /// </summary>
        public enum CASTDIRECTION_TYPE
        {
            INVALID = -1,
            TOP = 0,
            LEFT,
            BOTTOM,
            RIGHT
        }
        public static CASTDIRECTION_TYPE GetCastDirection(string val)
        {
            if (val == COLUMN_PARAMVAL_CASTDIRECTION_TOP)
                return CASTDIRECTION_TYPE.TOP;
            else if (val == COLUMN_PARAMVAL_CASTDIRECTION_LEFT)
                return CASTDIRECTION_TYPE.LEFT;
            else if (val == COLUMN_PARAMVAL_CASTDIRECTION_BOTTOM)
                return CASTDIRECTION_TYPE.BOTTOM;
            else if (val == COLUMN_PARAMVAL_CASTDIRECTION_RIGHT)
                return CASTDIRECTION_TYPE.RIGHT;

            return CASTDIRECTION_TYPE.BOTTOM;
        }

        public static string GetCastDirectionVal(CASTDIRECTION_TYPE type)
        {
            switch (type)
            {
                case CASTDIRECTION_TYPE.TOP:
                    return COLUMN_PARAMVAL_CASTDIRECTION_TOP;

                case CASTDIRECTION_TYPE.LEFT:
                    return COLUMN_PARAMVAL_CASTDIRECTION_LEFT;

                case CASTDIRECTION_TYPE.BOTTOM:
                default:
                    return COLUMN_PARAMVAL_CASTDIRECTION_BOTTOM;

                case CASTDIRECTION_TYPE.RIGHT:
                    return COLUMN_PARAMVAL_CASTDIRECTION_RIGHT;
            }
        }

        // 意匠モデル柱のコーナーガードパラメータ
        public static string DESIGNCOLUMN_PARAM_CORNERA = "コーナーガードA_表示";
        public static string DESIGNCOLUMN_PARAM_CORNERB = "コーナーガードB_表示";
        public static string DESIGNCOLUMN_PARAM_CORNERC = "コーナーガードC_表示";
        public static string DESIGNCOLUMN_PARAM_CORNERD = "コーナーガードD_表示";
        public static string DESIGNCOLUMN_PARAM_CORNERHEIGHT_A = "コーナーガードタイプA";
        public static string DESIGNCOLUMN_PARAM_CORNERHEIGHT_B = "コーナーガードタイプB";
        public static string DESIGNCOLUMN_PARAM_CORNERHEIGHT_C = "コーナーガードタイプC";
        public static string DESIGNCOLUMN_PARAM_CORNERHEIGHT_D = "コーナーガードタイプD";

        public static string DESIGNCOLUMN_PARAM_CORNERBOTTOM = "コーナーガード下端オフセット";

        public static string TITLEBLOCK_PARAM_SCALESTRING = "縮尺";
        public static string TITLEBLOCK_PARAM_COLUMNSCALESTRING = "柱縮尺";
        public static string TITLEBLOCK_PARAM_CONCRETESTRENGTH = "コンクリート設計基準強度";
        public static string TITLEBLOCK_PARAM_CHAMFERING = "面取り";
        public static string TITLEBLOCK_PARAM_WIDTH = "キープラン枠の幅";
        public static string TITLEBLOCK_PARAM_HEIGHT = "キープラン枠の高さ";

        public static string TITLEBLOCK_VAL_SCALEFMT = "1：{0}";

        //public static string KEYPLAN_PCNAME_TAG_SPLIT_FMT = "{0} {1}-A";

        #endregion

        #region 軸組図関連

        public static string FRAMINGELEVATION_VIEWTEMPLATENAME = "FSRPC_軸組図";

        /// <summary>
        /// 軸組図ビュー名称(1通芯全体)
        /// {0}通芯名称
        /// </summary>
        public static string FRAMINGELEVATION_VIEWNAME_FMT = "FSRPC_軸組図_{0}";

        /// <summary>
        /// 軸組図ビュー名称(通芯間)
        /// {0}通芯名称
        /// {1}交差開始通芯名称
        /// {2}交差終了通芯名称
        /// </summary>
        public static string FRAMINGELEVATION_VIEWNAME_BETWEEN_FMT = "FSRPC_軸組図_{0}：{1}～{2}通り間";

        /// <summary>
        /// 軸組図シート番号
        /// </summary>
        public static string FRAMINGELEVATION_SHEETNO_FMT = "軸組図{0:D3}";

        /// <summary>
        /// 軸組図シート名称(1通芯全体)
        /// {0}シート番号
        /// {1}通芯名称
        /// </summary>
        public static string FRAMINGELEVATION_SHEETNAME_FMT = "FSRPC_軸組図_{0:D3}({1}通り)";

        /// <summary>
        /// 軸組図シート名称(通芯間)
        /// {0}シート番号
        /// {1}通芯名称
        /// {2}交差開始通芯名称
        /// {3}交差終了通芯名称
        /// </summary>
        public static string FRAMINGELEVATION_SHEETNAME_BETWEEN_FMT = "FSRPC_軸組図_{0:D3}({1}通り：{2}～{3}通り間)";

        public static string FRAMINGELEVATION_SHEET_PURPOSE = "軸組図";

        public static double FRAMINGELEVATION_VIEWWIDTH_ADJUST = UnitUtils.ConvertToInternalUnits(1000, UnitTypeId.Millimeters);
        public static double FRAMINGELEVATION_VIEWHEIGHT_INTERVAL = UnitUtils.ConvertToInternalUnits(10, UnitTypeId.Millimeters);

        public static string FRAMINGELEVATION_COLUMN_TAG_FAMILYNAME = "FSRPC_軸組図_柱タグ";
        public static string FRAMINGELEVATION_TITLEBLOCK_FAMILYNAME = "FSRPC_軸組図_図面枠";
        public static string FRAMINGELEVATION_FLOOROFFSET_ANNOTATION_FAMILYNAME = "FSRPC_軸組図_床オフセット注釈";


        public static BoundingBoxXYZ FRAMINGELEVATION_TITLEBLOCK_BOX = KEYPLAN_TITLEBLOCK_BOX;

        /// <summary>
        /// 軸組図ビューのシート配置位置
        /// 
        /// </summary>
        /// <param name="no"></param>
        /// <param name="size"></param>
        /// <returns></returns>
        public static XYZ GetFramingElevationViewSheetPosition(int no, int size)
        {
            double y = (FRAMINGELEVATION_TITLEBLOCK_BOX.Max.Y - FRAMINGELEVATION_TITLEBLOCK_BOX.Min.Y) / (2 * size);
            y *= (2 * size) - (2 * no - 1);
            y += FRAMINGELEVATION_TITLEBLOCK_BOX.Min.Y;

            return new XYZ(
                (FRAMINGELEVATION_TITLEBLOCK_BOX.Max.X + FRAMINGELEVATION_TITLEBLOCK_BOX.Min.X) / 2,
                y,
                0);
        }

        /// <summary>
        /// 縮尺が自動になっている場合の縮尺選択可能タイプ
        /// </summary>
        public static int[] FRAMINGELEVATION_SCALE_TYPE =
        {
            400,
            500,
            600,
        };

        /// <summary>
        /// 軸組図寸法位置
        /// ⑪スラブ厚の構造柱からの位置
        /// </summary>		
        public static double FRAMINGLEVATION_DIMENSION_POS = UnitUtils.ConvertToInternalUnits(0.5, UnitTypeId.Millimeters);

        /// <summary>
        /// 軸組図寸法間隔
        /// ⑦構造柱～⑧下部バンドプレート高さ+逃げ高さ寸法～⑨梁せい寸法～⑪スラブ厚
        /// </summary>
        public static double FRAMINGLEVATION_DIMENSION_INTERVAL = UnitUtils.ConvertToInternalUnits(2.5, UnitTypeId.Millimeters);

        #endregion

        #region 主筋計画図関連
        public static string MAINREBARPLAN_REBAR_FAMILYNAME = "FSRPC_主筋図_主筋";
        public static string MAINREBARPLAN_FIXEDPLATELEGEND_FAMILYNAME = "FSRPC_主筋図_定着板";
        public static string MAINREBARPLAN_TITLEBLOCK_FAMILYNAME = "FSRPC_主筋図_図面枠";

        public static string MAINREBARPLAN_COLUMNTAG_FAMILYNAME = "FSRPC_主筋図_構造柱タグ";
        public static string MAINREBARPLAN_REBARTAG_FAMILYNAME = "FSRPC_主筋図_主筋タグ";
        public static string MAINREBARPLAN_JOINTTAG_FAMILYNAME = "FSRPC_主筋図_継手タグ";
        public static string MAINREBARPLAN_FIXEDPLATELEGENDTAG_FAMILYNAME = "FSRPC_主筋図_定着板タグ";
        public static string MAINREBARPLAN_FLOOROFFSET_ANNOTATION_FAMILYNAME = "FSRPC_主筋図_床オフセット注釈";
        public static string MAINREBARPLAN_BANDPLATE_ANNOTATION_FAMILYNAME = "FSRPC_主筋図_下端決定注釈";

        public static string MAINREBARPLAN_VIEWTEMPLATENAME = "FSRPC_主筋図";

        public static string MAINREBARPLAN_SCHEDULE_VIEWTEMPLATENAME = "FSRPC_主筋図_部材集計表";
        public static string MAINREBARPLAN_SCHEDULESHEET_VIEWNAME_FMT = "FSRPC_主筋図_部材集計表シート_{0}";


        public static string MAINREBARPLAN_DRAFTING_VIEWTEMPLATENAME = "FSRPC_主筋図_定着板凡例";
        public static string MAINREBARPLAN_DRAFTING_VIEWNAME_FMT = "FSRPC_主筋図_定着板凡例_{0}";


        public static string REBAR_PARAM_MAINREBARGROUP = "主筋グループ";
        public static string REBAR_PARAM_LAYERTYPE = "層タイプ";
        public static string REBAR_PARAM_CUTOFFLENGTH = "中止まり筋長さ";
        public static string REBAR_PARAM_THROUGHLENGTH = "通し筋長さ";
        public static string REBAR_PARAM_DIFFTHROUGH2 = "差分通し筋2";
        public static string REBAR_PARAM_DIFFTHROUGH7 = "差分通し筋7";
        public static string REBAR_PARAM_SUBREBAR_XLENGTH = "補助筋X方向長さ";
        public static string REBAR_PARAM_SUBREBAR_YLENGTH = "補助筋Y方向長さ";
        public static string REBAR_PARAM_SUBREBAR_TOPNUM = "補助筋柱頭本数";
        public static string REBAR_PARAM_SUBREBAR_BOTTOMNUM = "補助筋柱脚本数";
        public static string REBAR_PARAM_SUBREBAR_BOTTOMX = "補助筋X方向下端";
        public static string REBAR_PARAM_SUBREBAR_BOTTOMY = "補助筋Y方向下端";

        public static string MAINREBARTITLEBLOCK_PARAM_QUANTITY = "数量";
        public static string MAINREBARTITLEBLOCK_PARAM_QUANTITY2 = "数量2";
        public static string MAINREBARTITLEBLOCK_PARAMVAL_QUANTITY_FMT = "（{0}カ所）";

        /// <summary>
        /// 主筋ファミリのパラメータ
        /// </summary>
        public static string REBARFAMILY_PARAM_REBARBOTTOM = "主筋下端";
        public static string REBARFAMILY_PARAM_COLUMNWIDTH = "柱幅";
        public static string REBARFAMILY_PARAM_THROUGHLENGTH = "通し筋長さ";
        public static string REBARFAMILY_PARAM_CUTOFFDISPLAY = "中止まり筋表示";
        public static string REBARFAMILY_PARAM_CUTOFFLENGTH = "中止まり筋長さ";
        public static string REBARFAMILY_PARAM_REBARDIAMETER = "主筋径";
        public static string REBARFAMILY_PARAM_BOTTOM_X1COUNT = "柱脚 X1段筋本数";
        public static string REBARFAMILY_PARAM_BOTTOM_X2COUNT = "柱脚 X2段筋本数";
        public static string REBARFAMILY_PARAM_BOTTOM_Y1COUNT = "柱脚 Y1段筋本数";
        public static string REBARFAMILY_PARAM_BOTTOM_Y2COUNT = "柱脚 Y2段筋本数";
        public static string REBARFAMILY_PARAM_BOTTOM_MAINDIAMETER = "柱脚 主筋径";
        public static string REBARFAMILY_PARAM_BOTTOM_HOOPDIAMETER = "柱脚 帯筋径";
        public static string REBARFAMILY_PARAM_BOTTOM_SUBREBARCOUNT = "柱脚 補助筋本数";
        public static string REBARFAMILY_PARAM_LOWERCOL_TOP_X1COUNT = "下階柱頭X1段筋本数";
        public static string REBARFAMILY_PARAM_LOWERCOL_TOP_X2COUNT = "下階柱頭X2段筋本数";
        public static string REBARFAMILY_PARAM_LOWERCOL_TOP_Y1COUNT = "下階柱頭Y1段筋本数";
        public static string REBARFAMILY_PARAM_LOWERCOL_TOP_Y2COUNT = "下階柱頭Y2段筋本数";
        //public static string REBARFAMILY_PARAM_BOTTOM_SUBREBARDIAMETER = "柱脚 補助筋径";
        public static string REBARFAMILY_PARAM_TOP_X1COUNT = "柱頭 X1段筋本数";
        public static string REBARFAMILY_PARAM_TOP_X2COUNT = "柱頭 X2段筋本数";
        public static string REBARFAMILY_PARAM_TOP_Y1COUNT = "柱頭 Y1段筋本数";
        public static string REBARFAMILY_PARAM_TOP_Y2COUNT = "柱頭 Y2段筋本数";
        public static string REBARFAMILY_PARAM_TOP_MAINDIAMETER = "柱頭 主筋径";
        public static string REBARFAMILY_PARAM_TOP_HOOPDIAMETER = "柱頭 帯筋径";
        public static string REBARFAMILY_PARAM_TOP_SUBREBARCOUNT = "柱頭 補助筋本数";
        //public static string REBARFAMILY_PARAM_TOP_SUBREBARDIAMETER = "柱頭 補助筋径";
        public static string REBARFAMILY_PARAM_COLUMNSIZE = "柱サイズ";
        public static string REBARFAMILY_PARAM_COLUMNREPRESENTATIVE = "柱部材代表";
        public static string REBARFAMILY_PARAM_COLUMNLIST = "柱部材リスト";
        public static string REBARFAMILY_PARAM_CONCRETE = "コンクリート強度";
        public static string REBARFAMILY_PARAM_JOINT = "継手名称";
        public static string REBARFAMILY_PARAM_REBARLOC = "主筋位置W";
        public static string REBARFAMILY_PARAM_FIXEDPLATENAME = "定着板名称";
        public static string REBARFAMILY_PARAM_REBARDIAMETER_GRAPHIC = "主筋径";
        public static string REBARFAMILY_PARAM_FUKASHI = "フカシ";
        public static string FIXEDPLATE_PARAM_DIAMETER = "鉄筋呼び径";

        // 250831追加
        public static string REBARFAMILY_PARAM_COLUMNDX = "Dx";
        public static string REBARFAMILY_PARAM_COLUMNDY = "Dy";
        public static string REBARFAMILY_PARAM_MAXCOUNTX = "最大本数(X)";
        public static string REBARFAMILY_PARAM_MAXCOUNTY = "最大本数(Y)";

        /// <summary>
        /// 主筋図の主筋の分類
        /// </summary>
        public static string MAINREBARPLAN_MAINREBAR_TOP = "最上層";
        public static string MAINREBARPLAN_MAINREBAR_BOTTOMANDMIDDLE = "最下層・中間層";
        public static string MAINREBARPLAN_MAINREBAR_BOTTOMANDTOP = "最下層且つ最上層";
        public static string MAINREBARPLAN_MAINREBAR_TOP_LOWER = "最上層_下層柱";

        /// <summary>
        /// 構造柱タグの分類
        /// </summary>
        public static string MAINREBARPLAN_COLUMNTAG_TOP = "柱頭";
        public static string MAINREBARPLAN_COLUMNTAG_BOTTOM = "柱脚";

        /// <summary>
		/// 主筋タグの分類
		/// </summary>
        public static string MAINREBARPLAN_REBAR_WITH_LIST = "リスト表示";
        public static string MAINREBARPLAN_REBAR_WITHOUT_LIST = "リスト非表示";

        public static string MAINREBARPLAN_TEXTNOTE = "バンドプレートで決定";

        // 配筋ファミリの参照面
        public static string MAINREBARPLAN_REBAR_BTM = "主筋下端";
        public static string MAINREBARPLAN_REBAR_MID_TOP_LVL = "最上層中止まり筋下端";
        public static string MAINREBARPLAN_REBAR_MID_OTHER_LVL = "最下層・中間層中止まり筋上端";
        public static string MAINREBARPLAN_REBAR_TOP = "通し筋上端";
        public static string MAINREBARPLAN_FIXEDPLATE_BTM = "定着板下端";
        public static string MAINREBARPLAN_DIFF_REBAR_BTM = "主筋差分下端";

        /// <summary>
        /// 層タイプ種類
        /// </summary>
        public enum LAYER_TYPE
        {
            NOTSET = 0,
            BOTTOM = 1,
            MIDDLE = 2,
            TOP = 3,
            BOTTOMANDTOP = 4,
        }
        public static Dictionary<string, string> SLEEVE_NAME_SUPERUX = new Dictionary<string, string>
        {
            {"D16", "5UX(SA)"}, {"D19",  "6UX(SA)"}, {"D22",  "7UX(SA)"}, {"D25",  "8UX(SA)"},
            {"D29", "9UX(SA)"}, {"D32", "10UX(SA)"}, {"D35", "11UX(SA)"}, {"D38", "12UX(SA)"}, {"D41", "13/14UX(SA)"}
        };

        public static Dictionary<string, string> SLEEVE_NAME_NX2 = new Dictionary<string, string>
        {
            {"D16", "5-NXⅡ"}, {"D19",  "6-NXⅡ"}, {"D22",  "7-NXⅡ"}, {"D25",  "8-NXⅡ"},
            {"D29", "9-NXⅡ"}, {"D32", "10-NXⅡ"}, {"D35", "11-NXⅡ"}, {"D38", "12-NXⅡ"}, {"D41","13/14-NXⅡ"}
        };
        /// <summary>
        /// スーパーUXスリーブ長さ
        /// </summary>
        public static Dictionary<string, double> SLEEVE_LENGTH_SUPERUX = new Dictionary<string, double>
        {
            {"D16", 245}, {"D19", 285}, {"D22", 325}, {"D25", 370},
            {"D29", 415}, {"D32", 455}, {"D35", 495}, {"D38", 535}, {"D41", 620}
        };
        /// <summary>
        /// NX2スリーブ長さ
        /// </summary>
        public static Dictionary<string, double> SLEEVE_LENGTH_NX2 = new Dictionary<string, double>
        {
            {"D16", 220}, {"D19", 250}, {"D22", 280}, {"D25", 310},
            {"D29", 350}, {"D32", 390}, {"D35", 430}, {"D38", 470}, {"D41", 520}
        };

        /// <summary>
        /// スーパーUXリーパーストップ
        /// </summary>
        public static Dictionary<string, double> SLEEVE_E_SUPERUX = new Dictionary<string, double>
        {
            {"D16", 115}, {"D19", 135}, {"D22", 155}, {"D25", 175},
            {"D29", 200}, {"D32", 220}, {"D35", 240}, {"D38", 260}, {"D41", 300}
        };

        /// <summary>
        /// NX2リーパーストップ
        /// </summary>
        public static Dictionary<string, double> SLEEVE_E_NX2 = new Dictionary<string, double>
        {
            {"D16", 105}, {"D19", 120}, {"D22", 135}, {"D25", 150},
            {"D29", 170}, {"D32", 190}, {"D35", 210}, {"D38", 230}, {"D41", 255}
        };

        ///// <summary>
        ///// EG定着板ねじ長
        ///// </summary>
        //public static Dictionary<string, double> EG_L = new Dictionary<string, double>
        //{
        //    {"D16", 36}, {"D19", 36}, {"D22", 39}, {"D25", 43},
        //    {"D29", 46}, {"D32", 50}, {"D35", 55}, {"D38", 58}, {"D41", 62}
        //};

        ///// <summary>
        ///// EG定着板バリ幅
        ///// </summary>
        //public static Dictionary<string, double> EG_BR = new Dictionary<string, double>
        //{
        //    {"D16", 6}, {"D19", 7}, {"D22",  7}, {"D25",  8},
        //    {"D29", 8}, {"D32", 9}, {"D35", 10}, {"D38", 10}, {"D41", 11}
        //};

        public static Dictionary<string, int> FIXEDPLATE_DIAMETER = new Dictionary<string, int>
        {
            {"D13", 13}, {"D16", 16}, {"D19", 19}, {"D22", 22}, {"D25", 25},
            {"D29", 29}, {"D32", 32}, {"D35", 35}, {"D38", 38}, {"D41", 41},
        };

        /// <summary>
        /// EG定着板Lb
        /// </summary>
        public static Dictionary<string, double> EG_LB = new Dictionary<string, double>()
        {
            {"D13", 31}, {"D16", 30}, {"D19", 29}, {"D22", 32}, {"D25", 35},
            {"D29", 38}, {"D32", 41}, {"D35", 45}, {"D38", 48}, {"D41", 51},
        };

        public static List<int> DIAMETERS = new List<int>()
        {
            10, 13, 16, 19, 22, 25, 29, 32, 35, 38, 41, 51,
        };

        /// <summary>
        /// 1シートのビュー数
        /// </summary>
        public static int MAINREBARPLAN_VIEWNUM_PERSHEET = 2;

        public static BoundingBoxXYZ MAINREBARPLAN_TITLELOCK_BOX = KEYPLAN_TITLEBLOCK_BOX;
        /// <summary>
        /// シートに1～2ビューの位置
        /// </summary>
        public static BoundingBoxXYZ[] MAINREBARPLAN_VIEWPORT_BOX =
        {
            // [0]シートの下部枠
            new BoundingBoxXYZ()
            {
                Min = new XYZ(0.0419947395554842, 0.0710483928934793, 0),
                Max = new XYZ(1.3543914170782300, 0.5058693726558640, 0),
            },
            // [1]シートの上部枠
            new BoundingBoxXYZ()
            {
                Min = new XYZ(0.0419947395554842, 0.5058693726558640, 0),
                Max = new XYZ(1.3543914170782300, 0.9406903524182490, 0),
            },
            // [2]シートの下部の定着板凡例枠
            new BoundingBoxXYZ()
            {
                Min = new XYZ(0.0419947395554842, 0.0710483928934793, 0),
                Max = new XYZ(0.2472406897471560, 0.2241026254229450, 0),
            },  
            // [3]シートの上部の定着板凡例枠
            new BoundingBoxXYZ()
            {
                Min = new XYZ(0.0419947395554842, 0.5058693726558640, 0),
                Max = new XYZ(0.2472406897471560, 0.6589579156403080, 0),
            },
            // [4]シートの下部のキープランビュー枠
            new BoundingBoxXYZ()
            {
                Min = new XYZ(0.0419947395554842, 0.2394652125560780, 0),
                Max = new XYZ(0.3518241363254650, 0.5058693726558640, 0),
            },
            // [5]シートの上部のキープランビュー枠
            new BoundingBoxXYZ()
            {
                Min = new XYZ(0.0419947395554842, 0.6742861923184630, 0),
                Max = new XYZ(0.3518241363254650, 0.9406903524182490, 0),
            },
            // [6]シートの下部の主筋計画図枠
            new BoundingBoxXYZ()
            {
                Min = new XYZ(0.2353262093492380, 0.0710483928934793, 0),
                Max = new XYZ(1.3543914170782300, 0.5058693726558640, 0),
            },
            // [7]シートの上部の主筋計画図枠
            new BoundingBoxXYZ()
            {
                Min = new XYZ(0.2353262093492380, 0.5058693726558640, 0),
                Max = new XYZ(1.3543914170782300, 0.9406903524182490, 0),
            },
        };
        public static double MAINREBARPLAN_VIEWHEIGHT_ADJUST = UnitUtils.ConvertToInternalUnits(1000, UnitTypeId.Millimeters);
        public static double MAINREBARPLAN_VIEWHEIGHT_INTERVAL = UnitUtils.ConvertToInternalUnits(10, UnitTypeId.Millimeters);
        public static double MAINREBARPLAN_ADJUST_MAX = 1200;
        public static double MAINREBARPLAN_ADJUST_MIN = 720;

        /// <summary>
        /// 主筋計画図ビューのシート配置位置
        /// </summary>
        /// <param name="no">ビューポート位置（0～1）</param>
        /// <returns></returns>
        public static XYZ GetMainRebarPlanViewSheetPosition(int no)
        {
            if (no < 0 || no >= Const.MAINREBARPLAN_VIEWNUM_PERSHEET)
                no = 0;
            return new XYZ(
                MAINREBARPLAN_VIEWPORT_BOX[no + 6].Max.X
                , (MAINREBARPLAN_VIEWPORT_BOX[no + 6].Min.Y + MAINREBARPLAN_VIEWPORT_BOX[no + 6].Max.Y) / 2
                , 0);
        }

        /// <summary>
        /// 主筋計画図ビュー名称(上下に分割しない場合)
        /// {0}：グループ連番
        /// {1}：符号
        /// </summary>
        public static string MAINREBARPLAN_VIEWNAME_FMT = "FSRPC_主筋計画図_{0}：({1})";
        public static string MAINREBARPLAN_VIEWNAME_BETWEEN_FMT = "FSRPC_主筋計画図_{0}：({1})：{2}～{3}";
        public static string MAINREBARPLAN_VIEWNAME_FMT_PREFIX = "FSRPC_主筋計画図_";

        /// <summary>
        /// 主筋計画図ビュー名称(上下に分割する場合)
        /// {0}：グループ連番
        /// {1}：符号
        /// {2}：開始レベル名称
        /// {3}：終了レベル名称
        /// </summary>
        public static string MAINREBARPLAN_VIEWNAME_FMT_DIV = "FSRPC_主筋計画図_{0}：({1})：{2}～{3}";
        /// <summary>
        /// 主筋計画図キープラン名称
        /// {0}：グループ連番
        /// </summary>
        public static string MAINREBARPLAN_KEYPLANNAME_FMT = "FSRPC_主筋計画図キープラン_{0}";

        /// <summary>
        /// 主筋計画図ビュー幅
        /// </summary>
        public static double MAINREBARPLAN_VIEW_WIDTH = UnitUtils.ConvertToInternalUnits(4000, UnitTypeId.Millimeters);
        /// <summary>
        /// 主筋計画図ビュー奥行
        /// </summary>
        public static double MAINREBARPLAN_VIEW_DEPTH = UnitUtils.ConvertToInternalUnits(1000, UnitTypeId.Millimeters);
        /// <summary>
        /// 主筋計画図ビュー高さ調整
        /// 下はコンクリート下端を決定した要素の上端-1000mm、上は終了層の柱上端+1000mm
        /// </summary>
        public static double MAINREBARPLAN_VIEW_HEIGHTADJUST = UnitUtils.ConvertToInternalUnits(1000, UnitTypeId.Millimeters);

        public static string MAINREBARPLAN_MAINREBARGROUP_ZEROPADDING = "d3";
        public static string MAINREBARPLAN_COLUMNSIZE_FORMAT = "{0}x{1}";
        public static int MAINREBARPLAN_CONCRETE_FORMAT_NUM = 2;
        public static string MAINREBARPLAN_CONCRETE_FORMAT = "=";

        public static double MAINREBARPLAN_GIRDERHEIGHT_COEFFICIENT = 0.75;
        public static double MAINREBARPLAN_EGEXTRALENGTH = 50;
        public static double MAINREBARPLAN_SHORTESTCUTOFFLENGTH = 500;

        // 補助筋とコンクリート上端・下端の間隔
        public static double MAINREBARPLAN_SUBREBARLENGTH_COLUMNINTERVAL = 20;
        // 補助筋と中止まり筋の重複長さ
        public static double MAINREBARPLAN_SUBREBARLENGTH_CUTOFFINTERVAL = 150;
        // （補助筋）主筋間の間隔
        public static double MAINREBARPLAN_SUBREBARLENGTH_REBARINTERVAL = 300;
        public static double MAINREBARPLAN_MAX7REBAR_COLUMNSIZE = 920;
        public static double MAINREBARPLAN_REBAR_INTERVAL1 = 90;
        public static double MAINREBARPLAN_REBAR_INTERVAL2 = 110;
        public static int MAINREBARPLAN_MAX7REBAR_DIAM = 41;
        public static int MAINREBARPLAN_SUBREBARLCOUNT_TWO = 2;
        public static string MAINREBAR_DIAMETER = "D41";
        public static double MAINREBARPLAN_COLUMNSIZE_920 = 920;
        public static double MAINREBARPLAN_COLUMNSIZE_970 = 970;
        public static int MAINREBARPLAN_MAX7REBAR = 7;
        public static int MAINREBARPLAN_MAX8REBAR = 8;

        /// <summary>
        /// 通し筋長さの上端決定する際の調整値
        /// 251008
        /// 20㎜→25mmに変更
        /// </summary>
        //public static double MAINREBARPLAN_THOUGHTLENGTH_ADJUST = 20;
        public static double MAINREBARPLAN_THOUGHTLENGTH_ADJUST = 25;

        /// <summary>
		/// 主筋図シート名称(1通芯全体)
		/// {0}グループ番号
		/// </summary>
		public static string MAINREBARPLAN_SHEETNAME_FMT = "主筋図{0:D3}";
        /// <summary>
        /// 主筋図シート番号
        /// {0}グループ番号
        /// </summary>
        public static string MAINREBARPLAN_SHEETNO_FMT = "主筋計画図{0:D3}";
        public static string MAINREBARPLAN_SHEET_PURPOSE = "主筋計画図";

        #endregion

        #region シート共通

        public static string SHEET_PARAM_PURPOSE = "シート 発行目的";

        #endregion


        public static string SETTING_FOLDER_NAME = "FsrpcDiagram";

        public static string VIEWTEMPLATE_FILENAME = "FSRPC_ビューテンプレート.rvt";


        #region 変換対象定義

        /// <summary>
        /// 「柱種別」
        /// </summary>
        public static string PARAM_NAME_COLUMNTYPE = "柱種別";

        /// <summary>
        /// 「柱種別」属性の対象値
        /// </summary>
        public static string PARAM_VAL_COLUMNTYPE_COLUMN = "Column";

        /// <summary>
        /// 「梁種別」
        /// </summary>
        public static string PARAM_NAME_BEAMTYPE = "梁種別";

        /// <summary>
        /// 「梁種別」属性の対象値
        /// </summary>
        public static string[] PARAM_VAL_BEAMTYPELIST =
        {
            "Girder",
            "Cantilever-Girder"
        };

        /// <summary>
        /// 対象外の柱タイプ名称
        /// </summary>
        public static string COLUMN_IGNORE_TYPE = "根巻き";

        /// <summary>
        /// 対象外のスラブタイプ名称
        /// 名称に入っていたらモデル変換に使用しない
        /// </summary>
        public static string SLAB_IGNORE_TYPE_INCLUDE = "土間";

        #endregion

        #region モデル変換

        /// <summary>
        /// 分割柱の最小高さ
        /// </summary>
        public static double SPLITCOLUMN_MIN_HEIGHT = UnitUtils.ConvertToInternalUnits(1000, UnitTypeId.Millimeters);

        public static string DIAPHRAGM_FAMILYNAME = "FSRPC_ダイヤフラム";

        public static string BEAMTOP_LEVEL_TYPE = "レベル 下表示";

        public static string BEAMTOP_LEVEL_NAMEFMT = "梁天端_{0}";
        public static string BEAMTOP_LEVEL_NAME = "梁天端_";

        /// <summary>
        /// 継手種類
        /// </summary>
        public enum JOINT_TYPE
        {
            SUPER_UX = 0,       // 未使用
            SUPER_UX_SA = 1,
            NX2 = 2,
        }

        public static string[] JOINT_TYPE_NAME =
        {
            Properties.Resources.NAME_JOINTTYPE_SUPERUX,		// 未使用
			Properties.Resources.NAME_JOINTTYPE_SUPERUXSA,
            Properties.Resources.NAME_JOINTTYPE_NXTWO
        };

        #region 梁関連

        public static string BEAM_PARAM_START_JOINTLENGTH = "始端_継手距離";
        public static string BEAM_PARAM_END_JOINTLENGTH = "終端_継手距離";
        public static string BEAM_PARAM_JOINTLENGTH = "継手距離";

        #endregion


        #region ダイヤフラム関連

        public static string DIAPHRAGM_PARAM_BANDPLATETOP_HEIGHT = "バンドプレート上部-H";
        public static string DIAPHRAGM_PARAM_BANDPLATEBOTTOM_HEIGHT = "バンドプレート下部-H";

        public static string DIAPHRAGM_PARAM_STIFFENER_HEIGHT = "鉛直スチフナ-H";
        public static string DIAPHRAGM_PARAM_STIFFENER_WIDTH = "鉛直スチフナ内側-W";
        public static string DIAPHRAGM_PARAM_STIFFENER_DEPTH = "鉛直スチフナ内側-D";

        public static string[] DIAPHRAGM_PARAM_DIR_OFFSET =
        {
            "主材A1-レベル下がり",
            "主材A2-レベル下がり",
            "主材B-レベル下がり",
            "主材C-レベル下がり",
        };

        public static string[] DIAPHRAGM_PARAM_DIR_HEIGHT =
        {
            "主材A1-H",
            "主材A2-H",
            "主材B-H",
            "主材C-H",
        };

        public static string[] DIAPHRAGM_PARAM_DIR_SHOW =
        {
            "梁先A1表示",
            "梁先A2表示",
            "梁先B表示",
            "梁先C表示",
        };

        public static string[] DIAPHRAGM_PARAM_DIR_BEAMLENGTH =
        {
            "梁先A1",
            "梁先A2",
            "梁先B",
            "梁先C",
        };

        public enum DIRECTION_TYPE
        {
            A1 = 0,     // 北
            A2,         // 南
            B,          // 西
            C,          // 東
            NUM
        }

        // ダイヤフラムファミリの参照面
        public static string DIAPHRAGM_REF_DIAPHRAGM_TOP = "上部バンドプレート上端";
        public static string DIAPHRAGM_REF_DIAPHRAGM_BTM = "下部バンドプレート下端";
        public static string DIAPHRAGM_REF_STIFFENER_TOP = "スチフナ上端";
        public static string DIAPHRAGM_REF_STIFFENER_BOTTOM = "スチフナ下端";


        #endregion

        #endregion

        #region PC柱部材図管理関連

        #region 先付部品関連

        public static int ATTACHEDPARTS_SET_MAXNUM = 17;

        public enum ATTACHEDPARTS_TYPE
        {
            INVALID = -1,
            INSERT = 0,         // インサート
            CORNERGUARD = 1,    // コーナーガード
            CONDUCTOR = 2       // 避雷導体用電線
        }


        public static string[] ATTACHEDPARTS_TYPE_NAME =
        {
            Properties.Resources.NAME_ATTACHEDPARTSTYPE_INSERT,
            Properties.Resources.NAME_ATTACHEDPARTSTYPE_CORNERGUARD,
            Properties.Resources.NAME_ATTACHEDPARTSTYPE_CONDUCTOR
        };

        public static ATTACHEDPARTS_TYPE GetAttachedTypeByName(string name)
        {
            for (int i = 0; i < ATTACHEDPARTS_TYPE_NAME.Length; i++)
            {
                if (ATTACHEDPARTS_TYPE_NAME[i] == name)
                    return (ATTACHEDPARTS_TYPE)i;
            }
            return ATTACHEDPARTS_TYPE.INVALID;
        }

        public static string ATTACHEDPARTS_PARAM_PARTSNO = "f_部品番号";

        public static string ATTACHEDPARTS_PARAM_SIZE = "f_サイズ";

        public static string ATTACHEDPARTS_PARAM_NAME = "f_名称";

        public static string CORNERGUARD_PARAM_SIZE = "コーナーガード高さ";

        public static string ATTACHEDPARTS_PARAM_HOSTFACE = "ホスト面";

        public enum ATTACHEDPARTS_FACE_TYPE
        {
            TOP = 0,
            BOTTOM,
            SIDE
        }
        public static string[] ATTACHEDPARTS_FACE_TYPE_NAME =
        {
            Properties.Resources.STR_FACETYPE_TOP,
            Properties.Resources.STR_FACETYPE_BOTTOM,
            Properties.Resources.STR_FACETYPE_SIDE,
        };

        public enum INSERT_TOPBOTTOM_PLACE_TYPE
        {
            ONE = 0,            // 単一
            TWO_HORI,           // 左右に2つ
            TWO_VER,            // 上下に2つ
            FOUR,               // 上下左右に4つ
        }
        public static string[] INSERT_TOPBOTTOM_PLACE_TYPE_NAME =
        {
            Properties.Resources.STR_INSERTPLACETYPE_ONE,
            Properties.Resources.STR_INSERTPLACETYPE_TWOHORI,
            Properties.Resources.STR_INSERTPLACETYPE_TWOVER,
            Properties.Resources.STR_INSERTPLACETYPE_FOUR,
        };

        public enum INSERT_SIDE_PLACE_TYPE
        {
            ONE = 0,            // 単一
            MULTI,              // 等間隔に複数
        }
        public static string[] INSERT_SIDE_PLACE_TYPE_NAME =
        {
            Properties.Resources.STR_INSERTPLACETYPE_ONE,
            Properties.Resources.STR_INSERTPLACETYPE_MULTI
        };

        public enum INSERT_SIDE_HORIZONTAL_TYPE
        {
            FROMLEFT = 0,       // 左側から
            FROMRIGHT,          // 右側から
            FROMCENTER          // 中央から
        }

        public enum INSERT_SIDE_VERTICAL_TYPE
        {
            FROMLOWER = 0,      // 下階から
            FROMUPPER,          // 上階から
            FROMCOLBOTTOM,       // 柱脚から
            FROMCOLTOP,       // 柱頭から
        }

        // インサート配置先の面
        public enum COLUMN_FACE
        {
            TOP = 0,        // 上面	
            BOTTOM,         // 下面
            SIDE1,          // 編集画面：1面　部材図：A面
            SIDE2,          // 編集画面：2面　部材図：C面
            SIDE3,          // 編集画面：3面　部材図：D面
            SIDE4           // 編集画面：4面　部材図：B面
        };

        /// <summary>
        /// パラメータホスト面に設定する名称
        /// </summary>
        public static string[] PCCOLUMNPLAN_COLUMN_FACENAME =
        {
            "上面",
            "下面",
            "A面",
            "C面",
            "D面",
            "B面",
        };
        public static COLUMN_FACE GetPcColumnFaceTypeByName(string name)
        {
            for (int i = (int)COLUMN_FACE.TOP; i <= (int)COLUMN_FACE.SIDE4; i++)
            {
                if (PCCOLUMNPLAN_COLUMN_FACENAME[i] == name)
                    return (COLUMN_FACE)i;
            }
            return COLUMN_FACE.TOP;
        }

        #region 避雷導体用電線

        public static string CONDUCTOR_PARAM_PCHEIGHT = "PC高さ";
        public static string CONDUCTOR_PARAM_TOPLENGTH = "上部_突き出し長さ";
        public static string CONDUCTOR_PARAM_BOTTOMLENGTH = "下部_突き出し長さ";
        public static string CONDUCTOR_PARAM_DISTANCETOCOLUMNFACE = "柱表面～避雷電線中心";
        public static string CONDUCTOR_PARAM_CLEARANCE = "床クリアランス";
        public static string CONDUCTOR_PARAM_LENGTH = "平面用2D_長さ調整";

        public static double CONDUCTOR_TOPLENGTH_DEFAULT = 100;
        public static double CONDUCTOR_BOTTOMLENGTH_DEFAULT = 100;
        public static double CONDUCTOR_LENGTH_DEFAULT = 500;
        public static double CONDUCTOR_OFFSET_DEFAULT = 100;
        public static double CONDUCTOR_DISTANCE_DEFAULT = 700;

        #endregion 避雷導体用電線



        #endregion 先付部品関連

        /// <summary>
        /// PC柱ファミリ名称
        /// </summary>
        public static string PCCOLUMNPLAN_COLUMN_FAMILYNAME = "F構造柱_PC柱";

        /// <summary>
        /// 主筋セットファミリ名称
        /// </summary>
        public static string PCCOLUMNPLAN_MAINREBARSET_FAMILYNAME = "F構造接合_主筋セット";

        /// <summary>
        /// 継手セットファミリ名称
        /// </summary>
        public static string PCCOLUMNPLAN_JOINTSET_FAMILYNAME = "F構造接合_継手セット";

        public static string PCCOLUMNPLAN_JOINT_FAMILYNAME = "F配管付属品_継手";

        public static string PCCOLUMNPLAN_MAINREBAR_FAMILYNAME = "F配管付属品_主筋";

        public static string PCCOLUMNPLAN_HOOP_MAINREBARSET_FAMILYNAME = "F構造接合_帯筋(主筋部)セット";
        public static string PCCOLUMNPLAN_HOOP_MAINREBARSET_TYPENAME = "帯筋(主筋部)";
        public static string PCCOLUMNPLAN_HOOP_JOINT_TYPENAME = "帯筋(継手部)";
        public static string PCCOLUMNPLAN_HOOP_BOTTOM_JOINT_TYPENAME = "帯筋(継手部)最下部";
        public static string PCCOLUMNPLAN_JOINTSET_TYPENAME = "継手セット";
        public static string PCCOLUMNPLAN_JOINT_TYPENAME = "2x2";
        public static string PCCOLUMNPLAN_TOPPLATE_TYPENAME = "EG定着版セット";

        public static string PCCOLUMNPLAN_SUBREBARSET_FAMILYNAME = "F構造接合_補助筋セット_重複含む";
        public static string PCCOLUMNPLAN_SUBREBARSET_TYPENAME = "補助筋";

        public static string PCCOLUMNPLAN_HOOP_FAMILYNAME = "F配管付属品_帯筋";

        public static string PCCOLUMNPLAN_JOINTTAG_FAMILYTYPENAME = "継手タグ";
        public static string PCCOLUMNPLAN_HOOPREBARTAG_FAMILYTYPENAME = "帯筋タグ";
        public static string PCCOLUMNPLAN_MAINREBARTAG_FAMILYTYPENAME = "主筋タグ";
        public static string PCCOLUMNPLAN_SUBREBARTAG_FAMILYTYPENAME = "補助筋タグ";
        public static string PCCOLUMNPLAN_CHAMFERING_FAMILYTYPENAME = "面取り";

        public static string PCCOLUMNPLAN_HOOPREBARPARAM_WIDTH = "帯筋_W";
        public static string PCCOLUMNPLAN_HOOPREBARPARAM_DEPTH = "帯筋_D";

        public static string PCCOLUMNPLAN_TEMP_FILENAME = "FSRPC_PCa柱部材図.rvt";

        public static string PCCOLUMNPLAN_FOLDERNAME = "部材図";

        /// <summary>
        /// 基準レベル単位のテンプレートファイル名フォーマット
        /// </summary>
        public static string PCCOLUMNPLAN_LEVELTEMP_FILENAME_FMT = "FSRPC_PCa柱部材図_{0}.rvt";

        /// <summary>
        /// 部材図rvtファイル名フォーマット
        /// {0}：部材図番号
        /// </summary>
        public static string PCCOLUMNPLAN_FILENAME_FMT = "{0}.rvt";

        /// <summary>
        /// 部材図番号命名フォーマット
        /// {0}：基準レベル番号
        /// {1}：レベル内のグループ番号連番2桁 01始まり
        /// </summary>
        public static string PCCOLUMNPLAN_GROUPNAME_FMT = "C{0}{1:D02}";

        /// <summary>
        /// 部材図グループに属す最大柱数
        /// </summary>
        public static int PCCOLUMNPLAN_GROUPMEMBER_MAX = 59;


        public static string PCCOLUMNPLAN_TEMP_GRID_KEY_NAME_REGEX = "[X-Y]\\d{1,2}_key";

        public static string PCCOLUMNPLAN_KEYPLANCOLUMN_FAMILYNAME = "F構造柱_キープラン用柱";

        public static string PCCOLUMNPLAN_KEYPLANCOLUMN_PARAM_SWITCH = "切替";
        public static string PCCOLUMNPLAN_KEYPLANCOLUMN_PARAM_PCNAME = "キープラン部材名称";

        public static double PCCOLUMNPLAN_TEMP_GRID_INTERVAL_X_MILLI = 600;
        public static double PCCOLUMNPLAN_TEMP_GRID_INTERVAL_Y_MILLI = 600;
        public static double PCCOLUMNPLAN_TEMP_GRID_RANGE_X_MILLI = PCCOLUMNPLAN_TEMP_GRID_INTERVAL_X_MILLI * 39;
        public static double PCCOLUMNPLAN_TEMP_GRID_RANGE_Y_MILLI = PCCOLUMNPLAN_TEMP_GRID_INTERVAL_Y_MILLI * 19;

        public static string PCCOLUMNPLAN_TEMP_BASELEVELNAME = "下FL";
        public static string PCCOLUMNPLAN_TEMP_TOPEVELNAME = "上FL";
        public static string PCCOLUMNPLAN_TEMP_BASEELEMENTLEVELNAME = "基準FL";

        public static string PCCOLUMNPLAN_TEMP_SLEELEVELNAME = "スリーブ部断面図";

        public static string PCCOLUMNPLAN_TEMP_KEYPLANLEVELNAME = "1";

        /// <summary>
        /// スリーブ部断面図高さ　柱下端から300mm
        /// </summary>
        public static double PCCOLUMNPLAN_SLEEVELEVELHEIGHT_FROMCOLUMNBOTTOM = UnitUtils.ConvertToInternalUnits(300, UnitTypeId.Millimeters);

        /// <summary>
        /// 柱頭部断面図高さ　柱上端から200mm
        /// </summary>
        public static double PCCOLUMNPLAN_RABARTOPLEVELHEIGHT_FROMCOLUMNTOP = UnitUtils.ConvertToInternalUnits(200, UnitTypeId.Millimeters);

        /// <summary>
        /// 上面高さ　柱下端+通し筋長さ+300mmの位置
        /// </summary>
        public static double PCCOLUMNPLAN_TOPLEVELHEIGHT_ADJUST = UnitUtils.ConvertToInternalUnits(300, UnitTypeId.Millimeters);


        public static string[] PCCOLUMNPLAN_BASELEVELNAME =
        {
            "▽スラブ天端",
            "▽基礎梁天端",
            "▽バンドPL天端"
        };

        public static string PCCOLUMNPLAN_LEVELNAME_FMT = "▽{0}";


        #region 部材図テンプレート関連


        public static string PCCOLUMNPLAN_SHEETNAME = "柱部材図";

        public static string PCCOLUMNPLAN_TEMP_CORNERGUARD_FITTINGIMAGE_VIEWNAME = "柱コーナーガード納まり図";
        public static string PCCOLUMNPLAN_TEMP_INSERT_FITTINGIMAGE_VIEWNAME = "インサート納まり図テンプレート";

        public static string PCCOLUMNPLAN_TEMP_INSERT_FITTINGIMAGE_TEXT = "インサート納まり図";

        public static string PCCOLUMNPLAN_TEMP_BASELEVEL_TEXT = "▽下FL";

        public static string PCCOLUMNPLAN_TEMP_TOPLEVEL_TEXT = "▽上FL";

        public static double PCCOLUMNPLAN_TEMP_TOPLEVEL_ELEVATION = UnitUtils.ConvertToInternalUnits(6700, UnitTypeId.Millimeters);

        /// <summary>
        /// インサート納まり図のビュー名称フォーマット
        /// {0}：インサートの「f_名称」
        /// </summary>
        public static string PCCOLUMNPLAN_INSERT_FITTINGIMAGE_VIEWNAME = "{0}納まり図";

        public static double PCCOLUMNPLAN_INSERT_FITTINGIMAGE_INTERVAL = UnitUtils.ConvertToInternalUnits(50, UnitTypeId.Millimeters);

        /// <summary>
        /// ビュー名称
        /// </summary>
        public static string PCCOLUMNPLAN_VIEWPLANNAME_SLEEVESECTION = "スリーブ部断面図";
        public static string PCCOLUMNPLAN_VIEWPLANNAME_BOTTOM = "下面図";
        public static string PCCOLUMNPLAN_VIEWPLANNAME_KEYPLAN = "キープラン";
        public static string PCCOLUMNPLAN_VIEWPLANNAME_TOP = "上面図";
        public static string PCCOLUMNPLAN_VIEWPLANNAME_MIDDLESECTION = "中間部断面図";
        public static string PCCOLUMNPLAN_VIEWPLANNAME_TOPSECTION = "柱頭部断面図";
        public static string PCCOLUMNPLAN_VIEWPLANNAME_INOUTPLACEMENT = "注入排出管配置図";
        public static string PCCOLUMNPLAN_VIEWSECTIONNAME_REBARPLACEMENT = "配筋図";
        public static string PCCOLUMNPLAN_VIEWSECTIONNAME_A = "A";
        public static string PCCOLUMNPLAN_VIEWSECTIONNAME_B = "B";
        public static string PCCOLUMNPLAN_VIEWSECTIONNAME_C = "C";
        public static string PCCOLUMNPLAN_VIEWSECTIONNAME_D = "D";
        public static string PCCOLUMNPLAN_VIEWSECTIONNAME_D_INNER = "D内側";

        public static string PCCOLUMNPLAN_SHEETPARAM_CONCRETESTRENGTH = "コンクリート設計基準強度";

        public static string PCCOLUMNPLAN_SHEETPARAM_CONCRETESTRENGTH_VALFMT = "普通　{0}  N／㎟";

        public static string COMMONHISTORYSENTENCE_FILENAME = "定型文.txt";
        public static string PCCOLUMNPLAN_HISTORYCONTENT_FAMILYTYPENAME = "履歴内容";
        public static string PCCOLUMNPLAN_HISTORYNO_FAMILYTYPENAME = "履歴番号";
        public static string PCCOLUMNPLAN_HISTORYCONTENT_PARAM = "履歴内容";
        public static string PCCOLUMNPLAN_HISTORYNO_PARAM = "履歴番号";
        public static double GRID_DISTANCE = UnitUtils.ConvertToInternalUnits(700, UnitTypeId.Millimeters);
        public static XYZ KEYPLAN_BOTTOMRIGHT_POSITION = new XYZ(1.19530751216952, 0.0611522280067544, 0);/*new XYZ(1.169028032, 0.071048347, 0.000000000);*/
        public static int PCCOLUMNPLAN_CHANGEHISTORY_MAXSIZE = 8;
        public static XYZ[] PCCOLUMNPLAN_CHANGEHISTORYCONTENT_LOCATION =
        {
            new XYZ(0.0583070028511483, 0.0647246363790914, 0),     // 履歴1
            new XYZ(0.0583070028511483, 0.0537929963617564, 0),     // 履歴2
            new XYZ(0.0583070028511483, 0.0436408928545732, 0),     // 履歴3
            new XYZ(0.0583070028511483, 0.0327092528372381, 0),     // 履歴4
            new XYZ(0.347037615665702, 0.0647246363790914, 0),      // 履歴5
            new XYZ(0.347037615665702, 0.0537929963617564, 0),      // 履歴6
            new XYZ(0.347037615665702, 0.0436408928545732, 0),      // 履歴7
            new XYZ(0.347037615665702, 0.0327092528372381, 0),      // 履歴8
        };
        public static double PCCOLUMNPLAN_HISTORYNO_LOCATION = UnitUtils.ConvertToInternalUnits(5, UnitTypeId.Millimeters);

        #endregion 部材図テンプレート関連

        public static string MAPPINGTABLE_FILENAME = "MappingTable.xlsx";
        public static string ESTIMATIONMEMOTEMPLATE_FILENAME = "積算メモ.xlsm";
        public static string DEGITALCHECKTEMPLETE_FILENAME = "DegitalCheckTemplate.xlsx";

        #region 部材図作成・更新

        public static string PCCOLUMNPLAN_PARAM_SUBMITFLAG = "部材図提出";
        public static string PCCOLUMNPLAN_PARAM_APPROVEDIAGRAMFLAG = "型枠図";
        public static string PCCOLUMNPLAN_PARAM_PCCOLUMNPLANGROUP = "部材図グループ";

        #endregion 部材図作成・更新

        #endregion PC柱部材図管理関連

        public static string SETTINGFILE_NAME = "SettingFile.xml";

        // 250829
        public static string SETTINGCOLUMNFILE_NAME = "SettingColumnFile.xml";

        public static string ANNO_PARAM_FLOOROFFSET = "床オフセット";

        #region フカシ

        public static string[] COLUMN_PARAM_FUKASHI =
        {
            "ふかし厚さ_X正",//"ふかし厚さ（上）",    // [0]
            "ふかし厚さ_X負",//"ふかし厚さ（下）",    // [1]
            "ふかし厚さ_Y正",//"ふかし厚さ（右）",    // [2]
            "ふかし厚さ_Y負",//"ふかし厚さ（左）"     // [3]
        };

        #endregion フカシ

        public static string[] MAPPING_PARAMS =
        {
            #region 意匠モデルの構造柱
            DESIGNCOLUMN_PARAM_CORNERA,         //  [0]："コーナーガードA_表示"
            DESIGNCOLUMN_PARAM_CORNERB,         //  [1]："コーナーガードB_表示"
            DESIGNCOLUMN_PARAM_CORNERC,         //  [2]："コーナーガードC_表示"
            DESIGNCOLUMN_PARAM_CORNERD,         //  [3]："コーナーガードD_表示"
            DESIGNCOLUMN_PARAM_CORNERHEIGHT_A,  //  [4]："コーナーガードタイプA"
            DESIGNCOLUMN_PARAM_CORNERHEIGHT_B,  //  [5]："コーナーガードタイプB"
            DESIGNCOLUMN_PARAM_CORNERHEIGHT_C,  //  [6]："コーナーガードタイプC"
            DESIGNCOLUMN_PARAM_CORNERHEIGHT_D,  //  [7]："コーナーガードタイプD"
            DESIGNCOLUMN_PARAM_CORNERBOTTOM,    //  [8]："コーナーガード下端オフセット"
            #endregion 意匠モデルの構造柱

            #region 構造モデルの構造柱
            PARAM_NAME_COLUMNTYPE,                  //  [9]："柱種別"
            COLUMN_PARAM_MARK,                      // [10]："符号"
            COLUMN_PARAM_FUKASHI[2],                // [11]："ふかし厚さ_Y正"
            COLUMN_PARAM_FUKASHI[3],                // [12]："ふかし厚さ_Y負"
            COLUMN_PARAM_FUKASHI[0],                // [13]："ふかし厚さ_X正"
            COLUMN_PARAM_FUKASHI[1],                // [14]："ふかし厚さ_X負"
            COLUMN_PARAM_TOP_REBARDIAMETER,         // [15]："柱頭_主筋径"
            //COLUMN_PARAM_TOP_SUBREBARDIAMETER,      // [16]："柱頭_副主筋径"
            COLUMN_PARAM_BOTTOM_REBARDIAMETER,      // [17]："柱脚_主筋径"
            //COLUMN_PARAM_BOTTOM_SUBREBARDIAMETER,   // [18]："柱脚_副主筋径"
            COLUMN_PARAM_TOP_X1COUNT,               // [19]："柱頭_X方向1段主筋本数"
            COLUMN_PARAM_TOP_X2COUNT,               // [20]："柱頭_X方向2段主筋本数"
            COLUMN_PARAM_TOP_Y1COUNT,               // [21]："柱頭_Y方向1段主筋本数"
            COLUMN_PARAM_TOP_Y2COUNT,               // [22]："柱頭_Y方向2段主筋本数"
            COLUMN_PARAM_BOTTOM_X1COUNT,            // [23]："柱脚_X方向1段主筋本数"
            COLUMN_PARAM_BOTTOM_X2COUNT,            // [24]："柱脚_X方向2段主筋本数"
            COLUMN_PARAM_BOTTOM_Y1COUNT,            // [25]："柱脚_Y方向1段主筋本数"
            COLUMN_PARAM_BOTTOM_Y2COUNT,            // [26]："柱脚_Y方向2段主筋本数"
            COLUMN_PARAM_TOP_HOOPXCOUNT,            // [27]："柱頭_帯筋X方向本数"
            COLUMN_PARAM_TOP_HOOPYCOUNT,            // [28]："柱頭_帯筋Y方向本数"
            COLUMN_PARAM_BOTTOM_HOOPXCOUNT,         // [29]："柱脚_帯筋X方向本数"
            COLUMN_PARAM_BOTTOM_HOOPYCOUNT,         // [30]："柱脚_帯筋Y方向本数"
            COLUMN_PARAM_REBARTYPEX,                // [31]："主筋_種類の記号"
            //COLUMN_PARAM_SUBREBARTYPEX,             // [32]："副主筋_種類の記号"
            COLUMN_PARAM_HOOPSTRENGTH,              // [33]："帯筋_種類の記号"
            COLUMN_PARAM_TOP_HOOPDIAMETER,          // [34]："柱頭_帯筋径"
            COLUMN_PARAM_TOP_HOOPPITCH,             // [35]："柱頭_帯筋ピッチ"
            COLUMN_PARAM_BOTTOM_HOOPDIAMETER,       // [36]："柱脚_帯筋径"
            COLUMN_PARAM_BOTTOM_HOOPPITCH,          // [36]："柱脚_帯筋ピッチ"
            COLUMN_PARAM_CORECOUNT,                 // [37]："芯鉄筋本数"
            #endregion 構造モデルの構造柱

            #region 構造モデルの構造フレーム
            PARAM_NAME_BEAMTYPE,                // [36]："梁種別"
            BEAM_PARAM_START_JOINTLENGTH,       // [37]："始端_継手距離"
            BEAM_PARAM_END_JOINTLENGTH,         // [38]："終端_継手距離"
            #endregion 構造モデルの構造フレーム
        };


        /// <summary>
        /// アドイン起動時に設定フォルダになかったらコピーするファイル一覧
        /// </summary>
        public static string[] FILES_TO_COPY =
        {
			// 設定ファイル
			SETTINGFILE_NAME,                                                                               //  [0]

			// キープラン関連ファミリ
			KEYPLAN_COLUMN_FAMILYNAME + Properties.Resources.STR_FAMILY_EXTENSION,                          //  [1]
            KEYPLAN_TAG_FAMILYNAME + Properties.Resources.STR_FAMILY_EXTENSION,                             //  [2]
            KEYPLAN_MARKTAG_FAMILYNAME + Properties.Resources.STR_FAMILY_EXTENSION,                         //  [3]
            KEYPLAN_TITLEBLOCK_FAMILYNAME + Properties.Resources.STR_FAMILY_EXTENSION,                      //  [4]

			// モデル変換関連ファミリ
			DIAPHRAGM_FAMILYNAME + Properties.Resources.STR_FAMILY_EXTENSION,                               //  [5]

			// 軸組図関連ファミリ
			FRAMINGELEVATION_COLUMN_TAG_FAMILYNAME + Properties.Resources.STR_FAMILY_EXTENSION,             //  [6]
            FRAMINGELEVATION_TITLEBLOCK_FAMILYNAME + Properties.Resources.STR_FAMILY_EXTENSION,             //  [7]
            FRAMINGELEVATION_FLOOROFFSET_ANNOTATION_FAMILYNAME + Properties.Resources.STR_FAMILY_EXTENSION, //  [8]

			// 主筋計画図関連ファミリ
            MAINREBARPLAN_REBAR_FAMILYNAME + Properties.Resources.STR_FAMILY_EXTENSION,                     //  [9]
            MAINREBARPLAN_FIXEDPLATELEGEND_FAMILYNAME + Properties.Resources.STR_FAMILY_EXTENSION,          // [10]
            MAINREBARPLAN_TITLEBLOCK_FAMILYNAME + Properties.Resources.STR_FAMILY_EXTENSION,                // [11]
            MAINREBARPLAN_COLUMNTAG_FAMILYNAME + Properties.Resources.STR_FAMILY_EXTENSION,                 // [12]
            MAINREBARPLAN_REBARTAG_FAMILYNAME + Properties.Resources.STR_FAMILY_EXTENSION,                  // [13]
            MAINREBARPLAN_JOINTTAG_FAMILYNAME + Properties.Resources.STR_FAMILY_EXTENSION,                  // [14]
            MAINREBARPLAN_FIXEDPLATELEGENDTAG_FAMILYNAME + Properties.Resources.STR_FAMILY_EXTENSION,       // [15]
            MAINREBARPLAN_FLOOROFFSET_ANNOTATION_FAMILYNAME + Properties.Resources.STR_FAMILY_EXTENSION,    // [16]
            MAINREBARPLAN_BANDPLATE_ANNOTATION_FAMILYNAME + Properties.Resources.STR_FAMILY_EXTENSION,      // [17]

			// ビューテンプレートのファイル
			VIEWTEMPLATE_FILENAME,	                                                                        // [18]

			// 柱部材図テンプレート
			PCCOLUMNPLAN_TEMP_FILENAME,                                                                     // [19]
            // 部材図変更履歴の定型文
            COMMONHISTORYSENTENCE_FILENAME,                                                                 // [20]

            // マッピングテーブルのファイル
            MAPPINGTABLE_FILENAME,                                                                          // [21]

            // 積算メモテンプレートのファイル
            ESTIMATIONMEMOTEMPLATE_FILENAME,                                                                // [22]

            // デジタルチェック用テンプレートのファイル
            DEGITALCHECKTEMPLETE_FILENAME,                                                                  // [23]
        };

        /// <summary>
        /// アドイン起動時にインストールフォルダにあるファイルの方が新しかったら上書きコピーするファイル一覧
        /// </summary>
        public static string[] FILES_TO_COPY_OVERWRITE =
        {
            SHAREDPARAM_FILENAME,
        };


        #region 進捗画面

        public static readonly string PROGRESS_EXE_FILENAME = "FsrpcProgress.exe";

        #endregion 進捗画面

        #region プロジェクト設定

        //public static readonly int BENDINGRADIUS_MINVALUE = 3;
        //public static readonly int BENDINGRADIUS_MAXVALUE = 5;

        #region 初期値定義

        public static readonly double MARK_TOPBANDPLATEHEIGHT_DEFAULT = 120;        // mm
        public static readonly double MARK_BOTTOMBANDPLATEHEIGHT_DEFAULT = 120;     // mm
        public static readonly double MARK_SPACEHEIGHT_DEFAULT = 2;                 // mm
        public static readonly double MARK_SLABCLEARANCE_DEFAULT = 15;              // mm
        public static readonly JOINT_TYPE MARK_JOINTTYPE_DEFAULT = JOINT_TYPE.SUPER_UX_SA;

        public static readonly double MARK_TOPSHEACOTTERWIDTH_DEFAULT = 250;        // mm
        //public static readonly double MARK_TOPSHEACOTTERTAPER_DEFAULT = 3;          // mm
        public static readonly double MARK_TOPSHEACOTTERTAPER_DEFAULT = 9;          // mm
        public static readonly double MARK_TOPSHEACOTTERHEIGHT_DEFAULT = 9;         // mm
        public static readonly double MARK_BOTTOMSHEACOTTERWIDTH_DEFAULT = 480;     // mm
        public static readonly double MARK_BOTTOMSHEACOTTERTAPER_DEFAULT = 3;       // mm
        public static readonly double MARK_BOTTOMSHEACOTTERHEIGHT_DEFAULT = 9;      // mm

        //251008
        public static readonly double MARK_SWALLOWLENGTH_DEFAULT = 0;          // mm


        public static readonly double MARK_CENTERDISTANCE_DEFAULT = 65;             // mm
        public static readonly int MARK_SUPPLEMENTREBARDIAMETER_DEFAULT = 16;

        // 2023/07/12 デフォルト値を「SD295A」から「SD295」に変更
        public static readonly string MARK_SUPPLEMENTREBARTYPE_DEFAULT = "SD295";

        public static readonly double PROJECT_HOOPTOPCOVERWIDTH_DEFAULT = 50;       // mm
        public static readonly double PROJECT_HOOPJOINTSEPARATION_DEFAULT = 20;     // mm
        public static readonly int PROJECT_HOOPBOTTOMSHEARREBARW_DEFAULT = 2;
        public static readonly int PROJECT_HOOPBOTTOMSHEARREBARD_DEFAULT = 2;

        public static readonly string PROJECT_FIXEDPLATENAME_DEFAULT = "EG-T";

        public static readonly double PROJECT_CORNERGUARDBOTTOM_DEFAULT = 50;       // mm

        public static readonly int PROJECT_HOOPJOINTOUTERRADIUS_DEFAULT = 4;
        public static readonly int PROJECT_HOOPJOINTINNERRADIUS_DEFAULT = 7;
        public static readonly int PROJECT_HOOPJOINTEXTRALENGTH_DEFAULT = 4;
        public static readonly int PROJECT_HIGHSTRENGTHHOOPJOINTEXTRALENGTH_DEFAULT = 6;


        public static readonly int EDITINSERT_SIDE_HORISIZE_DEFAULT = 1;
        public static readonly int EDITINSERT_SIDE_VERSIZE_DEFAULT = 1;
        public static readonly double EDITINSERT_SIDE_HORIINTERVAL_DEFAULT = 100;
        public static readonly double EDITINSERT_SIDE_VERINTERVAL_DEFAULT = 100;


        #endregion 初期値定義

        #endregion プロジェクト設定

        public static string RVT_BACKUP_REGEX = ".\\d{1,4}.rvt";

        public static string WINDPROOFBEAM_FAMILYNAME_M16 = "F一般モデル_インサート_JLY-M16";
        public static string WINDPROOFBEAM_FAMILYNAME_M20 = "F一般モデル_インサート_JLY-M20";
        public static string WINDPROOFBEAM_TYPENAME = "耐風梁用インサート";
        public static string WINDPROOFBEAM_PARAM_MARK = "符号";
        public static string WINDPROOFBEAM_BEAM_NAME = "Beam";
        public static string WINDPROOFBEAM_FAMILY_TYPE = "S_B_H";
        public static double WINDPROOFBEAM_COLUMNMAINREBAR_DISTANCE = 110;
        public static double WINDPROOFBEAM_COLUMNMAINREBAR_TO_COLUMN = 90;
        public enum AUTO_INSERT_TYPE
        {
            OTHER = -1,        // その他
            WINDPROOFBEAM = 0, // 耐風梁
        }

        public static Dictionary<string, List<string>> LIST_WINDPROOF_BEAM = new Dictionary<string, List<string>>
        {
			// 符号, [ファミリー名称, タイプ名称, 行, 列, X座標, Y座標]
			{ "HB175", new List<string>(){ WINDPROOFBEAM_FAMILYNAME_M16, WINDPROOFBEAM_TYPENAME, "2", "2", "110", "200" } },
            { "HB194", new List<string>(){ WINDPROOFBEAM_FAMILYNAME_M16, WINDPROOFBEAM_TYPENAME, "2", "2", "110", "200" } },
            { "HB198", new List<string>(){ WINDPROOFBEAM_FAMILYNAME_M16, WINDPROOFBEAM_TYPENAME, "2", "2", "110", "200" } },
            { "HB200", new List<string>(){ WINDPROOFBEAM_FAMILYNAME_M16, WINDPROOFBEAM_TYPENAME, "2", "2", "110", "200" } },
            { "HB244", new List<string>(){ WINDPROOFBEAM_FAMILYNAME_M20, WINDPROOFBEAM_TYPENAME, "2", "2", "110", "200" } },
            { "HB248", new List<string>(){ WINDPROOFBEAM_FAMILYNAME_M20, WINDPROOFBEAM_TYPENAME, "2", "2", "110", "200" } },
            { "HB250", new List<string>(){ WINDPROOFBEAM_FAMILYNAME_M20, WINDPROOFBEAM_TYPENAME, "2", "2", "110", "200" } },
            { "HB294", new List<string>(){ WINDPROOFBEAM_FAMILYNAME_M20, WINDPROOFBEAM_TYPENAME, "2", "2", "110", "200" } },
            { "HB298", new List<string>(){ WINDPROOFBEAM_FAMILYNAME_M20, WINDPROOFBEAM_TYPENAME, "2", "2", "110", "200" } },
            { "HB300", new List<string>(){ WINDPROOFBEAM_FAMILYNAME_M20, WINDPROOFBEAM_TYPENAME, "2", "2", "110", "200" } },
            { "HB340", new List<string>(){ WINDPROOFBEAM_FAMILYNAME_M20, WINDPROOFBEAM_TYPENAME, "2", "3", "110", "200" } },
            { "HB346", new List<string>(){ WINDPROOFBEAM_FAMILYNAME_M20, WINDPROOFBEAM_TYPENAME, "2", "3", "110", "200" } },
            { "HB350", new List<string>(){ WINDPROOFBEAM_FAMILYNAME_M20, WINDPROOFBEAM_TYPENAME, "2", "3", "110", "200" } },
            { "HB390", new List<string>(){ WINDPROOFBEAM_FAMILYNAME_M20, WINDPROOFBEAM_TYPENAME, "2", "3", "110", "200" } },
            { "HB395", new List<string>(){ WINDPROOFBEAM_FAMILYNAME_M20, WINDPROOFBEAM_TYPENAME, "2", "3", "110", "200" } },
        };
    }
}
